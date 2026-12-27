using System.Collections.Generic;
using AbilityStudio.Model;
using AbilityStudio.Runtime;
using AbilityStudio.Playground;
using MMF.Data;
using MMF.Player;
using UnityEngine;
namespace MMF.Combat
{
    /// <summary>Routes the equipped workshop weapon through the shared executor in the main scene.</summary>
    [DisallowMultipleComponent]
    public sealed class WorkshopWeaponController : MonoBehaviour, ISkillCaster, ISkillTarget, IHealable, ISkillClock, ITargetProvider, ILaunchAim, ILaunchTargets
    {
        [SerializeField] private VisualTuning _visualTuning = null;
        [SerializeField] private Sprite _shadowSprite = null;
        private WorkshopLoadout _loadout;
        private SkillDefinition _weapon;
        private SkillExecutor _executor;
        private SkillReleaseSession _release;
        private PlayerAttack _attack;
        private MMF.Core.MapBounds _map;
        internal CombatWalls Walls => _executor.Walls;

        // Ability Studio exposes the shot list but keeps the position setter internal.
        private static readonly System.Action<SkillProjectile, Vector3> SetShotPosition =
            (System.Action<SkillProjectile, Vector3>)typeof(SkillProjectile).GetProperty(nameof(SkillProjectile.Position))
                .GetSetMethod(true).CreateDelegate(typeof(System.Action<SkillProjectile, Vector3>));

        internal void TranslateShots(Rect before, Vector2 delta)
        {
            if (_executor == null) return;
            var shots = _executor.Projectiles;
            for (int i = 0; i < shots.Count; i++)
            {
                var shot = shots[i];
                if (before.Contains(shot.Position)) SetShotPosition(shot, shot.Position + (Vector3)delta);
            }
        }
        private PlayerBackpack _backpack;
        private PlayerHealth _health;
        private PlayerInputReader _input;
        private PlayerInteractor _interactor;
        private Collider2D _collider;
        private Quaternion _rotation = Quaternion.identity;
        private float _pendingHealing;
        private SkillInputKey? _heldKey;
        private bool _chargeInside;
        private bool Inside => _attack.Truck != null && _attack.Truck.ExteriorRect.Contains(Position);
        public bool PressInput(SkillInputKey key, Vector2 aim)
        {
            if (!HasWeapon) return false;
            if (key != SkillInputKey.MouseLeft && (key != SkillInputKey.MouseRight || !_weapon.DualAttack)) return false;
            var slot = key == SkillInputKey.MouseRight ? SkillKind.SpecialAttack :
                _weapon.WeaponMode ? SkillKind.NormalAttack : _weapon.Kind;
            bool result = PressSlot(aim, slot, mouseClick: true);
            if (result && _release.IsCharging) _heldKey = key;
            return result;
        }
        public void ReleaseInput(SkillInputKey key, Vector2 aim)
        {
            if (key == SkillInputKey.MouseLeft) _release.StopRepeat();
            if (_heldKey == key) { Release(aim); _heldKey = null; }
        }
        internal float MovementScale => _release?.MovementScale ?? 1f;
        internal SwingStyle PendingSwing => _executor.PendingSwing(this);
        internal string PreviewPort => PendingSwing?.Finishing == true || _release.IsCharging && _release.Slot == SkillKind.SpecialAttack
            ? BindingRules.Special : BindingRules.Normal;
        private double _nextLoad;
        public bool HasWeapon { get { RefreshWeapon(); return _weapon != null; } }
        public float DamageMultiplier { get; set; } = 1f;
        public Vector3 Position => transform.position;
        public Quaternion Rotation => _rotation;
        public int Team => 0;
        public float Radius => _collider == null ? 0 : Mathf.Max(_collider.bounds.extents.x, _collider.bounds.extents.y);
        public bool IsAlive => isActiveAndEnabled && (_health == null || !_health.IsDown);
        public float MaxHp => _health == null ? 0 : _health.Max;
        public double Time => UnityEngine.Time.timeAsDouble;
        public Vector3 LaunchAim(Vector3 fallback) =>
            _input != null && _input.TryGetMouseWorldPosition(out var point) ? (Vector3)point : fallback;

        public IEnumerable<ISkillTarget> Targets => CaptureLaunchTargets();

        public IEnumerable<ISkillTarget> CaptureLaunchTargets()
        {
            // Capture the launch side, but enumerate the live roster on each hit check.
            return TargetsOnSide(Inside);
        }

        private IEnumerable<ISkillTarget> TargetsOnSide(bool inside)
        {
            foreach (var target in MonsterSkillTarget.Active)
                if (target != null && target.gameObject.scene == gameObject.scene &&
                    (_attack.Truck == null || _attack.Truck.ExteriorRect.Contains(target.Position) == inside))
                    yield return target;
        }
        private void Awake()
        {
            _backpack = GetComponent<PlayerBackpack>();
            _attack = GetComponent<PlayerAttack>(); _health = GetComponent<PlayerHealth>();
            _input = GetComponent<PlayerInputReader>(); _interactor = GetComponent<PlayerInteractor>();
            _collider = GetComponent<Collider2D>();
            _executor = new SkillExecutor(this, this); _release = new SkillReleaseSession(_executor);
            foreach (var map in FindObjectsByType<MMF.Core.MapBounds>(FindObjectsInactive.Exclude))
                if (map.gameObject.scene == gameObject.scene) { _map = map; break; }
            var camera = Camera.main;
            if (camera != null && !camera.TryGetComponent<AudioListener>(out _) && FindAnyObjectByType<AudioListener>() == null)
                camera.gameObject.AddComponent<AudioListener>();
            var visuals = gameObject.AddComponent<WorkshopWeaponView>(); visuals.Bind(_executor, this, camera, _visualTuning, _shadowSprite);
            var feedback = gameObject.AddComponent<PlaygroundHitFeedback>(); feedback.Bind(_executor, camera);
            gameObject.AddComponent<WorkshopAttackPreview>().Bind(this);
            RefreshWeapon();
        }
        private void RefreshWalls()
        {
            if (_attack.Truck != null) Walls.Solids = _attack.Truck.CombatWalls;
            if (_map != null) Walls.Arena = _map.PlayableRect.width > 0 ? _map.PlayableRect : _map.WorldRect;
        }
        private void RefreshWeapon()
        {
            if (_loadout == null && UnityEngine.Time.realtimeSinceStartupAsDouble >= _nextLoad)
            {
                _loadout = Resources.Load<WorkshopLoadout>(WorkshopLoadout.ResourceName);
                _nextLoad = UnityEngine.Time.realtimeSinceStartupAsDouble + .3;
            }
            var item = _backpack == null || _backpack.Model == null ? null : _backpack.ItemAt(_backpack.Model.SelectedSlot);
            var selected = item == null || _loadout == null || item.WorkshopWeapon != _loadout.PlayerOne ? null : item.WorkshopWeapon;
            if (selected == _weapon) return;
            // Selection cancels an uncommitted charge, never a launched shot or cooldown.
            _executor.ClearCooldownHint();
            Cancel(); _weapon = selected; _pendingHealing = 0;
        }
        public bool TryGetPreview(out SkillDefinition skill, out Vector3 aim, out float charge)
        {
            skill = null; aim = default; charge = 0;
            if (!HasWeapon || !IsAlive || !_loadout.ShowAttackPreview || _input == null || !_input.isActiveAndEnabled ||
                (_interactor != null && !_interactor.CanDrop) || !_input.TryGetMouseWorldPosition(out var point)) return false;
            Aim(point); skill = _weapon; aim = point; charge = _release.IsCharging ? _release.ChargeRatio : 1;
            return true;
        }
        private void Aim(Vector2 aim)
        {
            Vector2 direction = aim - (Vector2)Position;
            if (direction.sqrMagnitude > .000001f) _rotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        }
        /// <summary>Begins the normal attack, or the only legacy skill branch.</summary>
        public bool Press(Vector2 aim)
        {
            if (!HasWeapon || !IsAlive) return false;
            return PressSlot(aim, _weapon.WeaponMode ? SkillKind.NormalAttack : _weapon.Kind);
        }
        private bool PressSlot(Vector2 aim, SkillKind slot, bool mouseClick = false)
        {
            if (!IsAlive || _weapon == null || (_interactor != null && !_interactor.CanDrop)) return false;
            RefreshWalls();
            Aim(aim);
            if (mouseClick) _executor.ShowCooldownAt(_weapon, this, slot, aim);
            if (!_release.IsCharging) _chargeInside = Inside;
            var result = _release.PressHeld(_weapon, this, aim, slot);
            return result == CastResult.Success || result == CastResult.Charging || result == CastResult.Buffered;
        }
        public void Release(Vector2 aim)
        {
            RefreshWeapon();
            if (!IsAlive || (_input != null && !_input.isActiveAndEnabled) || (_release.IsCharging && Inside != _chargeInside)) { Cancel(); return; }
            RefreshWalls();
            Aim(aim); if (_release.IsCharging) _release.Release(aim);
        }
        internal void CancelBufferedAttack() { if (_release.Buffered) Cancel(); }
        public void Cancel() { _release?.Cancel(); _executor?.CancelGrip(this); _executor?.ClearCombo(this); _heldKey = null; }
        private void Update()
        {
            RefreshWalls();
            RefreshWeapon();
            if (!IsAlive || (_input != null && !_input.isActiveAndEnabled)) { Cancel(); _executor.Reset(); return; }
            if ((_release.Buffered || _release.Repeating) && _interactor != null && !_interactor.CanDrop) Cancel();
            if (_release.IsCharging && Inside != _chargeInside) Cancel();
            _release.Tick(UnityEngine.Time.deltaTime);
            if (!_release.IsCharging) _heldKey = null;
            _executor.Tick(UnityEngine.Time.deltaTime);
        }
        public void ApplyHealing(float amount, ISkillCaster source)
        {
            if (_health == null || !IsAlive || !float.IsFinite(amount) || amount <= 0) return;
            _pendingHealing = Mathf.Min(_health.Max - _health.Current, _pendingHealing + amount);
            int points = Mathf.FloorToInt(_pendingHealing); _pendingHealing -= points; _health.Heal(points);
        }
        private void OnDisable() { Cancel(); _executor?.Reset(); }
    }
}
