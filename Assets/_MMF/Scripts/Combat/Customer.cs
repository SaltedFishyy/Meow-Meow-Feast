using System;
using MMF.Data;
using UnityEngine;

namespace MMF.Combat
{
    /// <summary>Manages carrying, seated feeding and removal after cure.</summary>
    public sealed class Customer : MonoBehaviour
    {
        [SerializeField] private CustomerTuning _tuning = null;
        private Monster _monster;
        private MonsterAttack _attack;
        private MonsterTargeting _targeting;
        private BoxCollider2D _collider;
        private Rigidbody2D _body;
        private SpriteRenderer _renderer;
        private CustomerCondition _condition;
        private Camera _view;
        private CustomerStun _stun;
        private CustomerEncounter _encounter;
        internal CustomerWander Wander { get; private set; }
        private bool _cured;
        private float _elapsed;
        private Color _startColor;
        private Transform _carrier;
        private Transform _upright;
        private Vector3 _groundOffset;

        /// <summary>Species assigned at spawn, or null for the original template.</summary>
        public SpeciesDefinition Species { get; private set; }

        internal void SetSpecies(SpeciesDefinition species)
        {
            Species = species;
            if (species.Sprite != null) _renderer.sprite = species.Sprite;
            _monster.SetBaseColor(species.Color);
        }

        /// <summary>Whether another player already holds this customer.</summary>
        public bool Carried => _carrier != null;

        /// <summary>Customers without encounter tracking count as already met.</summary>
        public bool HasMet => _encounter == null || !_encounter.Waiting;

        /// <summary>Bound customers stay on their seat until removal.</summary>
        public bool Seated { get; private set; }

        internal event Action SeatedChanged;
        internal event Action CarryEnded;

        /// <summary>Raised when the cured customer is ready to be removed.</summary>
        public event Action<Monster> Purified;

        /// <summary>Raised when this customer turns into a zombie.</summary>
        public event Action<Monster> Turned;

        /// <summary>Raised for an accepted favorite dish before it can trigger purification.</summary>
        public event Action FavoriteEaten;

        /// <summary>Reports the species and dish for permanent preference records.</summary>
        public static event Action<SpeciesDefinition, DishDefinition> FavoriteDishEaten;

        /// <summary>Current progress for the overhead bar.</summary>
        public float Progress => _condition.Progress;

        /// <summary>Whether snacks currently prevent decay.</summary>
        public bool IsPaused => _condition.IsPaused;

        private void Awake()
        {
            Wander = GetComponent<CustomerWander>();
            _stun = GetComponent<CustomerStun>();
            _condition = new CustomerCondition(_tuning.StartProgress);
            _condition.Turned += () => Turned?.Invoke(_monster);
            _monster = GetComponent<Monster>();
            _attack = GetComponent<MonsterAttack>();
            _condition.Cured += BeginPurification;
            _targeting = GetComponent<MonsterTargeting>();
            _collider = GetComponent<BoxCollider2D>();
            _body = GetComponent<Rigidbody2D>();
            _renderer = GetComponentInChildren<SpriteRenderer>();
            _upright = GetComponentInChildren<MMF.Core.UprightVisual>()?.transform;
        }

        internal void WaitForEncounter(Camera view)
        {
            _view = view;
            _encounter = new CustomerEncounter(_condition);
        }

        internal void PickUp(Transform carrier, float height)
        {
            _encounter?.Meet();
            _carrier = carrier;
            transform.position = carrier.position;
            _groundOffset = _upright.localPosition;
            // UprightVisual resets its center every frame. Offset the pivot above it.
            _upright.position += _upright.up * height;
        }

        internal void Sit(Vector2 position)
        {
            _encounter?.Meet();
            Seated = true;
            if (Carried) PutDown();
            transform.position = position;
            _body.bodyType = RigidbodyType2D.Static;
            _body.simulated = true;
            _collider.isTrigger = true;
            _collider.enabled = true;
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

        /// <summary>Whether this customer can share a meal now.</summary>
        public bool CanEat => Seated && !_cured && Progress > 0f && Progress < 100f;

        /// <summary>Consumes a cooked dish only while seated and still curable.</summary>
        public void TryFeed(DishDefinition dish)
        {
            if (!CanEat || dish == null) return;

            bool favorite = Species != null && Species.Likes(dish);
            float multiplier = favorite ? _tuning.FavoriteMultiplier : 1f;
            float pause = dish.PauseSeconds * multiplier;
            float gain = dish.ProgressGain * multiplier;
            if (favorite)
            {
                FavoriteEaten?.Invoke();
                FavoriteDishEaten?.Invoke(Species, dish);
            }

            if (dish.Kind == DishDefinition.DishKind.Snack)
                _condition.EatSnack(pause, gain, _tuning.SnackRepeat);
            else
                _condition.EatMain(gain, pause);
        }

        private void BeginPurification()
        {
            _cured = true;
            _monster.enabled = false;
            _targeting.enabled = false;
            _attack.enabled = false;
            _collider.enabled = false;
            _body.simulated = false;
            _startColor = _monster.BaseColor;
            _renderer.color = _startColor;
        }

        private void Update()
        {
            if (Carried) transform.position = _carrier.position;
            if (_encounter == null) _condition.Tick(Time.deltaTime, _tuning.TurnPerSecond);
            else
            {
                bool seen = _encounter.Waiting && (_stun.Provoked || _stun.Stunned ||
                    MMF.Core.CameraView.Contains(_view, transform.position,
                        body: _renderer.sprite.bounds.size * transform.lossyScale.x));
                _encounter.Tick(seen, Time.deltaTime, _tuning.TurnPerSecond);
            }
            if (!_cured) return;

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
