using System.Collections.Generic;
using MMF.Data;
using MMF.Truck;
using UnityEngine;

namespace MMF.Core
{
    /// <summary>Creates static forest obstacles once the truck has sized itself.</summary>
    public sealed class ForestTrees : MonoBehaviour
    {
        public const int ObstacleLayer = 8;
        [SerializeField] private WorldZones _zones = null;
        [SerializeField] private TruckArea _truck = null;
        [SerializeField] private ForestTuning _tuning = null;
        [SerializeField] private Sprite _tree = null;
        [SerializeField] private Sprite _circle = null;

        /// <summary>World-space trunk boxes published after placement.</summary>
        public IReadOnlyList<Rect> Trunks { get; private set; } = System.Array.Empty<Rect>();

        private void Start()
        {
            var forests = _zones.Forests;
            var groups = new List<Vector2[]>();
            for (int i = 0; i < forests.Count; i++)
            {
                int count = _tuning.Count / forests.Count + (i < _tuning.Count % forests.Count ? 1 : 0);
                groups.AddRange(Layout(forests[i], _truck.ExteriorRect, count,
                    _tuning.MaxGroup, _tuning.TrunkSize, _tuning.Seed + i));
            }
            var trunks = new List<Rect>();
            Vector2 size = Vector2.one * _tuning.TrunkSize;
            foreach (var group in groups)
                foreach (var position in group)
                {
                    CreateTree(position);
                    trunks.Add(new Rect(position - size * 0.5f, size));
                }

            Trunks = trunks.AsReadOnly();
        }

        private void CreateTree(Vector2 position)
        {
            var tree = new GameObject("Tree") { layer = ObstacleLayer };
            tree.transform.SetParent(transform, false);
            tree.transform.position = position;
            tree.AddComponent<BoxCollider2D>().size = Vector2.one * _tuning.TrunkSize;
            var body = UprightVisual.Create(tree.transform, "Tree Body", _tree, Color.white, _circle);
            body.transform.localScale = Vector3.one * (_tuning.Height / _tree.bounds.size.y);
        }

        /// <summary>Returns groups of trunk centers with full driving lanes between cells.</summary>
        public static List<Vector2[]> Layout(Rect forest, Rect truck, int count, int maxGroup, float trunk, int seed)
        {
            var groups = new List<Vector2[]>();
            var random = new System.Random(seed);
            const float tolerance = 0.001f;
            float pitch = trunk + ForestTuning.WalkingGap + tolerance;
            Vector2 lane = truck.size + Vector2.one * (ForestTuning.DrivingMargin + tolerance);
            Vector2 start = truck.size + Vector2.one * ForestTuning.StartMargin;
            float width = trunk + (maxGroup - 1) * pitch;
            // Only the west, north and south need edge lanes.
            int columns = Mathf.FloorToInt(forest.width / (width + lane.x));
            int rows = Mathf.FloorToInt((forest.height - lane.y) / (trunk + lane.y));
            if (columns < 1 || rows < 1 || count < 2) return groups;

            Vector2 step = new Vector2(forest.width / columns, (forest.height - lane.y) / rows);
            var cells = new List<Rect>();
            for (int x = 0; x < columns; x++)
                for (int y = 0; y < rows; y++)
                {
                    Vector2 corner = forest.min + lane + new Vector2(x * step.x, y * step.y);
                    Rect cell = new Rect(corner, step - lane);
                    // Keep the usable western part of a cell beside the starting truck.
                    if (cell.yMax > truck.yMin - start.y && cell.yMin < truck.yMax + start.y &&
                        cell.xMin < truck.xMax + start.x)
                        cell.xMax = Mathf.Min(cell.xMax, truck.xMin - start.x - tolerance);
                    if (cell.width >= width)
                        cells.Add(cell);
                }

            while (cells.Count > 0 && count >= 2)
            {
                int pick = random.Next(cells.Count);
                Rect cell = cells[pick];
                Vector2 origin = cell.min + Vector2.one * (trunk * 0.5f);
                Vector2 space = cell.size - Vector2.one * trunk;
                cells[pick] = cells[cells.Count - 1];
                cells.RemoveAt(cells.Count - 1);

                // Reserve enough triples to finish, without leaving a single tree.
                int size = 2;
                if (maxGroup == 3 && count >= 3 && (count != 4 || cells.Count == 0) &&
                    (count == 3 || count > cells.Count * maxGroup + 2 || random.Next(2) == 1))
                    size = 3;
                var group = new Vector2[size];
                float offset = (float)random.NextDouble() * (space.x - (size - 1) * pitch);
                for (int i = 0; i < size; i++)
                    group[i] = origin + new Vector2(offset + i * pitch, (float)random.NextDouble() * space.y);
                groups.Add(group);
                count -= size;
            }
            return groups;
        }
    }
}
