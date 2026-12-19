using System.Collections.Generic;
using MMF.Core;
using MMF.Data;
using MMF.Player;
using MMF.Truck;
using MMF.UI;
using UnityEngine;

namespace MMF.Cooking
{
    /// <summary>Creates the scene's crop sites and releases harvested items into the ground pickup flow.</summary>
    public sealed class HarvestField : MonoBehaviour
    {
        [SerializeField] private IngredientTuning _tuning;
        [SerializeField] private MapBounds _map;
        [SerializeField] private TruckArea _truck;
        [SerializeField] private Transform[] _spawnPoints;
        [SerializeField] private Sprite _square;
        [SerializeField] private Sprite _circle;
        [SerializeField] private BackpackTuning _ground;
        private List<CropPlant> _plants;

        private void Start()
        {
            Physics2D.SyncTransforms();
            _plants = CropLayout.Create(_tuning, _map.WorldRect, _truck.ExteriorRect,
                IsBlocked, new System.Random(), Time.timeAsDouble);
            foreach (var plant in _plants)
            {
                var root = new GameObject(plant.Item.DisplayName);
                root.transform.SetParent(transform, false);
                root.transform.position = plant.Position;
                root.AddComponent<CropView>().Initialize(plant, _circle);
            }
        }

        private bool IsBlocked(Vector2 point)
        {
            float radius = _tuning.Clearance;
            foreach (var anchor in _spawnPoints)
                if (((Vector2)anchor.position - point).sqrMagnitude < radius * radius) return true;
            foreach (var world in WorldItem.ActiveItems)
                if (((Vector2)world.transform.position - point).sqrMagnitude < radius * radius) return true;
            return Physics2D.OverlapCircle(point, radius) != null;
        }

        internal bool InReach(CropPlant plant, Vector2 player) =>
            isActiveAndEnabled && !_truck.Contains(player) &&
            (player - plant.Position).sqrMagnitude <= _tuning.Reach * _tuning.Reach;

        /// <summary>Finds a plant in reach, preferring a harvestable one when ranges overlap.</summary>
        public CropPlant Nearest(Vector2 player)
        {
            if (_plants == null || !isActiveAndEnabled || _truck.Contains(player)) return null;
            CropPlant closest = null;
            float best = float.PositiveInfinity;
            bool ripe = false;
            foreach (var plant in _plants)
            {
                float distance = (player - plant.Position).sqrMagnitude;
                if (distance > _tuning.Reach * _tuning.Reach) continue;
                bool ready = plant.YieldAt(Time.timeAsDouble) > 0;
                if (ready == ripe ? distance >= best : !ready) continue;
                closest = plant;
                best = distance;
                ripe = ready;
            }
            return closest;
        }

        /// <summary>Creates one standard WorldItem per awarded unit, including when pickup is full.</summary>
        public void Collect(CropPlant plant, double startedAt, Vector2 player)
        {
            int count = plant.Harvest(startedAt, Time.timeAsDouble, player);
            for (int i = 0; i < count; i++)
            {
                var item = plant.Item;
                var drop = new GameObject(item.name);
                drop.transform.position = plant.Position;
                drop.AddComponent<WorldItem>().Initialize(item, _square, _circle, 0f, _ground.WorldLifetime, .4f);
            }
        }
    }
}
