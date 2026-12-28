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
            var boxes = ForestLayout.Build(_zones.Forests, _zones.Map, _tuning, _tuning.Seed);
            var random = new System.Random(_tuning.Seed);
            foreach (Rect box in boxes)
            {
                var root = new GameObject("Thicket") { layer = ObstacleLayer };
                root.transform.SetParent(transform, false);
                root.transform.position = box.center;
                root.AddComponent<BoxCollider2D>().size = box.size;
                foreach (var (position, scale, sprite) in Fill(box, random))
                {
                    var tree = new GameObject("Tree").transform;
                    tree.SetParent(root.transform, false);
                    tree.position = position;
                    var body = UprightVisual.Create(tree, "Tree Body", sprite, Color.white, _circle);
                    _bodies.Add(body);
                    body.transform.localScale = Vector3.one * scale;
                }
            }
            Thickets = boxes.AsReadOnly();
        }

        /// <summary>Enumerate in box order with one seeded random stream for the whole forest.</summary>
        public IEnumerable<(Vector2 position, float scale, Sprite sprite)> Fill(Rect box, System.Random random)
        {
            bool single = box.size == _tuning.SingleSize;
            int columns = single ? 1 : Mathf.Max(1, Mathf.RoundToInt(box.width / _tuning.Spacing));
            int rows = single ? 1 : Mathf.Max(1, Mathf.RoundToInt(box.height / _tuning.Spacing));
            Vector2 cell = new Vector2(box.width / columns, box.height / rows);
            for (int x = 0; x < columns; x++)
                for (int y = 0; y < rows; y++)
                {
                    Vector2 offset = single ? Vector2.one * 0.5f : new Vector2(x + Jitter(random), y + Jitter(random));
                    float height = _tuning.Height * Mathf.Lerp(0.9f, 1.1f, (float)random.NextDouble());
                    yield return (box.min + Vector2.Scale(cell, offset), height / _tree.bounds.size.y, _tree);
                }
        }

        private static float Jitter(System.Random random) => Mathf.Lerp(0.25f, 0.75f, (float)random.NextDouble());
    }
}
