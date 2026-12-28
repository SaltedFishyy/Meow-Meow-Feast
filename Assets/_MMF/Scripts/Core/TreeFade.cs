using System.Collections.Generic;
using MMF.Data;
using MMF.Player;
using MMF.Truck;
using UnityEngine;

namespace MMF.Core
{
    /// <summary>Checks nearby trees after UprightVisual has applied the camera pitch.</summary>
    [DefaultExecutionOrder(200)]
    public sealed class TreeFade : MonoBehaviour
    {
        private const float FadeSeconds = 0.15f;
        [SerializeField] private ForestTrees _trees = null;
        [SerializeField] private ForestTuning _tuning = null;
        [SerializeField] private UprightVisual _player = null;
        [SerializeField] private TruckArea _truck = null;
        [SerializeField] private Vector2[] _rows = null;

        private sealed class Tree
        {
            public SpriteRenderer Body;
            public Vector2 Feet;
            public Vector2 Size;
            public bool Covered;
            public float Fade;
        }

        private readonly Dictionary<Vector2Int, List<Tree>> _cells = new Dictionary<Vector2Int, List<Tree>>();
        private readonly List<Tree> _active = new List<Tree>();
        private PlayerDriving _driver;
        private Transform _feet;
        private SpriteRenderer _body;
        private float _cellSize;

        private void Awake()
        {
            _feet = _player.transform;
            _driver = _player.GetComponentInParent<PlayerDriving>();
            _body = _player.Body;
        }

        private void Start()
        {
            var bodies = _trees.Bodies;
            _active.Capacity = bodies.Count;
            for (int i = 0; i < bodies.Count; i++)
            {
                Vector2 size = Size(bodies[i]);
                _cellSize = Mathf.Max(_cellSize, Mathf.Max(size.x, size.y));
            }
            for (int i = 0; i < bodies.Count; i++)
            {
                var body = bodies[i];
                Vector2 feet = body.transform.parent.parent.position;
                var key = Cell(feet);
                if (!_cells.TryGetValue(key, out var cell))
                    _cells.Add(key, cell = new List<Tree>());
                cell.Add(new Tree { Body = body, Feet = feet, Size = Size(body) });
            }
        }

        private static Vector2 Size(SpriteRenderer body) =>
            Vector3.Scale(body.sprite.bounds.size, body.transform.lossyScale);

        private Vector2Int Cell(Vector2 point) => Vector2Int.FloorToInt(point / _cellSize);

        private void LateUpdate()
        {
            Vector2 feet = _feet.position;
            if (_cells.Count != 0 && !_driver.Driving && !_truck.Contains(feet))
                MarkCovered(feet, Size(_body), _feet.up.y);

            for (int i = _active.Count - 1; i >= 0; i--)
            {
                Tree tree = _active[i];
                tree.Fade = Mathf.MoveTowards(tree.Fade, tree.Covered ? 1f : 0f, Time.unscaledDeltaTime / FadeSeconds);
                tree.Covered = false;
                Color color = tree.Body.color;
                color.a = Mathf.Lerp(1f, _tuning.FadeAlpha, tree.Fade);
                tree.Body.color = color;
                if (tree.Fade == 0f) _active.RemoveAt(i);
            }
        }

        private void MarkCovered(Vector2 feet, Vector2 size, float pitchSin)
        {
            // The orthographic camera only tilts around X. Ground Y is foreshortened,
            // while both upright sprites retain their full height in camera space.
            float reach = (size.x + _cellSize) * 0.5f;
            var min = Cell(feet - new Vector2(reach, _cellSize / pitchSin));
            var max = Cell(feet + Vector2.right * reach);
            for (int x = min.x; x <= max.x; x++)
                for (int y = min.y; y <= max.y; y++)
                {
                    if (!_cells.TryGetValue(new Vector2Int(x, y), out var cell)) continue;
                    foreach (Tree tree in cell)
                    {
                        Vector2 offset = feet - tree.Feet;
                        offset.y *= pitchSin;
                        if (!Covers(offset, size, tree.Size, _rows)) continue;
                        tree.Covered = true;
                        if (tree.Fade == 0f) _active.Add(tree);
                    }
                }
        }

        /// <summary>Tests a rectangular player against the tree's opaque rows, relative to its feet.</summary>
        public static bool Covers(Vector2 playerOffset, Vector2 playerSize, Vector2 treeSize, Vector2[] rows)
        {
            // Renderer2D sorts the two foot groups along positive world Y.
            if (playerOffset.y <= 0f || playerOffset.y >= treeSize.y ||
                Mathf.Abs(playerOffset.x) >= (treeSize.x + playerSize.x) * 0.5f) return false;

            float left = 0.5f + (playerOffset.x - playerSize.x * 0.5f) / treeSize.x;
            float right = 0.5f + (playerOffset.x + playerSize.x * 0.5f) / treeSize.x;
            float scale = rows.Length / treeSize.y;
            int first = Mathf.FloorToInt(playerOffset.y * scale);
            int end = Mathf.Min(rows.Length, Mathf.CeilToInt((playerOffset.y + playerSize.y) * scale));
            for (int i = first; i < end; i++)
                if (rows[i].x < right && rows[i].y > left && rows[i].x < rows[i].y) return true;
            return false;
        }
    }
}
