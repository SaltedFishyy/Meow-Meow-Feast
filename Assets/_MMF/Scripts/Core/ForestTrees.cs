using System.Collections.Generic;
using MMF.Data;
using UnityEngine;

namespace MMF.Core
{
    /// <summary>Creates static forest obstacles at the start of Play.</summary>
    public sealed class ForestTrees : MonoBehaviour
    {
        public const int ObstacleLayer = 8;
        [SerializeField] private WorldZones _zones = null;
        [SerializeField] private ForestTuning _tuning = null;
        [SerializeField] private Sprite _tree = null;
        [SerializeField] private Sprite _circle = null;
        private readonly List<SpriteRenderer> _bodies = new List<SpriteRenderer>();

        /// <summary>Static tree sprites without ground shadows, available after Start.</summary>
        public IReadOnlyList<SpriteRenderer> Bodies => _bodies;

        /// <summary>World-space collision boxes shared by routing and placement.</summary>
        public IReadOnlyList<Rect> Thickets { get; private set; } = System.Array.Empty<Rect>();

        private void Start()
        {
            var forests = new Rect[_zones.Forests.Count];
            for (int i = 0; i < forests.Length; i++) forests[i] = _zones.Forests[i].Bounds;
            var boxes = BuildThickets(forests, _tuning.PathWidth, _tuning.ThicketSize, _tuning.Seed);
            var random = new System.Random(_tuning.Seed);
            foreach (Rect box in boxes)
            {
                var root = new GameObject("Thicket") { layer = ObstacleLayer };
                root.transform.SetParent(transform, false);
                root.transform.position = box.center;
                root.AddComponent<BoxCollider2D>().size = box.size;
                Fill(root.transform, box, random);
            }
            Thickets = boxes.AsReadOnly();
        }

        private void Fill(Transform root, Rect box, System.Random random)
        {
            int columns = Mathf.Max(1, Mathf.RoundToInt(box.width / _tuning.Spacing));
            int rows = Mathf.Max(1, Mathf.RoundToInt(box.height / _tuning.Spacing));
            Vector2 cell = new Vector2(box.width / columns, box.height / rows);
            for (int x = 0; x < columns; x++)
                for (int y = 0; y < rows; y++)
                {
                    Vector2 offset = new Vector2(x + Jitter(random), y + Jitter(random));
                    var tree = new GameObject("Tree").transform;
                    tree.SetParent(root, false);
                    tree.position = box.min + Vector2.Scale(cell, offset);
                    var body = UprightVisual.Create(tree, "Tree Body", _tree, Color.white, _circle);
                    _bodies.Add(body);
                    float height = _tuning.Height * Mathf.Lerp(0.9f, 1.1f, (float)random.NextDouble());
                    body.transform.localScale = Vector3.one * (height / _tree.bounds.size.y);
                }
        }

        private static float Jitter(System.Random random) => Mathf.Lerp(0.25f, 0.75f, (float)random.NextDouble());

        /// <summary>Cut through lanes first, then stagger cross paths independently in each strip.</summary>
        public static List<Rect> BuildThickets(IReadOnlyList<Rect> forests, float path, float size, int seed)
        {
            const int limit = 40;
            const int strips = 4; // Three entrances on each edge.
            var boxes = new List<Rect>(limit);
            var random = new System.Random(seed);
            for (int i = 0; i < forests.Count; i++)
            {
                Rect forest = forests[i];
                if (Mathf.Min(forest.width, forest.height) <= (strips - 1) * path) continue;
                int budget = (limit - boxes.Count) / (forests.Count - i);
                int rows = Mathf.Max(1, Mathf.RoundToInt((forest.height + path) / (size + path)));
                int inner = Mathf.Min(2 * rows, budget - 2 * strips);
                if (inner < 2) continue;
                int left = inner / 2 + (inner % 2) * random.Next(2);
                float xMin = forest.xMin;
                for (int x = 0; x < strips; x++)
                {
                    float xMax = Cut(forest.xMin, forest.width, strips, x, path, random);
                    int count = x == 1 ? left : x == 2 ? inner - left : strips;
                    float yMin = forest.yMin;
                    for (int y = 0; y < count; y++)
                    {
                        float yMax = Cut(forest.yMin, forest.height, count, y, path, random);
                        boxes.Add(Rect.MinMaxRect(xMin, yMin, xMax, yMax));
                        yMin = yMax + path;
                    }
                    xMin = xMax + path;
                }
            }
            return boxes;
        }

        private static float Cut(float origin, float length, int count, int index, float path, System.Random random)
        {
            if (index == count - 1) return origin + length;
            float span = (length - path * (count - 1)) / count;
            return origin + index * (span + path) + span * (0.5f + Jitter(random));
        }
    }
}
