using System;
using System.Collections.Generic;
using System.Linq;
using AbilityStudio.Model;
using AbilityStudio.Runtime;
using AbilityStudio.Playground;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace AbilityStudio.Editor
{
    /// <summary>Dockable, independently clocked preview that remains available during the main game's Play Mode.</summary>
    public sealed class PlaygroundWindow : EditorWindow
    {
        [SerializeField] private SkillDefinition _skill;
        [SerializeField] private bool _paused;
        [SerializeField] private float _practiceHealth = 100;
        private PlaygroundPreviewRenderer _preview;
        private VisualElement _viewport;
        private Image _image;
        private Label _status, _result, _feedback;
        private ObjectField _asset;
        private ToolbarToggle _move;
        private EnemyToolbar _enemies;
        private ToolbarButton _addDummy;
        private FloatField _dummyHp;

        /// <summary>Host extension for optional preview opponents. Each window owns its selection.</summary>
        public abstract class EnemyToolbar : Toolbar
        {
            public abstract bool HasEnemies { get; }
            public abstract void Apply(PlaygroundSimulation simulation);
            public event Action Changed;
            protected void NotifyChanged() => Changed?.Invoke();
        }
        public static Func<EnemyToolbar> CreateEnemyToolbar { get; set; }
        private readonly List<TargetLabel> _labels = new List<TargetLabel>();

        private sealed class TargetLabel : VisualElement
        {
            private const float BarWidth = 24f;
            internal readonly Label Caption = new Label { pickingMode = PickingMode.Ignore };
            private readonly VisualElement _track = new VisualElement { pickingMode = PickingMode.Ignore };
            private readonly VisualElement _fill = new VisualElement { pickingMode = PickingMode.Ignore };

            public TargetLabel()
            {
                pickingMode = PickingMode.Ignore;
                style.position = UnityEngine.UIElements.Position.Absolute;
                style.alignItems = Align.Center;
                Caption.style.fontSize = 11;
                Caption.style.color = Color.white;
                Caption.style.backgroundColor = new Color(.04f, .04f, .04f, .85f);
                Add(Caption);
                _track.style.width = BarWidth;
                _track.style.height = 5;
                _track.style.backgroundColor = new Color(.13f, .04f, .05f);
                _fill.style.marginTop = 1;
                _fill.style.height = 3;
                _fill.style.backgroundColor = new Color(1f, .17f, .18f);
                _track.Add(_fill);
                Add(_track);
            }

            internal void Place(float x, float y, CombatTarget target, bool enemy)
            {
                _track.style.display = enemy ? DisplayStyle.Flex : DisplayStyle.None;
                style.left = enemy ? x : x - 40;
                style.top = y;
                style.translate = enemy ? new Translate(Length.Percent(-50), Length.Percent(-100)) : Translate.None();
                if (enemy) _fill.style.width = BarWidth * Mathf.Clamp01(target.CurrentHp / target.MaxHp);
            }
        }
        private readonly HashSet<KeyCode> _keys = new HashSet<KeyCode>();
        private int _repeatMouse = -1;
        private int _heldMouse = -1;
        private KeyCode _heldKeyboard;
        private bool _keyboardCharging, _visible = true, _transitioning, _failed;
        private double _lastUpdate;

        /// <summary>Opens the selected asset without opening or saving any scene.</summary>
        [MenuItem("Tools/技能工坊/独立 Playground 预览")]
        public static void Open() => OpenSkill(Selection.activeObject as SkillDefinition ??
            AssetDatabase.LoadAssetAtPath<SkillDefinition>(PrototypeSceneCommands.SkillPath));
        /// <summary>Shares the original asset with the board; simulation state is private.</summary>
        public static void OpenSkill(SkillDefinition skill)
        {
            var window = GetWindow<PlaygroundWindow>("Playground 预览");
            window.SetSkill(skill); window.Show();
        }
        /// <summary>Updates only existing preview windows when the board changes its asset.</summary>
        public static void FollowSkill(SkillDefinition skill)
        {
            foreach (var window in Resources.FindObjectsOfTypeAll<PlaygroundWindow>()) window.SetSkill(skill);
        }
        private void SetSkill(SkillDefinition skill)
        {
            if (_skill == skill && _preview != null) return;
            ClearInput(); _skill = skill; _asset?.SetValueWithoutNotify(skill);
            if (_preview != null) { _preview.Simulation.Bind(skill); _preview.ClearFlashes(); }
            _move?.SetValueWithoutNotify(false); _failed = false;
        }
        private void OnEnable()
        {
            _lastUpdate = EditorApplication.timeSinceStartup;
            EditorApplication.update += UpdatePreview;
            EditorApplication.playModeStateChanged += PlayModeChanged;
            AssemblyReloadEvents.beforeAssemblyReload += Release;
            EditorApplication.quitting += Release;
        }
        /// <summary>Creates focus-scoped UI input; no InputSystem events are injected into the game.</summary>
        public void CreateGUI()
        {
            ClearInput(); minSize = new Vector2(560, 420); rootVisualElement.Clear(); _labels.Clear();
            var toolbar = new Toolbar();
            _asset = new ObjectField { objectType = typeof(SkillDefinition), allowSceneObjects = false, value = _skill };
            _asset.style.flexGrow = 1; _asset.RegisterValueChangedCallback(evt => SetSkill(evt.newValue as SkillDefinition));
            toolbar.Add(_asset);
            toolbar.Add(new ToolbarButton(ResetWorld) { text = "重置" });
            _addDummy = new ToolbarButton(() => _preview?.Simulation.AddDummy()) { text = "添加木桩" };
            toolbar.Add(_addDummy);
            rootVisualElement.Add(toolbar);
            var controls = new Toolbar();
            var pause = new ToolbarToggle { text = "暂停预览", value = _paused };
            pause.RegisterValueChangedCallback(evt =>
            {
                _paused = evt.newValue;
                if (_paused) _preview?.Feedback.StopAudio();
                ClearInput();
            });
            controls.Add(pause);
            _move = new ToolbarToggle { text = "移动木桩" };
            _move.RegisterValueChangedCallback(evt => { if (_preview != null) _preview.Simulation.MoveDummies = evt.newValue; }); controls.Add(_move);
            var health = new FloatField("木桩 HP") { value = _practiceHealth, isDelayed = true };
            health.labelElement.style.minWidth = 56;
            health.style.width = 140;
            health.RegisterValueChangedCallback(evt =>
            {
                if (evt.newValue <= 0 || !float.IsFinite(evt.newValue))
                { health.SetValueWithoutNotify(_practiceHealth); return; }
                _practiceHealth = evt.newValue;
                ClearInput();
                _preview?.Simulation.SetPracticeHealth(_practiceHealth);
                _preview?.ClearFlashes();
                _move.SetValueWithoutNotify(false);
            });
            controls.Add(health);
            _dummyHp = health;
            rootVisualElement.Add(controls);
            if (_enemies == null && CreateEnemyToolbar != null)
            {
                _enemies = CreateEnemyToolbar();
                if (_enemies != null) _enemies.Changed += ResetWorld;
            }
            if (_enemies != null)
            {
                rootVisualElement.Add(_enemies);
                UpdateDummyControls();
            }
            _status = new Label { style = { whiteSpace = WhiteSpace.Normal, paddingLeft = 8, paddingTop = 5, paddingBottom = 5 } };
            rootVisualElement.Add(_status);
            _viewport = new VisualElement { name = "playground-viewport", focusable = true };
            _viewport.style.flexGrow = 1; _viewport.style.minHeight = 160; _viewport.style.overflow = Overflow.Hidden;
            _viewport.style.backgroundColor = new Color(.025f, .04f, .06f);
            _image = new Image { scaleMode = ScaleMode.StretchToFill, pickingMode = PickingMode.Ignore };
            _image.StretchToParentSize(); _viewport.Add(_image); rootVisualElement.Add(_viewport);
            var space = PlaygroundSimulation.DashSettings != null ? "空格冲刺" : "空格施放";
            _result = new Label($"点击预览获得焦点 · WASD 移动 · {space} · 按技能基础设置的键位攻击 · 按住蓄力，松开释放 · Esc 取消");
            _result.style.whiteSpace = WhiteSpace.Normal; rootVisualElement.Add(_result);
            _feedback = new Label();
            _feedback.style.whiteSpace = WhiteSpace.Normal; rootVisualElement.Add(_feedback);
            _viewport.RegisterCallback<MouseMoveEvent>(evt => Aim(evt.localMousePosition));
            _viewport.RegisterCallback<MouseDownEvent>(evt =>
            {
                if (evt.button < 0 || evt.button > 2) return;
                _viewport.Focus(); Aim(evt.localMousePosition);
                if (_preview == null || _paused) return;
                var authored = SkillInput.MouseKey(evt.button);
                if (_skill != null && _skill.AreaGraph && (!authored.HasValue || !_skill.SlotForKey(authored.Value).HasValue)) return;
                var slot = _skill != null && _skill.AreaGraph ? _skill.SlotForKey(authored.Value).Value : evt.button == 1 ? SkillKind.SpecialAttack : SkillKind.NormalAttack;
                if (_skill != null && !_skill.WeaponMode && slot != _skill.Kind) return;
                var world = _preview.Simulation;
                if (evt.button == 0 || evt.button == 1) world.Executor.ShowCooldownAt(_skill, world, slot, world.Aim);
                if (_heldMouse >= 0 || _keyboardCharging) return;
                var result = world.Press(slot); ShowResult(result);
                if (slot == SkillKind.NormalAttack && _preview.Simulation.Repeating)
                { _repeatMouse = evt.button; _viewport.CaptureMouse(); }
                if (result == CastResult.Charging)
                {
                    if (!_preview.Simulation.Repeating) _repeatMouse = -1;
                    _heldMouse = evt.button; _viewport.CaptureMouse();
                }
                evt.StopPropagation();
            });
            _viewport.RegisterCallback<MouseUpEvent>(evt =>
            {
                if (_repeatMouse == evt.button)
                {
                    _repeatMouse = -1; _preview?.Simulation.StopRepeat();
                    if (_heldMouse < 0) _viewport.ReleaseMouse();
                    evt.StopPropagation(); return;
                }
                if (_heldMouse != evt.button) return;
                Aim(evt.localMousePosition); _heldMouse = -1;
                if (_preview != null && !_paused) ShowResult(_preview.Simulation.Release());
                if (_repeatMouse < 0) _viewport.ReleaseMouse();
                evt.StopPropagation();
            });
            _viewport.RegisterCallback<MouseCaptureOutEvent>(_ => { if (_heldMouse >= 0 || _repeatMouse >= 0) ClearInput(); });
            _viewport.RegisterCallback<KeyDownEvent>(evt =>
            {
                if (evt.keyCode == KeyCode.Escape) { ClearInput(); evt.StopPropagation(); return; }
                if (!IsInputKey(evt.keyCode)) return;
                if (evt.keyCode == KeyCode.Space && PlaygroundSimulation.DashSettings != null)
                {
                    if (_keys.Add(evt.keyCode) && _preview != null && !_paused)
                        _preview.Simulation.TryDash(MovementInput());
                    evt.StopPropagation();
                    return;
                }
                var key = SkillInput.EditorKey(evt.keyCode);
                var authoredSlot = _skill != null && _skill.AreaGraph && key.HasValue ? _skill.SlotForKey(key.Value) : null;
                if (_keys.Add(evt.keyCode) && (authoredSlot.HasValue || evt.keyCode == KeyCode.Space) && _preview != null && !_paused && _heldMouse < 0 && !_keyboardCharging)
                {
                    var result = _preview.Simulation.Press(authoredSlot ?? _preview.Simulation.PreviewSlot);
                    _keyboardCharging = result == CastResult.Charging; _heldKeyboard = evt.keyCode; ShowResult(result);
                }
                evt.StopPropagation();
            });
            _viewport.RegisterCallback<KeyUpEvent>(evt =>
            {
                if (!IsInputKey(evt.keyCode)) return;
                _keys.Remove(evt.keyCode);
                if (evt.keyCode == _heldKeyboard && _repeatMouse < 0) _preview?.Simulation.StopRepeat();
                if (evt.keyCode == _heldKeyboard && _keyboardCharging)
                { _keyboardCharging = false; if (_preview != null && !_paused) ShowResult(_preview.Simulation.Release()); }
                evt.StopPropagation();
            });
            _viewport.RegisterCallback<BlurEvent>(_ => ClearInput());
        }
        private Vector2 MovementInput() => new Vector2(
            (_keys.Contains(KeyCode.D) ? 1 : 0) - (_keys.Contains(KeyCode.A) ? 1 : 0),
            (_keys.Contains(KeyCode.W) ? 1 : 0) - (_keys.Contains(KeyCode.S) ? 1 : 0));

        private bool IsInputKey(KeyCode key) => key == KeyCode.W || key == KeyCode.A || key == KeyCode.S || key == KeyCode.D || key == KeyCode.Space ||
            (_skill != null && _skill.AreaGraph && SkillInput.EditorKey(key) is SkillInputKey authored && _skill.SlotForKey(authored).HasValue);
        private void Aim(Vector2 point)
        { if (_preview != null && _preview.GroundPoint(point, _viewport.contentRect.size, out var aim)) _preview.Simulation.SetAim(aim); }
        private void ShowResult(CastResult result)
        {
            _result.text = result == CastResult.Charging ? "蓄力中，松开释放；Esc 或切换焦点取消" : result == CastResult.Success ? "技能已释放"
                : result == CastResult.Buffered ? "已缓存下一次攻击" : result == CastResult.OnCooldown ? "该攻击冷却中"
                : result == CastResult.Busy ? "攻击动作尚未结束" : "当前攻击不可释放，请检查技能连接与参数。";
        }
        private void ResetWorld()
        {
            ClearInput(); _failed = false;
            if (_preview != null)
            {
                if (_enemies == null) _preview.Simulation.Reset();
                else _enemies.Apply(_preview.Simulation);
                _preview.ClearFlashes();
            }
            UpdateDummyControls();
            _move?.SetValueWithoutNotify(false);
        }
        private void UpdateDummyControls()
        {
            bool enabled = _enemies?.HasEnemies != true;
            _addDummy.SetEnabled(enabled);
            _move.SetEnabled(enabled);
            _dummyHp.SetEnabled(enabled);
        }
        private void ClearInput()
        {
            _keys.Clear(); _heldMouse = _repeatMouse = -1; _keyboardCharging = false;
            _preview?.Simulation.Cancel();
            if (_viewport != null && _viewport.HasMouseCapture()) _viewport.ReleaseMouse();
        }
        private void UpdatePreview()
        {
            double now = EditorApplication.timeSinceStartup;
            if (now - _lastUpdate < 1.0 / (focusedWindow == this && !_paused ? 60 : 30)) return;
            float delta = Mathf.Min(.05f, (float)(now - _lastUpdate)); _lastUpdate = now;
            if (_viewport == null || !_visible || _viewport.panel == null || _transitioning || _failed) return;
            float width = _viewport.contentRect.width, height = _viewport.contentRect.height;
            if (!float.IsFinite(width) || !float.IsFinite(height) || width < 8 || height < 8) return;
            try
            {
                if (_preview == null)
                {
                    _preview = new PlaygroundPreviewRenderer();
                    _preview.Simulation.Bind(_skill);
                    _preview.Simulation.SetPracticeHealth(_practiceHealth);
                    if (_enemies?.HasEnemies == true) _enemies.Apply(_preview.Simulation);
                }
                var world = _preview.Simulation;
                if (!_paused)
                {
                    bool focused = focusedWindow == this && _viewport.focusController.focusedElement == _viewport;
                    var movement = focused ? MovementInput() : Vector2.zero;
                    world.Tick(delta, movement); _preview.Feedback.Tick(delta);
                }
                _image.image = _preview.Render(width, height);
                var errors = SkillValidator.Validate(_skill);
                _status.text = errors.Count > 0 ? string.Join("\n", errors) : (_paused ? "预览已暂停" : "独立运行") +
                    " · 普通冷却 " + world.Executor.CooldownRemaining(_skill, world, SkillKind.NormalAttack).ToString("0.0") +
                    "s" + (_skill != null && _skill.DualAttack ? " · 特殊冷却 " + world.Executor.CooldownRemaining(_skill, world, SkillKind.SpecialAttack).ToString("0.0") + "s" : "") + (world.IsCharging ? " · 蓄力 " + (world.ChargeRatio * 100).ToString("0") + "%" : "");
                if (_skill != null && _skill.Responses.OfType<ComboCounter>().FirstOrDefault() is ComboCounter meter)
                    _status.text += " · 连击 " + world.Executor.ComboHits(world, _skill) + "/" + meter.Limit;
                int alive = 0;
                if (world.FightingEnemies)
                {
                    for (int i = 0; i < world.Targets.Count; i++) if (world.Targets[i].IsAlive) alive++;
                    _status.text += $" · 玩家 HP {world.Health.CurrentHp:0.#}/{world.MaxHp:0.#} · 敌人 {alive}/{world.Targets.Count}";
                    if (!world.IsAlive) _status.text += " · 玩家倒下，点击重置";
                    else if (alive == 0) _status.text += " · 已清场，点击重置";
                }
                _feedback.text = string.IsNullOrEmpty(_preview.Feedback.LastMessage)
                    ? "命中音效使用技能节点设置的音量和音调。" : _preview.Feedback.LastMessage;
                while (_labels.Count < world.Targets.Count)
                {
                    var label = new TargetLabel();
                    _viewport.Add(label); _labels.Add(label);
                }
                for (int i = 0; i < _labels.Count; i++)
                {
                    var group = _labels[i]; if (i >= world.Targets.Count) { group.style.display = DisplayStyle.None; continue; }
                    var label = group.Caption;
                    var target = world.Targets[i];
                    float gap = world.FightingEnemies ? .14f : .45f;
                    if (world.FightingEnemies && world.Enemies[i].Warning)
                        gap += target.Radius * 2 * Mathf.Max(0, world.Enemies[i].Actions.Stretch);
                    var point = _preview.Camera.WorldToViewportPoint(target.Position + _preview.Camera.transform.up * (target.Radius * 2 + gap));
                    group.style.display = target.IsAlive && point.z > 0 ? DisplayStyle.Flex : DisplayStyle.None;
                    group.Place(point.x * width, (1 - point.y) * height, target, world.FightingEnemies);
                    if (world.FightingEnemies && alive > 1)
                    {
                        // Full names and status lines would obscure each other in a pack.
                        label.text = $"{target.CurrentHp:0.#}";
                        continue;
                    }
                    label.text = $"{target.CurrentHp:0.#}/{target.MaxHp:0.#} HP" + (target.IsStunned ? $"\n眩晕 {target.StunRemaining:0.0}s" : "") +
                        (target.IsBleeding ? $"\n流血 {target.BleedRemaining:0.0}s" : "") + (target.IsSlowed ? $"\n减速 {target.SlowRemaining:0.0}s" : "");
                    if (world.FightingEnemies)
                    {
                        var enemy = world.Enemies[i];
                        label.text = (enemy.Warning ? "！" : "") + enemy.Settings.Name + " " + label.text;
                    }
                }
                Repaint();
            }
            catch (Exception exception) { Release(); _failed = true; _status.text = "预览失败，可点击重置重试：" + exception.Message; Debug.LogException(exception); }
        }
        private void OnLostFocus() => ClearInput();
        private void OnBecameVisible() { _visible = true; _lastUpdate = EditorApplication.timeSinceStartup; }
        private void OnBecameInvisible() { _visible = false; _preview?.Feedback.StopAudio(); ClearInput(); }
        private void PlayModeChanged(PlayModeStateChange state)
        {
            _transitioning = state == PlayModeStateChange.ExitingEditMode || state == PlayModeStateChange.ExitingPlayMode;
            if (_transitioning) Release();
            else { _failed = false; _lastUpdate = EditorApplication.timeSinceStartup; }
        }
        private void Release()
        {
            ClearInput(); if (_image != null) _image.image = null;
            _preview?.Dispose(); _preview = null; _move?.SetValueWithoutNotify(false);
            foreach (var label in _labels) label.RemoveFromHierarchy(); _labels.Clear();
        }
        private void OnDisable()
        {
            EditorApplication.update -= UpdatePreview; EditorApplication.playModeStateChanged -= PlayModeChanged;
            AssemblyReloadEvents.beforeAssemblyReload -= Release; EditorApplication.quitting -= Release; Release();
        }
    }
}
