using MMF.Core;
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
        [SerializeField] private WorldZones _zones = null;
        private CustomerWander[] _wander;
        private Monster[] _animals;
        private float[] _deaths;

        private void Start()
        {
            _animals = new Monster[_tuning.AnimalCount];
            _wander = new CustomerWander[_animals.Length];
            _deaths = new float[_animals.Length];
            for (int i = 0; i < _animals.Length; i++)
            {
                Monster animal = Instantiate(_template, transform);
                animal.name = "Animal " + i;
                _animals[i] = animal;
                _wander[i] = animal.GetComponent<CustomerWander>();
                _deaths[i] = float.NegativeInfinity;
                animal.Died += OnDeath;
                TrySpawn(animal, _wander[i]);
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
                    TrySpawn(_animals[i], _wander[i]);
        }

        private void TrySpawn(Monster animal, CustomerWander wander)
        {
            int patch = _zones.PickByArea(_zones.Grasslands, Random.value);
            if (patch < 0) return;
            wander.SetRange(_zones, CustomerWander.Area.Grass, patch);
            for (int i = 0; i < 32; i++)
            {
                if (!wander.TryPickPoint(out Vector2 point)) return;
                if (Vector2.Distance(point, _player.position) < _tuning.AnimalDistance) continue;
                if (Physics2D.OverlapBox(point, Vector2.one * _definition.Size, 0f) != null) continue;
                animal.transform.position = point;
                animal.gameObject.SetActive(true);
                return;
            }
        }
    }
}
