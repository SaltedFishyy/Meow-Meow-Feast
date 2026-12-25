using System;
using MMF.Data;
using UnityEngine;

namespace MMF.Combat
{
    /// <summary>Stops a fed customer and fades its sprite before removal.</summary>
    public sealed class Customer : MonoBehaviour
    {
        [SerializeField] private CustomerTuning _tuning = null;
        [SerializeField] private MonsterDefinition _definition = null;
        private Monster _monster;
        private MonsterAttack _attack;
        private CustomerStun _stun;
        private MonsterTargeting _targeting;
        private BoxCollider2D _collider;
        private Rigidbody2D _body;
        private SpriteRenderer _renderer;
        private CustomerCondition _condition;
        private bool _fed;
        private float _elapsed;
        private Color _startColor;
        private Transform _carrier;
        private Transform _upright;
        private Vector3 _groundOffset;

        /// <summary>Whether another player already holds this customer.</summary>
        public bool Carried => _carrier != null;

        /// <summary>Bound customers stay on their seat until removal.</summary>
        public bool Seated { get; private set; }

        internal event Action SeatedChanged;
        internal event Action CarryEnded;

        /// <summary>Raised when the fed customer is ready to be removed.</summary>
        public event Action<Monster> Purified;

        /// <summary>Raised when this customer turns into a zombie.</summary>
        public event Action<Monster> Turned;

        /// <summary>Current progress for the overhead bar.</summary>
        public float Progress => _condition.Progress;

        private void Awake()
        {
            _condition = new CustomerCondition(_tuning.StartProgress);
            _condition.Turned += () => Turned?.Invoke(_monster);
            _monster = GetComponent<Monster>();
            _attack = GetComponent<MonsterAttack>();
            _stun = GetComponent<CustomerStun>();
            _targeting = GetComponent<MonsterTargeting>();
            _collider = GetComponent<BoxCollider2D>();
            _body = GetComponent<Rigidbody2D>();
            _renderer = GetComponentInChildren<SpriteRenderer>();
            _upright = GetComponentInChildren<MMF.Core.UprightVisual>()?.transform;
        }

        internal void PickUp(Transform carrier, float height)
        {
            _carrier = carrier;
            transform.position = carrier.position;
            _groundOffset = _upright.localPosition;
            // UprightVisual resets its center every frame. Offset the pivot above it.
            _upright.position += _upright.up * height;
        }

        internal void Sit(Vector2 position)
        {
            Seated = true;
            if (Carried) PutDown();
            transform.position = position;
            SeatedChanged?.Invoke();
        }

        internal void PutDown()
        {
            if (Carried) transform.position = _carrier.position;
            _carrier = null;
            _upright.localPosition = _groundOffset;
            CarryEnded?.Invoke();
        }

        private void OnDisable()
        {
            if (Carried) PutDown();
        }

        private void LateUpdate()
        {
            if (Carried) transform.position = _carrier.position;
        }

        /// <summary>Accepts food once and immediately stops motion and collisions.</summary>
        public bool TryFeed()
        {
            if (_fed || _stun.Stunned || !_monster.isActiveAndEnabled) return false;

            _fed = true;
            _condition.Stop();
            _monster.enabled = false;
            _targeting.enabled = false;
            _attack.enabled = false;
            _collider.enabled = false;
            _body.simulated = false;
            _startColor = _definition.Color;
            _renderer.color = _startColor;
            return true;
        }

        private void Update()
        {
            if (Carried) transform.position = _carrier.position;
            _condition.Tick(Time.deltaTime, _tuning.TurnPerSecond);
            if (!_fed) return;

            _elapsed += Time.deltaTime;
            float duration = _tuning.PurifySeconds;
            float progress = duration > 0f ? _elapsed / duration : 1f;
            _renderer.color = Color.Lerp(_startColor, Color.white, progress);
            if (progress < 1f) return;

            enabled = false;
            Purified?.Invoke(_monster);
        }
    }
}
