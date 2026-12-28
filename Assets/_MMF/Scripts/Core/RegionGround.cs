using System.Collections.Generic;
using UnityEngine;

namespace MMF.Core
{
    /// <summary>Builds transient ground meshes in both Scene view and Play.</summary>
    [ExecuteAlways, RequireComponent(typeof(WorldZones))]
    public sealed class RegionGround : MonoBehaviour
    {
        private readonly List<Object> _generated = new();
        private WorldZones _zones;
        private Rect _map;

        private void OnEnable()
        {
            _zones = GetComponent<WorldZones>();
            Update();
        }

#if UNITY_EDITOR
        /// <summary>Rebuild transient ground after a layout edit.</summary>
        public void ReloadLayout()
        {
            _zones.ReloadLayout();
            _map = default;
            Update();
            if (TryGetComponent<GrassTufts>(out var tufts)) tufts.ReloadLayout();
        }
#endif

        private void Update()
        {
            if (_zones == null || _map == _zones.Map) return;
            Clear();
            _map = _zones.Map;
            Draw(_zones.Grasslands, new Color32(155, 174, 96, 255), -3);
            Draw(_zones.Forests, new Color32(53, 103, 89, 255), -2);
        }

        private void Draw(IReadOnlyList<RegionShape> shapes, Color color, int order)
        {
            var material = new Material(Shader.Find("Sprites/Default"))
                { color = color, hideFlags = HideFlags.HideAndDontSave };
            _generated.Add(material);
            foreach (var shape in shapes)
            {
                var geometry = _zones.Geometry(shape);
                if (geometry.Indices.Count == 0) continue;
                var mesh = new Mesh { hideFlags = HideFlags.HideAndDontSave };
                mesh.SetVertices(geometry.Vertices);
                mesh.SetTriangles(geometry.Indices, 0);
                var surface = new GameObject("Region Ground") { hideFlags = HideFlags.HideAndDontSave };
                surface.transform.SetParent(transform, true);
                surface.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = surface.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.sortingOrder = order;
                _generated.Add(surface);
                _generated.Add(mesh);
            }
        }

        private void OnDisable() => Clear();

        private void Clear()
        {
            foreach (var item in _generated)
            {
                if (item == null) continue;
                if (Application.IsPlaying(gameObject)) Destroy(item);
                else DestroyImmediate(item);
            }
            _generated.Clear();
            _map = default;
        }
    }
}
