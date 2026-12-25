using MMF.Data;
using UnityEngine;

namespace MMF.Combat
{
    /// <summary>Reuses one inactive monster per slot with independent death times.</summary>
    public sealed class AnimalSpawner : MonoBehaviour
    {
        [SerializeField] private ForageTuning _tuning = null;
        [SerializeField] private Monster _template = null;
        [SerializeField] private Transform _player = null;
        [SerializeField] private MonsterDefinition _definition = null;
        private CustomerWander _wander;
        private Monster[] _animals;
        private float[] _deaths;

        private void Awake() => _wander = _template.GetComponent<CustomerWander>();

        private void Start()
        {
            _animals = new Monster[_tuning.AnimalCount];
            _deaths = new float[_animals.Length];
            for (int i = 0; i < _animals.Length; i++)
            {
                Monster animal = Instantiate(_template, transform);
                animal.name = "Animal " + i;
                _animals[i] = animal;
                _deaths[i] = float.NegativeInfinity;
                animal.Died += OnDeath;
                TrySpawn(animal);
            }
        }

        private void OnDeath(Monster animal)
        {
            _deaths[System.Array.IndexOf(_animals, animal)] = Time.time;
        }

        private void Update()
        {
            for (int i = 0; i < _animals.Length; i++)
                if (!_animals[i].gameObject.activeSelf && Time.time - _deaths[i] >= _tuning.AnimalRespawn)
                    TrySpawn(_animals[i]);
        }

        private void TrySpawn(Monster animal)
        {
            for (int i = 0; i < 32; i++)
            {
                if (!_wander.TryPickPoint(out Vector2 point)) return;
                if (Vector2.Distance(point, _player.position) < _tuning.AnimalDistance) continue;
                if (Physics2D.OverlapBox(point, Vector2.one * _definition.Size, 0f) != null) continue;
                animal.transform.position = point;
                animal.gameObject.SetActive(true);
                return;
            }
        }
    }
}
