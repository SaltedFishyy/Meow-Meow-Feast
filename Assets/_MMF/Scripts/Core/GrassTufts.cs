using System.Collections.Generic;
using MMF.Data;
using UnityEngine;

namespace MMF.Core
{
    /// <summary>One transient mesh of decorative grass along the sampled outlines.</summary>
    [ExecuteAlways, RequireComponent(typeof(WorldZones))]
    public sealed class GrassTufts : MonoBehaviour
    {
        [SerializeField] private ForestTuning _tuning = null;
        [SerializeField] private Texture2D _texture = null;
        private WorldZones _zones;
        private Rect _map;
        private float _spacing;
        private GameObject _surface;
        private Mesh _mesh;
        private Material _material;

        private void OnEnable()
        {
            _zones = GetComponent<WorldZones>();
            Update();
        }

#if UNITY_EDITOR
        /// <summary>Refresh after the ground has reloaded its outlines.</summary>
        public void ReloadLayout()
        {
            _map = default;
            if (isActiveAndEnabled) Update();
        }
#endif

        private void Update()
        {
            if (!_tuning || !_texture) return;
            if (_map == _zones.Map && _spacing == _tuning.TuftSpacing) return;
            Clear();
            _map = _zones.Map;
            _spacing = _tuning.TuftSpacing;
            if (_spacing <= 0f || _zones.Grasslands.Count == 0) return;
            BuildMesh();
        }

        private void BuildMesh()
        {
            var vertices = new List<Vector3>();
            var uv = new List<Vector2>();
            var indices = new List<int>();
            var clearing = new Rect(-_tuning.ClearingSize / 2, _tuning.ClearingSize);
            foreach (var shape in _zones.Grasslands)
            {
                if (_zones.Geometry(shape).Area <= 0f) continue;
                var random = new System.Random(1);
                float Sample() => (float)random.NextDouble();
                // Carry the remaining distance across spline segments, including the closing edge.
                float step = Mathf.Max(0.01f, _spacing);
                float distance = step * Sample();
                var points = shape.Points;
                for (int i = 0; i < points.Count; i++)
                {
                    Vector2 a = points[i], edge = points[(i + 1) % points.Count] - a;
                    float length = edge.magnitude;
                    Vector2 direction = edge.normalized;
                    while (distance < length)
                    {
                        Vector2 center = a + direction * distance +
                            Vector2.Perpendicular(direction) * Mathf.Lerp(-0.6f, 0.6f, Sample());
                        Vector2 half = new Vector2(0.3f, 0.25f) * Mathf.Lerp(0.85f, 1.15f, Sample());
                        float left = Sample() < 0.5f ? 0f : 1f;
                        distance += step * Mathf.Lerp(0.55f, 1.45f, Sample());
                        if (!Fits(center, half, clearing)) continue;
                        AddQuad(center, half, left);
                    }
                    distance -= length;
                }
            }
            if (vertices.Count == 0) return;
            _mesh = new Mesh { hideFlags = HideFlags.HideAndDontSave };
            if (vertices.Count > 65535) _mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            _mesh.SetVertices(vertices);
            _mesh.SetUVs(0, uv);
            _mesh.SetTriangles(indices, 0);
            _material = new Material(Shader.Find("Sprites/Default"))
                { mainTexture = _texture, hideFlags = HideFlags.HideAndDontSave };
            _surface = new GameObject("Grass Tufts") { hideFlags = HideFlags.HideAndDontSave };
            _surface.transform.SetParent(transform, true);
            _surface.AddComponent<MeshFilter>().sharedMesh = _mesh;
            var renderer = _surface.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = _material;
            renderer.sortingOrder = -1;

            void AddQuad(Vector2 center, Vector2 half, float left)
            {
                int start = vertices.Count;
                vertices.Add(center - half);
                vertices.Add(center + new Vector2(-half.x, half.y));
                vertices.Add(center + half);
                vertices.Add(center + new Vector2(half.x, -half.y));
                uv.Add(new Vector2(left, 0));
                uv.Add(new Vector2(left, 1));
                uv.Add(new Vector2(1 - left, 1));
                uv.Add(new Vector2(1 - left, 0));
                indices.Add(start);
                indices.Add(start + 1);
                indices.Add(start + 2);
                indices.Add(start);
                indices.Add(start + 2);
                indices.Add(start + 3);
            }
        }

        private bool Fits(Vector2 center, Vector2 half, Rect clearing)
        {
            if (!_map.Contains(center - half) || !_map.Contains(center + half) ||
                clearing.Overlaps(new Rect(center - half, half * 2))) return false;
            var forests = _zones.Forests;
            for (int i = 0; i < forests.Count; i++)
                if (forests[i].Contains(center) || forests[i].DistanceToEdge(center) <= half.magnitude)
                    return false;
            return true;
        }

        private void OnDisable() => Clear();

        private void Clear()
        {
            Release(_surface);
            Release(_mesh);
            Release(_material);
            _surface = null;
            _mesh = null;
            _material = null;
            _map = default;
        }

        private void Release(Object item)
        {
            if (!item) return;
            if (Application.IsPlaying(gameObject)) Destroy(item);
            else DestroyImmediate(item);
        }
    }
}
