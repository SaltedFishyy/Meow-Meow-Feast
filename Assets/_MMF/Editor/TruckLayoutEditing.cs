using System.Collections.Generic;
using MMF.Data;
using MMF.Truck;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Furniture = MMF.Truck.TruckLayoutSolver.Furniture;

namespace MMF.Editor
{
    /// <summary>Grid-aware Move handle for the selected truck furnishing.</summary>
    [InitializeOnLoad]
    internal static class TruckLayoutEditing
    {
        private const string MoveName = "移动车内家具";
        private static TruckLayout _layout;
        private static Transform _root;
        private static Furniture _item;
        private static TruckLayoutSolver _solver;
        private static Vector3 _origin;
        private static Vector3 _handle;
        private static Vector2Int _cell;
        private static bool _invalid;
        private static bool _hidden;

        static TruckLayoutEditing()
        {
            Selection.selectionChanged += Select;
            UnityEditor.EditorTools.ToolManager.activeToolChanged += ToolChanged;
            SceneView.duringSceneGui += Draw;
            EditorApplication.delayCall += Select;
            EditorApplication.playModeStateChanged += _ => Select();
            AssemblyReloadEvents.beforeAssemblyReload += Clear;
            EditorSceneManager.sceneSaving += (_, _) => Cancel();
            Undo.undoRedoEvent += AfterUndo;
        }

        private static bool Editing => !EditorApplication.isPlayingOrWillChangePlaymode;

        private static T Reference<T>(Component owner, string field) where T : Object
        {
            using var data = new SerializedObject(owner);
            return data.FindProperty(field).objectReferenceValue as T;
        }

        private static void Select()
        {
            Clear();
            Transform selected = Selection.activeTransform;
            if (!selected || Selection.transforms.Length != 1 || EditorUtility.IsPersistent(selected)) return;
            var layout = selected.GetComponentInParent<TruckLayout>(true);
            if (!layout || !layout.Seats || !layout.Area || !layout.Tuning ||
                !layout.Frying || !layout.Soup || !layout.Driver) return;
            if (selected.IsChildOf(layout.Frying)) Bind(layout.Frying, Furniture.Frying);
            else if (selected.IsChildOf(layout.Soup)) Bind(layout.Soup, Furniture.Soup);
            else if (selected.IsChildOf(layout.Driver)) Bind(layout.Driver, Furniture.Driver);
            else
            {
                var table = Reference<BoxCollider2D>(layout.Seats, "_table");
                if (!table) return;
                if (selected.IsChildOf(table.transform)) Bind(table.transform, Furniture.Table);
                else foreach (var seat in layout.Seats.Seats)
                    if (seat && selected.IsChildOf(seat.transform))
                    {
                        Bind(table.transform, Furniture.Table);
                        break;
                    }
            }

            void Bind(Transform root, Furniture item)
            {
                _layout = layout;
                _root = root;
                _item = item;
                if (Editing && selected != root) Selection.activeGameObject = root.gameObject;
                ToolChanged();
            }
        }

        private static void Clear()
        {
            Cancel();
            _root = null;
            _layout = null;
            ToolChanged();
        }

        private static void ToolChanged()
        {
            if (_root && Tools.current == Tool.Move)
            {
                if (!Tools.hidden) _hidden = Tools.hidden = true;
                return;
            }
            Cancel();
            if (_hidden) _hidden = Tools.hidden = false;
        }

        private static void Draw(SceneView view)
        {
            if (!_hidden) return;
            if (!_root || !_layout)
            {
                Clear();
                return;
            }
            if (!Editing) return;
            Event e = Event.current;
            if (_solver != null && e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape)
            {
                Cancel();
                GUIUtility.hotControl = 0;
                e.Use();
                return;
            }
            EditorGUI.BeginChangeCheck();
            Vector3 point = Handles.PositionHandle(_solver == null ? _root.position : _handle, Quaternion.identity);
            if (EditorGUI.EndChangeCheck())
            {
                if (_solver == null)
                {
                    _origin = _root.position;
                    var area = _layout.Area;
                    area.RefreshLayout();
                    var t = _layout.Tuning;
                    _solver = new TruckLayoutSolver(area.InteriorRect, area.DoorWidth, t.Table, t.Frying, t.Soup, t.Driver, area.CabRect);
                }
                // Keep the unsnapped handle delta so short mouse movements accumulate.
                _handle = point;
                _cell = _solver.WorldCell(point, _item);
                _invalid = !_solver.CanMove(_item, _cell, _layout.Tuning);
                Preview(_solver.Pivot(_cell, _item));
                SceneView.RepaintAll();
            }
            if (_solver == null) return;
            if (e.rawType == EventType.MouseUp || GUIUtility.hotControl == 0) Commit();
            else if (_invalid && e.type == EventType.Repaint)
            {
                Highlight(_root, _item == Furniture.Table ? TruckSeats.TableSize : 1f);
                if (_item == Furniture.Table)
                    foreach (var seat in _layout.Seats.Seats)
                        if (seat.gameObject.activeSelf) Highlight(seat.transform, 1f);
            }
        }

        private static void Highlight(Transform part, float size)
        {
            Vector3 p = part.position, x = Vector3.right * (size / 2), y = Vector3.up * (size / 2);
            Handles.DrawSolidRectangleWithOutline(new[] { p-x-y, p+x-y, p+x+y, p-x+y },
                new Color(1f, 0f, 0f, 0.5f), Color.red);
        }

        private static void Preview(Vector3 position)
        {
            Vector3 delta = position - _root.position;
            _root.position = position;
            if (_item == Furniture.Table)
                foreach (var seat in _layout.Seats.Seats) seat.transform.position += delta;
        }

        private static void Cancel()
        {
            if (_solver == null) return;
            if (_root && _layout) Preview(_origin);
            _solver = null;
            SceneView.RepaintAll();
        }

        private static void Commit()
        {
            var tuning = _layout.Tuning;
            var target = _invalid ? _solver.NearestMove(_item, _cell, tuning) : _cell;
            Cancel();
            if (!target.HasValue) return;
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            using var data = new SerializedObject(tuning);
            string prefix = "_" + _item.ToString().ToLowerInvariant();
            data.FindProperty(prefix + "X").intValue = target.Value.x;
            data.FindProperty(prefix + "Y").intValue = target.Value.y;
            if (!data.ApplyModifiedProperties()) return;
            TuningChanged(tuning);
            Undo.FlushUndoRecordObjects();
            Undo.SetCurrentGroupName(MoveName);
            Undo.CollapseUndoOperations(group);
            AssetDatabase.SaveAssetIfDirty(tuning);
        }

        internal static void TuningChanged(ScriptableObject asset)
        {
            if (!Editing || !(asset is TruckLayoutTuning || asset is TruckTuning)) return;
            Cancel();
            foreach (var layout in Object.FindObjectsByType<TruckLayout>())
            {
                if (!layout.Area || !layout.Tuning || !layout.Seats) continue;
                bool resize = asset is TruckTuning;
                if (resize ? Reference<TruckTuning>(layout.Area, "_tuning") != asset : layout.Tuning != asset) continue;
                var objects = new List<Object>();
                if (resize) objects.AddRange(layout.Area.GetComponentsInChildren<Transform>(true));
                else
                {
                    objects.Add(layout.Frying);
                    objects.Add(layout.Soup);
                    objects.Add(layout.Driver);
                }
                var table = Reference<BoxCollider2D>(layout.Seats, "_table");
                objects.Add(table.gameObject);
                objects.Add(layout.Driver.gameObject);
                if (!resize) objects.Add(table.transform);
                foreach (var seat in layout.Seats.Seats)
                {
                    objects.Add(seat.gameObject);
                    if (!resize) objects.Add(seat.transform);
                }
                Undo.RecordObjects(objects.ToArray(), MoveName);
                layout.Area.RefreshLayout();
                layout.ApplyLayout();
            }
            SceneView.RepaintAll();
        }

        private static void AfterUndo(in UndoRedoInfo info)
        {
            if (!Editing) return;
            Cancel();
            if (info.undoName != MoveName) return;
            foreach (var layout in Object.FindObjectsByType<TruckLayout>())
                if (layout.Tuning && EditorUtility.IsDirty(layout.Tuning))
                    AssetDatabase.SaveAssetIfDirty(layout.Tuning);
        }
    }
}
