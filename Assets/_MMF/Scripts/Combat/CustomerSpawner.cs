using System.Collections.Generic;
using MMF.Core;
using MMF.Data;
using UnityEngine;

namespace MMF.Combat
{
    /// <summary>Creates customers at random map positions and removes each customer on transformation or purification.</summary>
    public sealed class CustomerSpawner : MonoBehaviour
    {
        [SerializeField] private CustomerTuning _tuning = null;
        [SerializeField] private Customer _template = null;
        [SerializeField] private TurnedZombies _zombies = null;
        [SerializeField] private SpeciesDefinition[] _species = null;
        [SerializeField] private CustomerWorldTuning _world = null;
        [SerializeField] private WorldZones _zones = null;
        private const float InitialSpacing = 8f;
        private Camera _view;
        private Vector2[] _positions;
        private int _placed;
        private Sprite _defaultSprite;
        private Vector2 _bodySize;
        private Vector2? _fallback;
        private Vector2? _ordinaryPoint;
        private bool _preferEdge;
        private Rect? _homePatch;
        private System.Func<Vector2, bool> _accept;
        private int Limit => _world == null ? _tuning.MaxCount : _world.MaxCount;
        private CustomerWander _wander;
        private int _activeCount;
        private float _elapsed;
        private readonly List<(Customer customer, SpriteRenderer body)> _customers =
            new List<(Customer, SpriteRenderer)>();

        /// <summary>Live customers and their body sprites in spawn order, including passengers.</summary>
        public IReadOnlyList<(Customer customer, SpriteRenderer body)> Customers => _customers;

        /// <summary>Raised only when a customer's purification finishes.</summary>
        public event System.Action CustomerPurified;

        /// <summary>Raised after a customer has been replaced by a zombie.</summary>
        public event System.Action CustomerTurned;

        private void Awake()
        {
            _wander = _template.GetComponent<CustomerWander>();
            if (_world != null) _defaultSprite = _template.GetComponentInChildren<SpriteRenderer>(true).sprite;
        }

        private void Start()
        {
            if (_world != null)
            {
                _view = Camera.main;
                _positions = new Vector2[Mathf.Min(_world.InitialCount, Limit)];
                _accept = AcceptPoint;
                return;
            }
            int count = Mathf.Min(_tuning.InitialCount, _tuning.MaxCount);
            for (int i = 0; i < count; i++) SpawnCustomer();
        }

        private void Update()
        {
            // All Start methods (including tree placement and camera setup) have now run.
            if (_world != null && _placed < _positions.Length && _activeCount < Limit)
            {
                while (_placed < _positions.Length && _activeCount < Limit)
                {
                    if (!TrySpawnWorld(out Vector2 point)) return;
                    _positions[_placed++] = point;
                }
                return;
            }
            if (_activeCount >= Limit)
            {
                _elapsed = 0f;
                return;
            }

            float deltaTime = Time.deltaTime;
            if (deltaTime <= 0f) return;
            _elapsed += deltaTime;
            if (_elapsed < _tuning.Interval) return;

            if (_world != null && !TrySpawnWorld(out _)) return;
            _elapsed = 0f;
            if (_world == null) SpawnCustomer();
        }

        private void SpawnCustomer()
        {
            if (!_wander.TryPickPoint(out Vector2 position)) return;
            Customer customer = Create(position);
            if (_species == null || _species.Length == 0) return;
            SpeciesDefinition species = SpeciesDefinition.Pick(_species, Random.value);
            if (species != null) customer.SetSpecies(species);
        }

        /// <summary>Maps a uniform sample to the individual's lifelong roaming area.</summary>
        public static CustomerWander.Area PickArea(CustomerWander.Area home, float chance, float sample) =>
            chance >= 1f || sample < chance ? CustomerWander.Area.Everywhere : home;

        /// <summary>Rolls once per customer, including the upper endpoint of Random.value.</summary>
        public static bool PreferEdge(float chance, float sample) => chance >= 1f || sample < chance;

        /// <summary>Checks the inner edge of a home patch or the outside of the road network.</summary>
        public static bool IsNearEdge(Vector2 point, Rect? home, IReadOnlyList<Rect> roads, float distance)
        {
            if (home is Rect patch)
                return patch.Contains(point) &&
                    (point.x - patch.xMin <= distance || patch.xMax - point.x <= distance ||
                     point.y - patch.yMin <= distance || patch.yMax - point.y <= distance);

            bool nearby = false;
            for (int i = 0; i < roads.Count; i++)
            {
                Rect road = roads[i];
                if (road.Contains(point)) return false;
                var closest = new Vector2(Mathf.Clamp(point.x, road.xMin, road.xMax),
                    Mathf.Clamp(point.y, road.yMin, road.yMax));
                if ((point - closest).sqrMagnitude <= distance * distance) nearby = true;
            }
            return nearby;
        }

        private bool TrySpawnWorld(out Vector2 position)
        {
            SpeciesDefinition species = SpeciesDefinition.Pick(_species, Random.value);
            var area = PickArea(species.MainArea, _world.EverywhereChance, Random.value);
            int patch = area switch
            {
                CustomerWander.Area.Forest => WorldZones.PickByArea(_zones.Forests, Random.value),
                CustomerWander.Area.Grass => WorldZones.PickByArea(_zones.Grasslands, Random.value),
                _ => 0
            };
            _wander.SetRange(_zones, area, patch);
            Sprite sprite = species.Sprite != null ? species.Sprite : _defaultSprite;
            _bodySize = sprite.bounds.size * _wander.BodySize;
            _fallback = null;
            _ordinaryPoint = null;
            _preferEdge = PreferEdge(_world.EdgeChance, Random.value);
            _homePatch = area switch
            {
                CustomerWander.Area.Forest => _zones.Forests[patch],
                CustomerWander.Area.Grass => _zones.Grasslands[patch],
                _ => null
            };
            Physics2D.SyncTransforms();
            if (!_wander.TryPickPoint(_world.TruckDistance, _accept, out position))
            {
                var candidate = _ordinaryPoint ?? _fallback;
                if (!candidate.HasValue) return false;
                position = candidate.Value;
            }
            Customer customer = Create(position);
            customer.SetSpecies(species);
            customer.Wander.SetRange(_zones, area, patch);
            customer.WaitForEncounter(_view);
            return true;
        }

        private bool AcceptPoint(Vector2 point)
        {
            if (CameraView.Contains(_view, point, body: _bodySize) ||
                Physics2D.OverlapBox(point, Vector2.one * _wander.BodySize, 0f, Physics2D.AllLayers) != null)
                return false;

            if (_placed < _positions.Length && !IsSpaced(point, _positions, _placed))
            {
                _fallback ??= point;
                return false;
            }
            if (IsNearEdge(point, _homePatch, _zones.Roads, _world.EdgeDistance) == _preferEdge) return true;
            _ordinaryPoint ??= point;
            return false;
        }

        /// <summary>Checks spacing against the already populated part of the opening batch.</summary>
        public static bool IsSpaced(Vector2 point, Vector2[] positions, int count)
        {
            for (int i = 0; i < count; i++)
                if (Vector2.Distance(point, positions[i]) < InitialSpacing) return false;
            return true;
        }

        private Customer Create(Vector2 position)
        {
            Customer customer = Instantiate(_template, position,
                _template.transform.rotation, transform);
            customer.name = "Customer";
            customer.Purified += OnPurified;
            customer.Turned += OnTurned;
            customer.SeatedChanged += ReleaseSlot;
            _activeCount++;
            _customers.Add((customer, customer.GetComponentInChildren<SpriteRenderer>(true)));
            customer.gameObject.SetActive(true);
            return customer;
        }

        private void OnPurified(Monster monster)
        {
            RemoveCustomer(monster);
            CustomerPurified?.Invoke();
        }

        private void OnTurned(Monster monster)
        {
            bool seated = monster.GetComponent<Customer>().Seated;
            Vector3 position = monster.transform.position;
            monster.gameObject.SetActive(false);
            RemoveCustomer(monster);
            _zombies.SpawnAt(position, seated);
            CustomerTurned?.Invoke();
        }

        private void ReleaseSlot()
        {
            if (_activeCount >= Limit) _elapsed = 0f;
            _activeCount--;
        }

        private void RemoveCustomer(Monster monster)
        {
            Customer customer = monster.GetComponent<Customer>();
            customer.SeatedChanged -= ReleaseSlot;
            for (int i = 0; i < _customers.Count; i++)
            {
                if (_customers[i].customer != customer) continue;
                _customers.RemoveAt(i);
                break;
            }
            if (!customer.Seated) ReleaseSlot();
            customer.Purified -= OnPurified;
            customer.Turned -= OnTurned;
            Destroy(monster.gameObject);
        }
    }
}
