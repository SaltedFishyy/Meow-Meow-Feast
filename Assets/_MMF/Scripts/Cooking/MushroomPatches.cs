using System.Collections.Generic;
using MMF.Core;
using MMF.Data;
using UnityEngine;

namespace MMF.Cooking
{
    /// <summary>Places mushroom spots after ForestTrees.Start publishes the thickets.</summary>
    [DefaultExecutionOrder(100)]
    public sealed class MushroomPatches : MonoBehaviour
    {
        [SerializeField] private WorldZones _zones = null;
        [SerializeField] private ForestTrees _trees = null;
        [SerializeField] private ForageTuning _tuning = null;
        [SerializeField] private MushroomSpot _template = null;

        private readonly List<MushroomSpot> _spots = new();
        private Population _population;

        private void Start()
        {
            var forests = new Rect[_zones.Forests.Count];
            for (int i = 0; i < forests.Length; i++) forests[i] = _zones.Forests[i].Bounds;
            var layout = Layout(forests, _trees.Thickets, _tuning, _tuning.MushroomSeed);
            var counts = new int[layout.Length];
            for (int i = 0; i < layout.Length; i++)
            {
                counts[i] = layout[i].Count;
                foreach (Vector2 point in layout[i])
                {
                    var spot = Instantiate(_template, point, Quaternion.identity, transform);
                    spot.gameObject.SetActive(true);
                    _spots.Add(spot);
                }
            }
            if (_spots.Count < _tuning.MushroomSpotCount)
                Debug.LogWarning($"蘑菇点只能放下 {_spots.Count}/{_tuning.MushroomSpotCount} 个。", this);

            _population = new Population(counts, _tuning.MushroomCount, new System.Random());
            for (int i = 0; i < _spots.Count; i++)
                if (_population.Occupied(i)) _spots[i].Grow();
        }

        private void LateUpdate()
        {
            float now = Time.time;
            for (int i = 0; i < _spots.Count; i++)
                if (_population.Occupied(i) && _spots[i].WasPicked()) _population.Pick(i, now);

            int next;
            while ((next = _population.Regrow(now, _tuning.MushroomRegrow)) >= 0)
                _spots[next].Grow();
        }

        /// <summary>Flat spot indices are grouped by forest. Each pickup owns its own deadline.</summary>
        public sealed class Population
        {
            private readonly System.Random _random;
            private readonly int[] _starts;
            private readonly bool[] _occupied;
            private readonly Queue<(int source, float time)> _pending = new();

            public Population(int[] counts, int count, System.Random random)
            {
                _random = random;
                _starts = new int[counts.Length + 1];
                for (int i = 0; i < counts.Length; i++)
                    _starts[i + 1] = _starts[i] + counts[i];
                _occupied = new bool[_starts[counts.Length]];
                for (int i = 0; i < counts.Length && count > 0; i++)
                {
                    if (counts[i] == 0) continue;
                    _occupied[_starts[i] + random.Next(counts[i])] = true;
                    count--;
                }
                while (count-- > 0)
                {
                    int spot = Choose(0, _occupied.Length, -1);
                    if (spot < 0) break;
                    _occupied[spot] = true;
                }
            }

            /// <summary>Whether a rooted mushroom is growing here.</summary>
            public bool Occupied(int index) => _occupied[index];

            /// <summary>Moves a rooted mushroom into the regrowth queue.</summary>
            public void Pick(int index, float now)
            {
                if (!_occupied[index]) return;
                _occupied[index] = false;
                _pending.Enqueue((index, now));
            }

            /// <summary>Returns the newly occupied index or -1 if no pickup can grow yet.</summary>
            public int Regrow(float now, float delay)
            {
                if (_pending.Count == 0) return -1;
                var (source, time) = _pending.Peek();
                if (now - time < delay) return -1;

                int forest = -1;
                int eligible = 0;
                for (int i = 0; i < _starts.Length - 1; i++)
                {
                    for (int j = _starts[i]; j < _starts[i + 1]; j++)
                    {
                        if (j == source || _occupied[j]) continue;
                        if (_random.Next(++eligible) == 0) forest = i;
                        break;
                    }
                }
                if (forest < 0) return -1;
                int chosen = Choose(_starts[forest], _starts[forest + 1], source);
                _pending.Dequeue();
                _occupied[chosen] = true;
                return chosen;
            }

            private int Choose(int start, int end, int excluded)
            {
                int choice = -1;
                int available = 0;
                for (int i = start; i < end; i++)
                    if (i != excluded && !_occupied[i] && _random.Next(++available) == 0) choice = i;
                return choice;
            }
        }

        /// <summary>Apportions spots by area, satisfying the minimum first.</summary>
        public static List<Vector2>[] Layout(IReadOnlyList<Rect> forests, IReadOnlyList<Rect> thickets,
            ForageTuning tuning, int seed)
        {
            var result = new List<Vector2>[forests.Count];
            if (forests.Count == 0) return result;
            float area = 0f;
            foreach (Rect forest in forests) area += forest.width * forest.height;
            var quotas = new int[forests.Count];
            for (int n = 0; n < tuning.MushroomSpotCount; n++)
            {
                int best = 0;
                float largest = float.NegativeInfinity;
                for (int i = 0; i < forests.Count; i++)
                {
                    float deficit = forests[i].width * forests[i].height * tuning.MushroomSpotCount - quotas[i] * area;
                    if (quotas[i] < tuning.MinimumSpotsPerForest) deficit += area * tuning.MushroomSpotCount;
                    if (deficit <= largest) continue;
                    largest = deficit;
                    best = i;
                }
                quotas[best]++;
            }
            var random = new System.Random(seed);
            for (int i = 0; i < forests.Count; i++)
                result[i] = Place(forests[i], thickets, quotas[i], tuning, random);
            return result;
        }

        private static List<Vector2> Place(Rect forest, IReadOnlyList<Rect> thickets, int count,
            ForageTuning tuning, System.Random random)
        {
            const float gap = ForageTuning.MushroomClearance;
            const float tolerance = 0.00001f;
            var xs = Axis(forest.xMin, forest.xMax);
            var ys = Axis(forest.yMin, forest.yMax);
            // A two-unit path leaves exactly its centre line after clearance.
            foreach (Rect box in thickets)
            {
                if (!forest.Overlaps(box)) continue;
                xs.Add(box.xMax + gap);
                ys.Add(box.yMax + gap);
            }

            var candidates = new List<(Vector2 point, double priority)>();
            foreach (float x in xs)
                foreach (float y in ys)
                {
                    float depth = Mathf.Min(Mathf.Min(x - forest.xMin, forest.xMax - x),
                        Mathf.Min(y - forest.yMin, forest.yMax - y));
                    var point = new Vector2(x, y);
                    if (depth < gap || !Clear(point)) continue;
                    // Exponential race gives weighted sampling without replacement.
                    double priority = -System.Math.Log(1 - random.NextDouble()) / System.Math.Pow(depth, tuning.MushroomDepth);
                    candidates.Add((point, priority));
                }
            candidates.Sort((a, b) => a.priority.CompareTo(b.priority));
            var points = new List<Vector2>();
            foreach (var candidate in candidates)
            {
                if (points.Count == count) break;
                if (points.TrueForAll(p => Vector2.Distance(p, candidate.point) >= tuning.MushroomSpacing))
                    points.Add(candidate.point);
            }
            return points;

            bool Clear(Vector2 point)
            {
                for (int i = 0; i < thickets.Count; i++)
                {
                    Rect box = thickets[i];
                    if (Vector2.Distance(point, Vector2.Max(box.min, Vector2.Min(point, box.max))) < gap - tolerance)
                        return false;
                }
                return true;
            }

            static SortedSet<float> Axis(float min, float max)
            {
                const float step = 0.25f;
                var values = new SortedSet<float>();
                for (float v = min + gap; v <= max - gap; v += step) values.Add(v);
                return values;
            }
        }
    }
}
