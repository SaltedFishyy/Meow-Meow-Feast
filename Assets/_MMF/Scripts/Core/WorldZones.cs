using System.Collections.Generic;
using UnityEngine;

namespace MMF.Core
{
    /// <summary>Maps the generated ground sprites from design space to the live map.</summary>
    public sealed class WorldZones : MonoBehaviour
    {
        [SerializeField] private MapBounds _map = null;
        [SerializeField] private Transform[] _forests = null;
        [SerializeField] private Transform[] _grasslands = null;
        [SerializeField] private Transform[] _roads = null;

        private Rect _lastMap;
        private Rect[] _forestRects;
        private Rect[] _grassRects;
        private Rect[] _roadRects;

        /// <summary>Forest patches in world coordinates.</summary>
        public IReadOnlyList<Rect> Forests { get { RefreshLayout(); return _forestRects; } }
        /// <summary>Grassland patches in world coordinates.</summary>
        public IReadOnlyList<Rect> Grasslands { get { RefreshLayout(); return _grassRects; } }
        /// <summary>Road strips in world coordinates.</summary>
        public IReadOnlyList<Rect> Roads { get { RefreshLayout(); return _roadRects; } }

        /// <summary>Uses Rect.Contains, including the minimum edges and excluding the maximum edges.</summary>
        public bool IsOnRoad(Vector2 point)
        {
            var roads = Roads;
            for (int i = 0; i < roads.Count; i++)
                if (roads[i].Contains(point)) return true;
            return false;
        }

        /// <summary>Maps a uniform sample in [0, 1] to a patch index by area.</summary>
        public static int PickByArea(IReadOnlyList<Rect> patches, float sample)
        {
            float total = 0f;
            for (int i = 0; i < patches.Count; i++)
                total += patches[i].width * patches[i].height;
            float remaining = sample * total;
            for (int i = 0; i < patches.Count - 1; i++)
            {
                remaining -= patches[i].width * patches[i].height;
                if (remaining < 0f) return i;
            }
            return patches.Count - 1;
        }

        private void LateUpdate() => RefreshLayout();

        /// <summary>Scales the whole layout together and updates existing lists in place.</summary>
        public void RefreshLayout()
        {
            Rect map = _map.WorldRect;
            if (_forestRects != null && map == _lastMap) return;
            _lastMap = map;
            transform.position = map.center;
            transform.localScale = new Vector3(map.width / 120f, map.height / 50f, 1f);
            Fit(_forests, ref _forestRects);
            Fit(_grasslands, ref _grassRects);
            Fit(_roads, ref _roadRects);
        }

        private void Fit(Transform[] surfaces, ref Rect[] rects)
        {
            rects ??= new Rect[surfaces.Length];
            for (int i = 0; i < surfaces.Length; i++)
            {
                Vector2 size = Vector3.Scale(surfaces[i].localScale, transform.localScale);
                rects[i] = new Rect((Vector2)surfaces[i].position - size * 0.5f, size);
            }
        }
    }
}
