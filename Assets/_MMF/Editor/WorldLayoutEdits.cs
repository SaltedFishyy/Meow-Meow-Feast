using System;
using System.Collections.Generic;
using MMF.Core;
using MMF.Data;
using UnityEditor;
using UnityEngine;

namespace MMF.Editor
{
    /// <summary>Validates and commits one complete layout operation at a time.</summary>
    [InitializeOnLoad]
    public static class WorldLayoutEdits
    {
        private const string UndoName = "画地图";
        internal static event Action<bool> UndoFinished;
        internal const string Path = "Assets/_MMF/Data/WorldLayout.asset";

        static WorldLayoutEdits() => Undo.undoRedoEvent += AfterUndo;

        private static void AfterUndo(in UndoRedoInfo info)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (info.undoName != UndoName)
            {
                UndoFinished?.Invoke(false);
                return;
            }
            var layout = AssetDatabase.LoadAssetAtPath<WorldLayout>(Path);
            if (!layout) return;
            Save(layout);
            foreach (var ground in UnityEngine.Object.FindObjectsByType<RegionGround>())
            {
                if (!ground.isActiveAndEnabled) continue;
                using var zones = new SerializedObject(ground.GetComponent<WorldZones>());
                if (zones.FindProperty("_layout").objectReferenceValue == layout) ground.ReloadLayout();
            }
            UndoFinished?.Invoke(true);
            SceneView.RepaintAll();
        }

        /// <summary>Add a six-point oval in map-relative coordinates.</summary>
        public static int Add(WorldLayout layout, WorldLayout.Kind kind, Vector2 center)
        {
            var points = new Vector2[6];
            for (int i = 0; i < points.Length; i++)
            {
                float angle = i * Mathf.PI / 3;
                points[i] = center + new Vector2(5 * Mathf.Cos(angle), 4 * Mathf.Sin(angle));
            }
            int index = layout.Regions.Count;
            Commit(layout, regions =>
            {
                regions.arraySize++;
                var region = regions.GetArrayElementAtIndex(index);
                region.FindPropertyRelative("_kind").enumValueIndex = (int)kind;
                WritePoints(region, points);
            });
            return index;
        }

        /// <summary>Remove an entire patch.</summary>
        public static void Remove(WorldLayout layout, int index) =>
            Commit(layout, regions => regions.DeleteArrayElementAtIndex(index));

        /// <summary>Switch biome without changing the outline.</summary>
        public static void Toggle(WorldLayout layout, int index) =>
            Commit(layout, regions =>
            {
                var kind = regions.GetArrayElementAtIndex(index).FindPropertyRelative("_kind");
                kind.enumValueIndex = kind.enumValueIndex == (int)WorldLayout.Kind.Forest
                    ? (int)WorldLayout.Kind.Grassland : (int)WorldLayout.Kind.Forest;
            });

        /// <summary>Insert the projected hit after the control starting the sampled span.</summary>
        public static bool Insert(WorldLayout layout, int index, int span, Vector2 hit)
        {
            var points = new List<Vector2>(layout.Regions[index].ControlPoints);
            points.Insert(span + 1, hit);
            return SetPoints(layout, index, points);
        }

        /// <summary>Reject deletion if the remaining outline cannot be used.</summary>
        public static bool DeletePoint(WorldLayout layout, int index, int point)
        {
            var points = new List<Vector2>(layout.Regions[index].ControlPoints);
            points.RemoveAt(point);
            return SetPoints(layout, index, points);
        }

        /// <summary>Invalid previews never touch the asset or the undo stack.</summary>
        public static bool SetPoints(WorldLayout layout, int index, IReadOnlyList<Vector2> points)
        {
            if (!new RegionShape(points).IsValid) return false;
            Commit(layout, regions => WritePoints(regions.GetArrayElementAtIndex(index), points));
            return true;
        }

        private static void WritePoints(SerializedProperty region, IReadOnlyList<Vector2> points)
        {
            var array = region.FindPropertyRelative("_points");
            array.arraySize = points.Count;
            for (int i = 0; i < points.Count; i++)
                array.GetArrayElementAtIndex(i).vector2Value = points[i];
        }

        private static void Commit(WorldLayout layout, Action<SerializedProperty> edit)
        {
            using var data = new SerializedObject(layout);
            edit(data.FindProperty("_regions"));
            if (!data.hasModifiedProperties) return;
            Undo.IncrementCurrentGroup();
            Undo.RegisterCompleteObjectUndo(layout, AssetDatabase.Contains(layout) ? UndoName : "临时地图");
            data.ApplyModifiedPropertiesWithoutUndo();
            Undo.IncrementCurrentGroup();
            Save(layout);
        }

        private static void Save(WorldLayout layout)
        {
            if (!AssetDatabase.Contains(layout)) return;
            EditorUtility.SetDirty(layout);
            AssetDatabase.SaveAssetIfDirty(layout);
        }
    }
}
