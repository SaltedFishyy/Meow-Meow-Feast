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
        private CustomerWander _wander;
        private int _activeCount;
        private float _elapsed;

        /// <summary>Raised only when a customer's purification finishes.</summary>
        public event System.Action CustomerPurified;

        /// <summary>Raised after a customer has been replaced by a zombie.</summary>
        public event System.Action CustomerTurned;

        private void Awake()
        {
            _wander = _template.GetComponent<CustomerWander>();
        }

        private void Start()
        {
            int count = Mathf.Min(_tuning.InitialCount, _tuning.MaxCount);
            for (int i = 0; i < count; i++) SpawnCustomer();
        }

        private void Update()
        {
            if (_activeCount >= _tuning.MaxCount)
            {
                _elapsed = 0f;
                return;
            }

            float deltaTime = Time.deltaTime;
            if (deltaTime <= 0f) return;
            _elapsed += deltaTime;
            if (_elapsed < _tuning.Interval) return;

            _elapsed = 0f;
            SpawnCustomer();
        }

        private void SpawnCustomer()
        {
            if (!_wander.TryPickPoint(out Vector2 position)) return;
            Customer customer = Instantiate(_template, position,
                _template.transform.rotation, transform);
            customer.name = "Customer";
            customer.Purified += OnPurified;
            customer.Turned += OnTurned;
            customer.SeatedChanged += ReleaseSlot;
            _activeCount++;
            customer.gameObject.SetActive(true);
            if (_species == null || _species.Length == 0) return;
            SpeciesDefinition species = SpeciesDefinition.Pick(_species, Random.value);
            if (species != null) customer.SetSpecies(species);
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
            if (_activeCount >= _tuning.MaxCount) _elapsed = 0f;
            _activeCount--;
        }

        private void RemoveCustomer(Monster monster)
        {
            Customer customer = monster.GetComponent<Customer>();
            customer.SeatedChanged -= ReleaseSlot;
            if (!customer.Seated) ReleaseSlot();
            customer.Purified -= OnPurified;
            customer.Turned -= OnTurned;
            Destroy(monster.gameObject);
        }
    }
}
