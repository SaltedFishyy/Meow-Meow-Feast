using System.Collections.Generic;
using MMF.Core;
using MMF.Data;
using MMF.Truck;
using UnityEngine;

namespace MMF.Cooking
{
    /// <summary>Places mushroom spots after ForestTrees.Start publishes the thickets.</summary>
    [DefaultExecutionOrder(100)]
    public sealed class MushroomPatches : MonoBehaviour
    {
        [SerializeField] private WorldZones _zones = null;
        [SerializeField] private ForestTrees _trees = null;
        [SerializeField] private TruckArea _truck = null;
        [SerializeField] private ForageTuning _tuning = null;
        [SerializeField] private MushroomSpot _template = null;

        private void Start()
        {
            var forests = _zones.Forests;
            var points = new List<Vector2>();
            for (int i = 0; i < forests.Count; i++)
            {
                int count = _tuning.MushroomCount / forests.Count + (i < _tuning.MushroomCount % forests.Count ? 1 : 0);
                points.AddRange(Layout(forests[i], _truck.ExteriorRect, _trees.Thickets,
                    count, _tuning.MushroomSpacing, _tuning.MushroomSeed + i));
            }
            foreach (Vector2 point in points)
            {
                var spot = Instantiate(_template, point, Quaternion.identity, transform);
                spot.gameObject.SetActive(true);
            }
        }

        /// <summary>Samples each quadrant in turn, then tries the whole forest if crowded.</summary>
        public static List<Vector2> Layout(Rect forest, Rect truck, IReadOnlyList<Rect> thickets,
            int count, float spacing, int seed)
        {
            const int attempts = 64;
            var points = new List<Vector2>();
            var random = new System.Random(seed);
            float gap = ForageTuning.MushroomClearance;
            Vector2 size = forest.size * 0.5f - Vector2.one * gap;
            if (size.x <= 0f || size.y <= 0f) return points;

            while (points.Count < count)
            {
                int index = points.Count;
                for (int i = 0; i < attempts * 2; i++)
                {
                    Vector2 offset = new Vector2((float)random.NextDouble(), (float)random.NextDouble());
                    if (i < attempts)
                    {
                        if ((index & 1) == 0) offset.x = -offset.x;
                        if ((index & 2) == 0) offset.y = -offset.y;
                    }
                    else offset = offset * 2f - Vector2.one;
                    Vector2 point = forest.center + Vector2.Scale(offset, size);
                    if (!Fits(point)) continue;
                    points.Add(point);
                    break;
                }
                if (points.Count == index) break;
            }
            return points;

            bool Fits(Vector2 point)
            {
                if (Distance(point, truck) < ForageTuning.MushroomTruckGap) return false;
                for (int i = 0; i < thickets.Count; i++)
                    if (Distance(point, thickets[i]) < gap) return false;
                foreach (Vector2 other in points)
                    if (Vector2.Distance(point, other) < spacing) return false;
                return true;
            }
        }

        private static float Distance(Vector2 point, Rect box) =>
            Vector2.Distance(point, Vector2.Max(box.min, Vector2.Min(point, box.max)));
    }
}
