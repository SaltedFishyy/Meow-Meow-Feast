using System;
using System.Collections.Generic;
using MMF.Data;
using UnityEngine;
using Random = System.Random;

namespace MMF.Cooking
{
    /// <summary>Samples accessible sites in each normalized region, placing all primary crops first.</summary>
    public static class CropLayout
    {
        /// <summary>Builds a new layout without modifying Unity's random stream.</summary>
        public static List<CropPlant> Create(IngredientTuning tuning, Rect map, Rect truck,
            Predicate<Vector2> blocked, Random random, double now)
        {
            var placed = new List<CropPlant>();
            var crops = tuning.Vegetables;
            var sites = new List<Vector2>[crops.Length];
            for (int i = 0; i < crops.Length; i++)
            {
                var crop = crops[i];
                if (crop.Item == null) continue;
                sites[i] = Candidates(crop.Region, map, truck, tuning, blocked);
                for (int n = 0; n < crop.Count; n++)
                {
                    if (TryPlace(crop, sites[i])) continue;
                    Debug.LogWarning($"采集区空间不足，{crop.Item.DisplayName} 只放置了 {n} 株。");
                    break;
                }
            }

            for (int i = 0; i < crops.Length; i++)
            {
                var pool = crops[i].Neighbors;
                if (sites[i] == null || pool == null || pool.Length == 0) continue;
                for (int n = 0; n < tuning.SecondaryCount; n++)
                {
                    var item = pool[random.Next(pool.Length)];
                    var other = Array.Find(crops, entry => entry.Item == item);
                    if (other != null && item != null && !TryPlace(other, sites[i])) break;
                }
            }
            return placed;

            bool TryPlace(IngredientTuning.Vegetable crop, List<Vector2> points)
            {
                while (points.Count > 0)
                {
                    int index = random.Next(points.Count);
                    Vector2 point = points[index];
                    points[index] = points[points.Count - 1];
                    points.RemoveAt(points.Count - 1);
                    if (placed.Exists(p => (p.Position - point).sqrMagnitude < tuning.Spacing * tuning.Spacing))
                        continue;
                    placed.Add(new CropPlant(tuning, crop, point, now));
                    return true;
                }
                return false;
            }
        }

        private static List<Vector2> Candidates(Rect region, Rect map, Rect truck, IngredientTuning tuning,
            Predicate<Vector2> blocked)
        {
            var points = new List<Vector2>();
            Vector2 margin = Vector2.one * tuning.Clearance;
            Vector2 min = Vector2.Max(map.min + margin, Rect.NormalizedToPoint(map, region.min));
            Vector2 max = Vector2.Min(map.max - margin, Rect.NormalizedToPoint(map, region.max));
            var excluded = new Rect(truck.min - margin, truck.size + margin * 2f);
            float step = tuning.Spacing;
            for (float y = min.y; y <= max.y; y += step)
            for (float x = min.x; x <= max.x; x += step)
            {
                var point = new Vector2(x, y);
                if (!excluded.Contains(point) && !blocked(point)) points.Add(point);
            }
            return points;
        }
    }
}
