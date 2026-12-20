using System.Collections.Generic;
using System.Linq;
using AbilityStudio.Editor;
using MMF.Combat;
using MMF.Data;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;
using UnityEngine;

namespace MMF.Editor.WeaponWorkshop
{
    /// <summary>Per-preview choice of enemy types. Does not edit definitions or the game's roster.</summary>
    public sealed class PlaygroundEnemySelector : PlaygroundWindow.EnemyToolbar
    {
        private readonly ToolbarToggle[] _choices;
        private readonly EnemyDefinition[] _types;
        private readonly List<EnemyDefinition> _selected = new();

        /// <summary>Currently enabled types, in display order.</summary>
        public IReadOnlyList<EnemyDefinition> Selected => _selected;

        public override bool HasEnemies => _selected.Count != 0;

        [InitializeOnLoadMethod]
        private static void Register()
        {
            PlaygroundWindow.CreateEnemyToolbar = () =>
            {
                var types = AssetDatabase.FindAssets("t:EnemyDefinition", new[] { EnemyPresets.Monsters.TrimEnd('/') })
                    .Select(id => AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(id)))
                    .Where(data => data != null && data.Skill != null)
                    .OrderBy(data => data.Policy).ToArray();
                return types.Length == 0 ? null : new PlaygroundEnemySelector(types);
            };
        }

        /// <summary>Reads the current workshop assets without changing their values or the live scene.</summary>
        public override void Apply(PlaygroundSimulation simulation)
        {
            var health = AssetDatabase.LoadAssetAtPath<PlayerHealthTuning>("Assets/_MMF/Data/Tuning/PlayerHealthTuning.asset");
            var groups = new List<PlaygroundSimulation.EnemySettings>(_selected.Count);
            var slots = new EnemyRushSlots();
            foreach (var data in _selected)
            {
                if (data == null || data.Skill == null) continue;
                groups.Add(new PlaygroundSimulation.EnemySettings
                {
                    Name = data.Title, Color = data.Color, Count = data.Count, Health = data.Health,
                    WarningTint = progress => EnemyTelegraph.WarningTint(data, progress),
                    Radius = data.Size * .5f, Speed = data.Speed,
                    Push = data.KnockbackDistance, Flash = data.FlashDuration, Immovable = data.Immovable,
                    CreateActions = (arena, hit) => new PreviewActions(data, slots, arena, hit)
                });
            }
            simulation.SetEnemies(groups, health.MaxHealth, health.InvincibleSeconds, health.KnockbackDistance);
        }

        private sealed class PreviewActions : PlaygroundSimulation.EnemyActions
        {
            private readonly EnemyDefinition _data;
            private readonly EnemySkillAttack _attack;
            private readonly EnemyRushSlots _slots;
            private readonly int _index;

            internal PreviewActions(EnemyDefinition data, EnemyRushSlots slots, Rect? arena, System.Action<float, Vector2> hit)
            {
                _data = data;
                _slots = slots;
                _index = data.Policy == EnemyDefinition.Strategy.Swarm ? slots.Register() : -1;
                _attack = new EnemySkillAttack(data, arena, hit);
            }

            public override void Reset()
            {
                Warning = Flying = false;
                _attack.ResetPreview();
                if (_index >= 0) _slots.Set(_index, -1, 0, false);
            }

            public override void Prepare(double time, float gap, bool eligible)
            {
                if (_index < 0) return;
                bool held = _attack.Cycle.Rushing;
                bool apply = eligible && (held || _attack.Cycle.Select(gap, time) == EnemyDefinition.Slot.B);
                _slots.Set(_index, apply || held ? 0 : -1, gap, held);
            }

            public override void Obstacle() => _attack.Obstacle();

            public override Vector2? Advance(double time, float delta, Vector2 body, Vector2 player,
                float radius, bool vulnerable, bool controlled)
            {
                bool allow = _index < 0 || _slots.Granted(_index, 0, _data.RushLimit);
                var motion = _attack.PreviewStep(time, delta, body, player, radius, vulnerable, controlled, allow);
                Warning = _attack.Warning;
                Heading = _attack.Direction;
                WarningRadius = _attack.Radius;
                WarningCenter = _attack.Center;
                Progress = _attack.Progress;
                (Stretch, Turn, Shift) = EnemyTelegraph.Pose(_data.Policy, _attack.Secondary, Progress);
                var wave = _attack.PreviewWave;
                WaveOrigin = wave.origin;
                WaveFront = wave.front;
                WaveWidth = wave.width;
                WaveReach = wave.reach;
                Flying = wave.flying;
                return motion;
            }
        }

        public PlaygroundEnemySelector(EnemyDefinition[] types)
        {
            name = "mmf-enemy-selector";
            _types = types;
            _choices = new ToolbarToggle[types.Length];
            Add(new Label("敌人") { style = { alignSelf = Align.Center, marginLeft = 6, marginRight = 6 } });
            Add(new ToolbarButton(() => SetAll(true)) { name = "enemy-all", text = "全开" });
            Add(new ToolbarButton(() => SetAll(false)) { name = "enemy-none", text = "全关" });
            Add(new ToolbarSpacer());
            for (int i = 0; i < types.Length; i++)
            {
                var choice = new ToolbarToggle { text = types[i].Title, name = "enemy-" + types[i].name,
                    tooltip = "可多选。切换组合会重置预览，全关恢复木桩。" };
                choice.style.borderBottomWidth = 2;
                choice.style.borderBottomColor = types[i].Color;
                choice.RegisterValueChangedCallback(_ => Publish());
                _choices[i] = choice;
                Add(choice);
            }
        }

        /// <summary>Changes all toggles without intermediate encounter resets.</summary>
        public void SetAll(bool enabled)
        {
            if (_selected.Count == (enabled ? _types.Length : 0)) return;
            foreach (var choice in _choices) choice.SetValueWithoutNotify(enabled);
            Publish();
        }

        private void Publish()
        {
            _selected.Clear();
            for (int i = 0; i < _choices.Length; i++)
                if (_choices[i].value) _selected.Add(_types[i]);
            NotifyChanged();
        }
    }
}
