using System.Collections.Generic;
using MMF.Data;
using UnityEngine;

namespace MMF.Core
{
    /// <summary>World-space outlines and clipped triangles shared by spawning and rendering.</summary>
    public sealed class WorldZones : MonoBehaviour
    {
        [SerializeField] private MapBounds _map = null;
        [SerializeField] private WorldLayout _layout = null;
        private readonly List<RegionShape> _forests = new();
        private readonly List<RegionShape> _grasslands = new();
        private readonly Dictionary<RegionShape, Footprint> _geometry = new();
        private Rect _lastMap;

        public IReadOnlyList<RegionShape> Forests { get { Refresh(); return _forests; } }
        public IReadOnlyList<RegionShape> Grasslands { get { Refresh(); return _grasslands; } }
        internal Rect Map => _map.WorldRect;
        internal Footprint Geometry(RegionShape shape) => _geometry[shape];

        /// <summary>Forest wins wherever the two overlap.</summary>
        public bool IsGrassland(Vector2 point) =>
            Map.Contains(point) && !InForest(point) && Inside(Grasslands, point);

        internal bool InForest(Vector2 point) => Map.Contains(point) && Inside(Forests, point);

        private static bool Inside(IReadOnlyList<RegionShape> shapes, Vector2 point)
        {
            for (int i = 0; i < shapes.Count; i++)
                if (shapes[i].Contains(point)) return true;
            return false;
        }

        /// <summary>Returns -1 when no patch has positive area inside the map.</summary>
        public int PickByArea(IReadOnlyList<RegionShape> patches, float sample)
        {
            Refresh();
            float total = 0f;
            for (int i = 0; i < patches.Count; i++) total += Geometry(patches[i]).Area;
            float remaining = sample * total;
            int last = -1;
            for (int i = 0; i < patches.Count; i++)
            {
                float area = Geometry(patches[i]).Area;
                if (area <= 0f) continue;
                last = i;
                remaining -= area;
                if (remaining < 0f) break;
            }
            return last;
        }

#if UNITY_EDITOR
        /// <summary>Invalidate cached outlines after editing the layout in place.</summary>
        public void ReloadLayout()
        {
            _lastMap = default;
            Refresh();
        }
#endif

        private void Refresh()
        {
            Rect map = Map;
            if (_lastMap == map) return;
            if (_lastMap == default || _lastMap.center != map.center)
            {
                _forests.Clear();
                _grasslands.Clear();
                for (int i = 0; i < _layout.Regions.Count; i++)
                {
                    var region = _layout.Regions[i];
                    var controls = region?.ControlPoints;
                    var points = new Vector2[controls?.Count ?? 0];
                    for (int j = 0; j < points.Length; j++) points[j] = controls[j] + map.center;
                    var shape = new RegionShape(points);
                    if (!shape.IsValid)
                    {
                        Debug.LogWarning($"地图第 {i + 1} 块区域形状无效，已跳过。", _layout);
                        continue;
                    }
                    (region.Type == WorldLayout.Kind.Forest ? _forests : _grasslands).Add(shape);
                }
            }
            _lastMap = map;
            _geometry.Clear();
            foreach (var shape in _forests) _geometry.Add(shape, new Footprint(shape, map));
            foreach (var shape in _grasslands) _geometry.Add(shape, new Footprint(shape, map));
        }

        // Clip triangles separately so disconnected pieces of a concave outline stay separate.
        internal sealed class Footprint
        {
            internal readonly List<Vector3> Vertices = new();
            internal readonly List<int> Indices = new();
            internal readonly float Area;

            internal Footprint(RegionShape shape, Rect map)
            {
                var input = new List<Vector2>(8);
                var output = new List<Vector2>(8);
                var triangles = shape.Triangles;
                for (int i = 0; i < triangles.Count; i += 3)
                {
                    input.Clear();
                    for (int j = 0; j < 3; j++) input.Add(shape.Points[triangles[i + j]]);
                    for (int side = 0; side < 4 && input.Count > 0; side++)
                    {
                        int axis = side / 2;
                        bool lower = side % 2 == 0;
                        float edge = lower ? map.min[axis] : map.max[axis];
                        output.Clear();
                        Vector2 a = input[input.Count - 1];
                        foreach (Vector2 b in input)
                        {
                            bool keepA = lower ? a[axis] >= edge : a[axis] <= edge;
                            bool keepB = lower ? b[axis] >= edge : b[axis] <= edge;
                            if (keepA != keepB)
                            {
                                Vector2 hit = Vector2.Lerp(a, b, (edge - a[axis]) / (b[axis] - a[axis]));
                                hit[axis] = edge;
                                output.Add(hit);
                            }
                            if (keepB) output.Add(b);
                            a = b;
                        }
                        (input, output) = (output, input);
                    }
                    int start = Vertices.Count;
                    foreach (var p in input) Vertices.Add(p);
                    for (int j = 2; j < input.Count; j++)
                    {
                        float cross = Vector3.Cross(input[j - 1] - input[0], input[j] - input[0]).z;
                        if (cross == 0f) continue;
                        Area += Mathf.Abs(cross) * 0.5f;
                        Indices.Add(start);
                        Indices.Add(start + (cross > 0 ? j : j - 1));
                        Indices.Add(start + (cross > 0 ? j - 1 : j));
                    }
                }
            }
        }
    }
}
