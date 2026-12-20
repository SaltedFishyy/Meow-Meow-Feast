using System;
using System.Collections.Generic;
using System.Linq;
using AbilityStudio.Model;
using AbilityStudio.Runtime;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AbilityStudio.Editor
{
    /// <summary>Isolated, manually ticked editor world using the same combat runtime as gameplay.</summary>
    public sealed class PlaygroundSimulation : IDisposable, ISkillClock, ISkillCaster, ISkillTarget, IHealable, ILaunchAim
    {
        /// <summary>Health adapter for the preview caster.</summary>
        public CombatTarget Health { get; }
        internal event Action<Vector3, float, float> DummyDamaged;
        /// <inheritdoc/>
        public float Radius => Health.Radius;
        /// <inheritdoc/>
        public bool IsAlive => Health.IsAlive;
        /// <inheritdoc/>
        public float MaxHp => Health.MaxHp;
        /// <inheritdoc/>
        public void ApplyHealing(float amount, ISkillCaster source) => Health.ApplyHealing(amount, source);
        private readonly ListTargetProvider _provider = new ListTargetProvider();
        private readonly List<CombatTarget> _targets = new List<CombatTarget>();
        private readonly List<Vector3> _spawns = new List<Vector3>();
        private readonly List<CombatTarget> _dummies = new();
        private readonly List<CombatTarget> _enemyPool = new();
        private readonly List<Opponent> _enemies = new();
        private readonly float _originalPlayerHealth;
        private float _hitImmunity, _hitPush;
        private double _protectedUntil;
        public bool FightingEnemies { get; private set; }
        internal IReadOnlyList<Opponent> Enemies => _enemies;
        private void EnemyHit(float amount, Vector2 scaledDirection)
        {
            if (!IsAlive || Health.IsInvincible || Time < _protectedUntil || amount <= 0) return;
            Health.ApplyDamage(amount, null);
            _protectedUntil = Time + _hitImmunity;
            Position += Executor.Walls.Limit(Position, scaledDirection * _hitPush, Radius);
            if (!IsAlive) Cancel();
        }
        private readonly bool _ownsScene;
        private bool _disposed;
        private readonly SkillReleaseSession _release;
        private Vector2 _velocity;
        private readonly DashMotion _dash = new();
        /// <summary>Optional host dash values sampled from the same asset as the game.</summary>
        public static Func<(float distance, float duration, float cooldown)?> DashSettings { get; set; }
        /// <summary>Optional host movement tuning, sampled live without running main-scene physics.</summary>
        public static Func<(float speed, float acceleration, float deceleration)?> MovementSettings { get; set; }
        /// <summary>Optional host collision radius, hit push and flash, sampled on bind.</summary>
        public static Func<SkillDefinition, (float radius, float push, float flash)?> PracticeSettings { get; set; }
        private (float radius, float push, float flash)? _practice;
        /// <summary>Input branch currently selected for previews and casts.</summary>
        public SkillKind PreviewSlot { get; private set; }
        /// <summary>Whether the isolated preview is holding a charged attack.</summary>
        public bool IsCharging => _release.IsCharging;
        /// <summary>Charge used by both execution and outlines.</summary>
        public float ChargeRatio => _release.ChargeRatio;
        public bool Repeating => _release.Repeating;
        public void StopRepeat() => _release.StopRepeat();
        /// <summary>Preview-only scene; never made the active editor scene.</summary>
        public Scene Scene { get; }
        /// <summary>Root owned by this simulation.</summary>
        public GameObject Root { get; }
        /// <summary>Original skill asset, read again on each cast.</summary>
        public SkillDefinition Skill { get; private set; }
        /// <summary>Shared gameplay executor.</summary>
        public SkillExecutor Executor { get; }
        /// <summary>Registered practice targets.</summary>
        public IReadOnlyList<CombatTarget> Targets => _targets;
        /// <inheritdoc/>
        public double Time { get; private set; }
        /// <inheritdoc/>
        public Vector3 Position { get; private set; } = new Vector3(0, -5, 0);
        /// <inheritdoc/>
        public Quaternion Rotation { get; private set; } = Quaternion.identity;
        /// <inheritdoc/>
        public int Team => 0;
        /// <summary>Current ground aim.</summary>
        public Vector3 LaunchAim(Vector3 fallback) => Aim;
        public Vector3 Aim { get; private set; } = new Vector3(0, 3, 0);
        /// <summary>Whether dummies patrol, respecting statuses and displacement.</summary>
        public bool MoveDummies { get; set; }
        private float _practiceHealth;
        /// <summary>Rebuilds the encounter with the selected dummy health.</summary>
        public void SetPracticeHealth(float health)
        {
            if (health <= 0 || !float.IsFinite(health)) return;
            _practiceHealth = health;
            foreach (var target in _dummies) target.SetPracticeHealth(health);
            if (!FightingEnemies) Reset();
        }
        /// <summary>Creates a private preview scene, or uses a supplied preview-renderer scene.</summary>
        public PlaygroundSimulation(Scene scene = default)
        {
            if (scene.IsValid() && !EditorSceneManager.IsPreviewScene(scene))
                throw new ArgumentException("Playground requires a preview scene.");
            _ownsScene = !scene.IsValid(); Scene = _ownsScene ? EditorSceneManager.NewPreviewScene() : scene;
            Root = new GameObject("Ability Studio isolated playground") { hideFlags = HideFlags.HideAndDontSave };
            SceneManager.MoveGameObjectToScene(Root, Scene);
            Health = Root.AddComponent<CombatTarget>(); Health.SetTeam(Team); Health.ResetTarget();
            _originalPlayerHealth = Health.MaxHp;
            Executor = new SkillExecutor(this, _provider);
            Executor.Walls.Arena = Playground.PlaygroundArena.FloorRect;
            _release = new SkillReleaseSession(Executor);
            AddDummy(new Vector3(-3, 3, 0)); AddDummy(new Vector3(0, 5, 0)); AddDummy(new Vector3(3, 3, 0));
        }
        /// <summary>Switches assets and cancels old casts/statuses without changing either asset.</summary>
        public void Bind(SkillDefinition skill)
        {
            Skill = skill;
            _practice = PracticeSettings?.Invoke(skill);
            foreach (var target in _dummies) target.SetPracticeSettings(_practice);
            PreviewSlot = skill == null ? SkillKind.NormalAttack : skill.WeaponMode
                ? (skill.ReleaseFor(SkillKind.NormalAttack) != null ? SkillKind.NormalAttack : SkillKind.SpecialAttack) : skill.Kind;
            Reset();
        }
        /// <summary>Adds a target without adding anything to the host scene.</summary>
        public CombatTarget AddDummy(Vector3? position = null)
        {
            if (FightingEnemies || _targets.Count >= 24) return null;
            var point = position ?? new Vector3((_targets.Count % 7 - 3) * 2, 1 + _targets.Count / 7 * 2, 0);
            var target = CreateTarget("Dummy " + (_targets.Count + 1));
            target.transform.position = point;
            target.SetPracticeSettings(_practice);
            if (_practiceHealth > 0) target.SetPracticeHealth(_practiceHealth);
            _dummies.Add(target);
            _targets.Add(target); _spawns.Add(point); _provider.Add(target); return target;
        }

        private CombatTarget CreateTarget(string name)
        {
            var go = new GameObject(name) { hideFlags = HideFlags.HideAndDontSave };
            SceneManager.MoveGameObjectToScene(go, Scene); go.transform.SetParent(Root.transform);
            var target = go.AddComponent<CombatTarget>(); target.ResetTarget();
            target.Damaged += lost => DummyDamaged?.Invoke(target.Position, target.Radius * 2, lost);
            return target;
        }

        /// <summary>Switches only this isolated world. Empty selection restores the original practice targets.</summary>
        public void SetEnemies(IReadOnlyList<EnemySettings> selection, float playerHealth, float immunity, float push)
        {
            foreach (var target in _targets)
            {
                _provider.Remove(target);
                target.gameObject.SetActive(false);
            }
            foreach (var enemy in _enemies) enemy.Reset();
            _targets.Clear();
            _enemies.Clear();
            FightingEnemies = selection.Count > 0;
            _hitImmunity = immunity;
            _hitPush = push;
            Health.SetPracticeHealth(FightingEnemies ? playerHealth : _originalPlayerHealth);
            if (!FightingEnemies) _targets.AddRange(_dummies);
            foreach (var type in selection)
            {
                for (int i = 0; i < type.Count; i++)
                {
                    int index = _targets.Count;
                    if (index == _enemyPool.Count) _enemyPool.Add(CreateTarget("Preview enemy"));
                    var body = _enemyPool[index];
                    body.SetPracticeSettings((type.Radius, type.Immovable ? 0 : type.Push, type.Flash));
                    body.SetPracticeHealth(type.Health);
                    _targets.Add(body);
                    _enemies.Add(new Opponent(this, body, type));
                }
            }
            foreach (var target in _targets)
            {
                target.gameObject.SetActive(true);
                _provider.Add(target);
            }
            Reset();
        }
        /// <summary>Updates aim and facing without changing position.</summary>
        public void SetAim(Vector3 point)
        {
            if (!float.IsFinite(point.x) || !float.IsFinite(point.y)) return;
            Aim = new Vector3(point.x, point.y, 0);
            var direction = Aim - Position;
            if (direction.sqrMagnitude > .0001f) Rotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        }
        /// <summary>Dash independently of the current charge or held attack.</summary>
        public bool TryDash(Vector2 movement)
        {
            if (_disposed || !IsAlive || Health.IsStunned || Health.IsMoving) return false;
            var tuning = DashSettings?.Invoke();
            if (!tuning.HasValue) return false;
            var (distance, duration, cooldown) = tuning.Value;
            if (!_dash.TryStart(movement, Time, distance, duration, cooldown)) return false;
            Health.IsInvincible = true;
            _velocity = Vector2.zero;
            return true;
        }

        private Vector2 StepDash(float delta)
        {
            var tuning = DashSettings?.Invoke();
            if (!tuning.HasValue || !IsAlive || Health.IsStunned || Health.IsMoving)
            {
                _dash.Stop();
                return Vector2.zero;
            }
            var step = _dash.Step(delta, tuning.Value.distance, tuning.Value.duration);
            Vector2 allowed = Executor.Walls.Limit(Position, step, Radius);
            if (allowed != step) _dash.Stop();
            return allowed;
        }

        /// <summary>Casts the selected skill at current aim.</summary>
        public CastResult Press(SkillKind slot)
        {
            if (FightingEnemies && !IsAlive) return CastResult.Invalid;
            if (IsCharging) return CastResult.Busy;
            PreviewSlot = Skill != null && !Skill.WeaponMode ? Skill.Kind : slot;
            var result = _release.PressHeld(Skill, this, Aim, PreviewSlot);
            if (result != CastResult.Charging) RestoreGuide();
            return result;
        }
        /// <summary>Releases a held attack with the current pointer aim.</summary>
        public CastResult Release()
        {
            var result = _release.Release(Aim);
            RestoreGuide();
            return result;
        }
        private void RestoreGuide()
        {
            if (PreviewSlot == SkillKind.SpecialAttack && Skill?.ReleaseFor(SkillKind.NormalAttack) != null &&
                Skill.AttacksFor(PreviewSlot).Any(a => a is ProjectileAttack p && p.AimMode == 1 || a is ConeAttack cone && cone.AimMode == 1 || a is LineThrustAttack line && line.Priority == 1))
                PreviewSlot = SkillKind.NormalAttack;
        }
        /// <summary>Cancels input without spending cooldown or affecting other worlds.</summary>
        public void Cancel()
        {
            _release.Cancel(); RestoreGuide();
            _dash.Stop(); Health.IsInvincible = false;
        }
        /// <summary>Advances one deterministic time step. Input is a normalized XY movement intention.</summary>
        public void Tick(float delta, Vector2 movement = default)
        {
            if (_disposed || !float.IsFinite(delta) || delta <= 0 || FightingEnemies && !IsAlive) return;
            if (Skill != null && Skill.AreaGraph && !Skill.DualAttack) PreviewSlot = SkillKind.NormalAttack;
            Time += delta; _release.Tick(delta);
            _dash.Remember(movement);
            var move = _dash.Active ? StepDash(delta) : Walk(delta, movement);
            var next = (Vector2)Position + move;
            Position = new Vector3(Mathf.Clamp(next.x, -13, 13), Mathf.Clamp(next.y, -10, 10), 0);
            if ((Vector2)Position != next) _dash.Stop();
            Health.IsInvincible = _dash.Active || Time < _protectedUntil;
            SetAim(Aim);
            Executor.Tick(delta);
            foreach (var enemy in _enemies) enemy.Prepare();
            for (int i = 0; i < _targets.Count; i++)
            {
                var target = _targets[i];
                if (FightingEnemies)
                {
                    _enemies[i].Tick(delta);
                    continue;
                }
                target.Tick(delta);
                if (MoveDummies)
                {
                    float direction = Math.Sin(Time * .5 + i) >= 0 ? 1 : -1;
                    target.MoveVoluntarily(Vector3.right * (direction * 2 * delta));
                }
            }
        }

        private Vector2 Walk(float delta, Vector2 movement)
        {
            var tuning = MovementSettings?.Invoke();
            var intent = Vector2.ClampMagnitude(movement * _release.MovementScale, 1);
            if (tuning.HasValue)
            {
                var (speed, acceleration, deceleration) = tuning.Value;
                float duration = intent.sqrMagnitude > 0 ? acceleration : deceleration;
                _velocity = duration <= 0 ? intent * speed :
                    Vector2.MoveTowards(_velocity, intent * speed, speed / duration * delta);
            }
            else _velocity = Vector2.ClampMagnitude(movement, 1) * (6 * _release.MovementScale);
            return _velocity * delta;
        }
        /// <summary>Clears cooldowns, projectiles and statuses, restoring all spawn positions.</summary>
        public void Reset()
        {
            _velocity = Vector2.zero;
            _dash.Reset();
            Health.ResetTarget();
            Cancel(); Executor.Reset(); Time = 0; Position = new Vector3(0, -5, 0); MoveDummies = false;
            SetAim(new Vector3(0, 3, 0));
            _protectedUntil = 0;
            for (int i = 0; i < _targets.Count; i++)
            {
                _targets[i].ResetTarget();
                if (FightingEnemies)
                {
                    _enemies[i].Reset();
                    float angle = Mathf.PI * (i + .5f) / _targets.Count;
                    _targets[i].transform.position = Position + (Aim - Position).magnitude *
                        new Vector3(Mathf.Cos(angle), Mathf.Sin(angle));
                }
                else _targets[i].transform.position = _spawns[i];
            }
        }
        /// <summary>Host-supplied combat values for a preview group, sampled on selection or reset.</summary>
        public sealed class EnemySettings
        {
            public string Name;
            public Color Color;
            public int Count;
            public float Health, Radius, Speed, Push, Flash;
            /// <summary>Optional host tint sampled only during the normalized windup.</summary>
            public Func<float, Color> WarningTint;
            public bool Immovable;
            public Func<Rect?, Action<float, Vector2>, EnemyActions> CreateActions;
        }

        /// <summary>Host attack callbacks run only on the preview clock.</summary>
        public abstract class EnemyActions
        {
            public bool Warning;
            public float Progress, WarningRadius, WaveWidth, WaveReach;
            public Vector3 WarningCenter, Heading, WaveOrigin, WaveFront;
            public bool Flying;
            public float Stretch, Turn, Shift;
            public abstract void Prepare(double time, float gap, bool eligible);
            public abstract Vector2? Advance(double time, float delta, Vector2 body, Vector2 player,
                float radius, bool vulnerable, bool controlled);
            public abstract void Obstacle();
            public abstract void Reset();
        }

        internal sealed class Opponent
        {
            private readonly PlaygroundSimulation _world;
            private readonly CombatTarget _body;
            internal EnemySettings Settings { get; }
            internal EnemyActions Actions { get; }
            internal bool Warning => Actions.Warning;
            internal Color Tint => Warning ? Settings.WarningTint?.Invoke(Actions.Progress) ?? Color.yellow : Settings.Color;
            private bool Controlled => _body.IsStunned || _body.IsMoving || _body.HeldBy != null;

            internal Opponent(PlaygroundSimulation world, CombatTarget body, EnemySettings settings)
            {
                _world = world;
                _body = body;
                Settings = settings;
                Actions = settings.CreateActions(world.Executor.Walls.Arena, world.EnemyHit);
            }

            internal void Reset() => Actions.Reset();

            internal void Prepare()
            {
                float gap = Vector3.Distance(_world.Position, _body.Position) - _body.Radius - _world.Radius;
                Actions.Prepare(_world.Time, gap, _body.IsAlive && !Controlled && !_world.Health.IsInvincible);
            }

            internal void Tick(float delta)
            {
                if (Settings.Immovable && (_body.IsMoving || _body.HeldBy != null)) _body.ReleaseGrip();
                bool controlled = Controlled;
                _body.Tick(delta);
                var motion = Actions.Advance(_world.Time, delta, _body.Position, _world.Position, _world.Radius,
                    _world.IsAlive && !_world.Health.IsInvincible && _world.Time >= _world._protectedUntil,
                    controlled || !_body.IsAlive || !_world.IsAlive);
                if (motion.HasValue)
                {
                    if (motion.Value != Vector2.zero)
                    {
                        Vector3 step = _world.Executor.Walls.Limit(_body.Position, motion.Value, _body.Radius);
                        if (step.sqrMagnitude + 1e-6f < motion.Value.sqrMagnitude) Actions.Obstacle();
                        _body.MoveVoluntarily(step);
                    }
                    return;
                }
                var toPlayer = _world.Position - _body.Position;
                float gap = toPlayer.magnitude - _world.Radius - _body.Radius;
                if (gap > 0) Move(toPlayer.normalized * Mathf.Min(gap, Settings.Speed * delta));
            }

            private void Move(Vector3 step)
            {
                // Keep the front rank from collapsing into a single target on approach.
                foreach (var other in _world._targets)
                {
                    if (other == _body || !other.IsAlive) continue;
                    Vector3 offset = _body.Position + step - other.Position;
                    float overlap = _body.Radius + other.Radius - offset.magnitude;
                    if (overlap > 0) step += offset.normalized * overlap;
                }
                _body.MoveVoluntarily(_world.Executor.Walls.Limit(_body.Position, step, _body.Radius));
            }
        }

        /// <summary>Releases preview objects and owned scene. Safe to call more than once.</summary>
        public void Dispose()
        {
            if (_disposed) return; _disposed = true; Cancel(); Executor.Reset();
            if (Root != null) UnityEngine.Object.DestroyImmediate(Root);
            _targets.Clear(); _spawns.Clear(); _dummies.Clear(); _enemies.Clear(); _enemyPool.Clear();
            if (_ownsScene && Scene.IsValid()) EditorSceneManager.ClosePreviewScene(Scene);
        }
    }
}
