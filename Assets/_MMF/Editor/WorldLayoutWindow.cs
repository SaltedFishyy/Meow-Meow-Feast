using MMF.Core;
using MMF.Data;
using UnityEditor;
using UnityEngine;

namespace MMF.Editor
{
    /// <summary>Owns the map editing session and its Scene view callbacks.</summary>
    public sealed class WorldLayoutWindow : EditorWindow
    {
        private RegionGround _ground;
        private MapBounds _map;
        private WorldLayoutEditing _editing;
        private Vector2 _scroll;
        private string _message;
        internal WorldLayout Layout { get; private set; }
        internal int Selected { get; private set; } = -1;
        internal RegionShape[] Shapes { get; private set; }
        internal Rect Map => _map.WorldRect;

        [MenuItem("MMF/画地图")]
        private static void Open() => GetWindow<WorldLayoutWindow>("画地图");

        private void OnEnable()
        {
            _editing = new WorldLayoutEditing(this);
            SceneView.duringSceneGui += DrawScene;
            Undo.undoRedoEvent += AfterUndo;
            EditorApplication.playModeStateChanged += PlayChanged;
            Bind();
        }

        private void OnDisable()
        {
            SceneView.duringSceneGui -= DrawScene;
            Undo.undoRedoEvent -= AfterUndo;
            EditorApplication.playModeStateChanged -= PlayChanged;
            _editing.Cancel();
            SceneView.RepaintAll();
        }

        private void PlayChanged(PlayModeStateChange state) => Bind();
        private void OnHierarchyChange()
        {
            if (!_ground || !_ground.isActiveAndEnabled || !_map) Bind();
        }

        private bool Ready => !EditorApplication.isPlayingOrWillChangePlaymode &&
            _ground && _ground.isActiveAndEnabled && _map && Layout;

        private void Bind()
        {
            Select(-1);
            _ground = null;
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            Layout = AssetDatabase.LoadAssetAtPath<WorldLayout>(WorldLayoutEdits.Path);
            if (!Layout) return;
            foreach (var ground in FindObjectsByType<RegionGround>())
            {
                if (!ground.isActiveAndEnabled) continue;
                using var zones = new SerializedObject(ground.GetComponent<WorldZones>());
                if (zones.FindProperty("_layout").objectReferenceValue != Layout) continue;
                _map = zones.FindProperty("_map").objectReferenceValue as MapBounds;
                if (!_map) continue;
                _ground = ground;
                ReadShapes();
                break;
            }
        }

        private void ReadShapes()
        {
            Shapes = new RegionShape[Layout.Regions.Count];
            for (int i = 0; i < Shapes.Length; i++)
                Shapes[i] = new RegionShape(Layout.Regions[i].ControlPoints);
        }

        private void DrawScene(SceneView view)
        {
            if (Ready) _editing.Draw(view);
        }

        private void AfterUndo(in UndoRedoInfo info)
        {
            if (info.undoName != WorldLayoutEdits.UndoName || !Layout) return;
            WorldLayoutEdits.Save(Layout);
            if (Ready) Changed(Selected < Layout.Regions.Count ? Selected : -1);
        }

        internal void Select(int index)
        {
            _editing.Cancel();
            Selected = index;
            _message = null;
            Repaint();
            SceneView.RepaintAll();
        }

        internal void Changed(int index)
        {
            ReadShapes();
            _ground.ReloadLayout();
            Select(index);
        }

        internal void Finish(bool accepted, bool minimum = false)
        {
            if (accepted) Changed(Selected);
            else
            {
                Select(Selected);
                _message = minimum ? "至少要留 3 个点，已还原" : "线交叉了，已还原";
            }
        }

        private void Add(WorldLayout.Kind kind, SceneView view)
        {
            Rect map = Map;
            Vector2 center = map.center;
            if (view && WorldLayoutEditing.Project(view.camera.ViewportPointToRay(new Vector3(.5f, .5f)), out var hit))
                center = Vector2.Max(map.min, Vector2.Min(map.max, hit));
            Changed(WorldLayoutEdits.Add(Layout, kind, center - map.center));
        }

        private void OnGUI()
        {
            if (!Ready)
            {
                EditorGUILayout.HelpBox(EditorApplication.isPlayingOrWillChangePlaymode
                    ? "请先停止运行，再画地图。" : "请先打开有地图的场景。", MessageType.Info);
                return;
            }

            var view = SceneView.lastActiveSceneView;
            if (GUILayout.Button("看全图"))
            {
                if (!view) view = GetWindow<SceneView>();
                view.LookAt(Map.center, Quaternion.identity, Map.size.magnitude * .55f, true);
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("加一块森林")) Add(WorldLayout.Kind.Forest, view);
                if (GUILayout.Button("加一块草原")) Add(WorldLayout.Kind.Grassland, view);
            }
            using (new EditorGUI.DisabledScope(Selected < 0))
            using (new EditorGUILayout.HorizontalScope())
            {
                bool grass = Selected >= 0 && Layout.Regions[Selected].Type == WorldLayout.Kind.Grassland;
                if (GUILayout.Button(grass ? "换成森林" : "换成草原"))
                {
                    WorldLayoutEdits.Toggle(Layout, Selected);
                    Changed(Selected);
                }
                if (GUILayout.Button("删掉这块"))
                {
                    WorldLayoutEdits.Remove(Layout, Selected);
                    Changed(-1);
                }
            }
            EditorGUILayout.HelpBox("点区域选中，拖圆点改形状。\n按住 Shift 点边线加点，按住 Ctrl 点圆点删点。\nEsc 取消拖动，Ctrl+Z 撤销。", MessageType.Info);
            if (_message != null) EditorGUILayout.HelpBox(_message, MessageType.Warning);
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            for (int i = 0; i < Shapes.Length; i++)
            {
                string kind = Layout.Regions[i].Type == WorldLayout.Kind.Forest ? "森林" : "草原";
                if (GUILayout.Toggle(i == Selected, $"{kind} {i + 1} · 面积 {Shapes[i].Area:G4}", "Button") && i != Selected)
                    Select(i);
            }
            EditorGUILayout.EndScrollView();
        }
    }
}
