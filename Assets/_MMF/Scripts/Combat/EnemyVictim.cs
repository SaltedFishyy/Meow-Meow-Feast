using AbilityStudio.Runtime;
using MMF.Player;
using MMF.Truck;
using UnityEngine;

namespace MMF.Combat
{
    /// <summary>Adapts an existing player or the nearest point on the truck to a hostile skill.</summary>
    internal sealed class EnemyVictim : ISkillTarget, IDamageable
    {
        private readonly PlayerHealth _player;
        private readonly TruckArea _truck;
        private readonly TruckHealth _health;
        private readonly PlayerHitReaction _reaction;
        private readonly Rigidbody2D _body;
        private readonly ContactFilter2D _filter = new() { useTriggers = false };
        private readonly RaycastHit2D[] _hits = new RaycastHit2D[32];
        private float _scale = 1;
        internal readonly Collider2D Collider;
        internal readonly ISkillCaster Weapon;
        private readonly System.Action<float, Vector2> _previewHit;
        internal Vector2 Contact;
        internal float PreviewRadius;
        internal bool PreviewAvailable;
        public Vector3 Position => _player != null ? _body.position : Contact;
        public float Radius => Collider == null ? PreviewRadius : Mathf.Max(Collider.bounds.extents.x, Collider.bounds.extents.y);
        public int Team => 0;
        internal bool Available => _previewHit != null ? PreviewAvailable : _player != null && _player.isActiveAndEnabled && !_player.IsDown && !_truck.Contains(Position);
        public bool IsAlive => _health != null ? _health.CanBeHit : Available && (_previewHit != null || _player.CanBeHit);
        public float CurrentHp => _health != null ? _health.Current : _player != null ? _player.Current : (PreviewAvailable ? 1 : 0);
        public float MaxHp => _health != null ? _health.Max : _player != null ? _player.Max : 1;
        public float Armor => 0;

        internal EnemyVictim(System.Action<float, Vector2> hit) => _previewHit = hit;

        internal EnemyVictim(TruckHealth health) => _health = health;

        internal EnemyVictim(PlayerHealth player, TruckArea truck)
        {
            _player = player;
            _truck = truck;
            _reaction = player.GetComponent<PlayerHitReaction>();
            _body = player.GetComponent<Rigidbody2D>();
            Collider = player.GetComponent<Collider2D>();
            Weapon = player.GetComponent<WorkshopWeaponController>();
        }

        public void ApplyDamage(float amount, ISkillCaster source)
        {
            if (!IsAlive || amount <= 0 || !(source is EnemySkillAttack attack)) return;
            if (_health != null)
            {
                int damage = attack.Definition.TruckDamage;
                if (!attack.CanDamageTruck || damage <= 0) return;
                // IsAlive checked the truck before impact. A lethal hit can refill it immediately.
                _health.TakeHit(damage);
                attack.TruckHit();
            }
            else HitPlayer(amount, (Position - source.Position).normalized, attack.PushScale);
            attack.StopTravel();
        }

        internal void HitPlayer(float amount, Vector2 direction, float pushScale)
        {
            if (_previewHit != null) { _previewHit(amount, direction * pushScale); return; }
            _scale = pushScale;
            _player.TakeHit(Mathf.RoundToInt(amount), direction);
        }

        internal void ScaleReaction()
        {
            if (_scale == 1 || _reaction == null) return;
            if (!_reaction.IsKnockingBack) { _scale = 1; return; }
            Vector2 velocity = _body.linearVelocity * _scale;
            if (_scale > 1 && velocity.sqrMagnitude > 0)
            {
                Vector2 direction = velocity.normalized;
                float distance = velocity.magnitude * Time.fixedDeltaTime;
                int count = _body.Cast(direction, _filter, _hits, distance + .002f);
                for (int i = 0; i < count; i++)
                {
                    var hit = _hits[i];
                    if (!Physics2D.GetIgnoreCollision(Collider, hit.collider) && Vector2.Dot(hit.normal, direction) < 0)
                        distance = Mathf.Min(distance, Mathf.Max(0, hit.distance - .002f));
                }
                velocity = direction * (distance / Time.fixedDeltaTime);
            }
            _body.linearVelocity = velocity;
        }
    }
}
