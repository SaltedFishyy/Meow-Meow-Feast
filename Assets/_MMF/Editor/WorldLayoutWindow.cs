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
        private WorldLayoutPreview _preview;
        [SerializeField] private bool _showPreview = true;
        private static event System.Action<ScriptableObject> _tuningChanged;

        private Vector2 _scroll;
        private string _message;
        internal WorldLayout Layout { get; private set; }
        internal int Selected { get; private set; } = -1;
        internal RegionShape[] Shapes { get; private set; }
        internal Rect Map => _map.WorldRect;

        internal static void TuningChanged(ScriptableObject asset) => _tuningChanged?.Invoke(asset);

        [MenuItem("MMF/画地图")]
        private static void Open() => GetWindow<WorldLayoutWindow>("画地图");

        private void OnEnable()
        {
            _editing = new WorldLayoutEditing(this);
            SceneView.duringSceneGui += DrawScene;
            WorldLayoutEdits.UndoFinished += AfterUndo;
            _tuningChanged += OnTuningChanged;
            UnityEditor.SceneManagement.EditorSceneManager.activeSceneChangedInEditMode += SceneChanged;
            EditorApplication.playModeStateChanged += PlayChanged;
            Bind();
        }

        private void OnDisable()
        {
            SceneView.duringSceneGui -= DrawScene;
            WorldLayoutEdits.UndoFinished -= AfterUndo;
            _tuningChanged -= OnTuningChanged;
            UnityEditor.SceneManagement.EditorSceneManager.activeSceneChangedInEditMode -= SceneChanged;
            _preview?.Clear();
            EditorApplication.playModeStateChanged -= PlayChanged;
            _editing.Cancel();
            SceneView.RepaintAll();
        }

        private void SceneChanged(UnityEngine.SceneManagement.Scene previous, UnityEngine.SceneManagement.Scene next) => Bind();

        private void PlayChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingEditMode || state == PlayModeStateChange.EnteredEditMode)
                Bind();
        }
        private void OnHierarchyChange()
        {
            if (!_ground || !_ground.isActiveAndEnabled || !_map) Bind();
        }

        private bool Ready => !EditorApplication.isPlayingOrWillChangePlaymode &&
            _ground && _ground.isActiveAndEnabled && _map && Layout;

        private void Bind()
        {
            Select(-1);
            _preview?.Clear();
            _preview = null;
            _ground = null;
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            Layout = AssetDatabase.LoadAssetAtPath<WorldLayout>(WorldLayoutEdits.Path);
            if (!Layout) return;
            foreach (var ground in FindObjectsByType<RegionGround>())
            {
                if (!ground.isActiveAndEnabled || ground.gameObject.scene != UnityEngine.SceneManagement.SceneManager.GetActiveScene()) continue;
                using var zones = new SerializedObject(ground.GetComponent<WorldZones>());
                if (zones.FindProperty("_layout").objectReferenceValue != Layout) continue;
                _map = zones.FindProperty("_map").objectReferenceValue as MapBounds;
                if (!_map) continue;
                _ground = ground;
                _preview = new WorldLayoutPreview(ground.GetComponent<WorldZones>());
                ReadShapes();
                RefreshPreview();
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
            if (!Ready) return;
            var previous = Handles.zTest;
            try
            {
                Handles.zTest = UnityEngine.Rendering.CompareFunction.Always;
                _preview.Draw();
                _editing.Draw(view);
            }
            finally { Handles.zTest = previous; }
        }

        private void OnTuningChanged(ScriptableObject asset)
        {
            if (Ready && _preview.Uses(asset)) RefreshPreview();
        }

        private void RefreshPreview()
        {
            if (_showPreview) _preview.Build(Map);
            else _preview.Clear();
            Repaint();
            SceneView.RepaintAll();
        }

        private void AfterUndo(bool layoutChanged)
        {
            if (!Ready) return;
            if (layoutChanged)
            {
                ReadShapes();
                Select(Selected < Layout.Regions.Count ? Selected : -1);
            }
            RefreshPreview();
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
            RefreshPreview();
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
            EditorGUI.BeginChangeCheck();
            _showPreview = EditorGUILayout.ToggleLeft("显示树和蘑菇点", _showPreview);
            if (EditorGUI.EndChangeCheck()) RefreshPreview();
            EditorGUILayout.LabelField($"圆点是会长蘑菇的地方，同时只长 {_preview.MushroomCount} 个", EditorStyles.miniLabel);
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
