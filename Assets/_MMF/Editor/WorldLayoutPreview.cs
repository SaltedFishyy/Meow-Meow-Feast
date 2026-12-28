using System.Collections.Generic;
using MMF.Cooking;
using MMF.Core;
using MMF.Data;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace MMF.Editor
{
    // One hidden, unsaved mesh object, so colours follow the same path as Play.
    internal sealed class WorldLayoutPreview
    {
        private readonly WorldZones _zones;
        private readonly ForestTrees _trees;
        private readonly ForestTuning _forest;
        private readonly ForageTuning _forage;
        private readonly Sprite _circle;
        private readonly List<(Vector2 position, float scale, Sprite sprite)> _placements = new();
        private List<Vector2>[] _spots;
        private Mesh _mesh;
        private GameObject _surface;
        private readonly List<Material> _materials = new();

        internal int MushroomCount => _forage ? _forage.MushroomCount : 0;

        internal WorldLayoutPreview(WorldZones zones)
        {
            _zones = zones;
            foreach (var trees in Object.FindObjectsByType<ForestTrees>())
            {
                using var data = new SerializedObject(trees);
                if (data.FindProperty("_zones").objectReferenceValue != zones) continue;
                _trees = trees;
                _forest = data.FindProperty("_tuning").objectReferenceValue as ForestTuning;
                _circle = data.FindProperty("_circle").objectReferenceValue as Sprite;
                break;
            }
            foreach (var patches in Object.FindObjectsByType<MushroomPatches>())
            {
                using var data = new SerializedObject(patches);
                if (data.FindProperty("_zones").objectReferenceValue != zones) continue;
                _forage = data.FindProperty("_tuning").objectReferenceValue as ForageTuning;
                break;
            }
        }

        internal bool Uses(ScriptableObject asset) => asset == _forest || asset == _forage;

        internal void Clear()
        {
            Object.DestroyImmediate(_surface);
            Object.DestroyImmediate(_mesh);
            foreach (var material in _materials) Object.DestroyImmediate(material);
            _materials.Clear();
            _surface = null;
            _mesh = null;
            _spots = null;
            _placements.Clear();
        }

        internal void Build(Rect map)
        {
            Clear();
            if (!_trees || !_forest) return;
            var forests = _zones.Forests;
            var boxes = ForestLayout.Build(forests, map, _forest, _forest.Seed);
            if (_forage)
                _spots = MushroomPatches.Layout(forests, map, boxes, _forage, _forage.MushroomSeed);
            var random = new System.Random(_forest.Seed);
            foreach (var box in boxes) _placements.AddRange(_trees.Fill(box, random));
            if (_placements.Count == 0) return;
            _placements.Sort((a, b) => b.position.y.CompareTo(a.position.y));
            var sprite = _placements[0].sprite;
            _mesh = new Mesh { hideFlags = HideFlags.HideAndDontSave, indexFormat = IndexFormat.UInt32 };
            var vertices = new List<Vector3>();
            var uv = new List<Vector2>();
            var indices = new List<int>();
            var colors = new List<Color32>();
            _mesh.subMeshCount = _circle ? 2 : 1;
            int split = 0;
            if (_circle)
            {
                Append(_circle, true);
                split = indices.Count;
            }
            Append(sprite, false);
            _mesh.SetVertices(vertices);
            _mesh.SetUVs(0, uv);
            _mesh.SetColors(colors);
            if (_circle) _mesh.SetTriangles(indices, 0, split, 0);
            _mesh.SetTriangles(indices, split, indices.Count - split, _circle ? 1 : 0);
            _mesh.RecalculateBounds();
            _mesh.UploadMeshData(true);
            if (_circle) AddMaterial(_circle);
            AddMaterial(sprite);
            _surface = new GameObject("Tree Preview") { hideFlags = HideFlags.HideAndDontSave };
            _surface.AddComponent<MeshFilter>().sharedMesh = _mesh;
            var renderer = _surface.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = _materials.ToArray();
            renderer.sortingOrder = 1;

            void AddMaterial(Sprite image) => _materials.Add(new Material(Shader.Find("Sprites/Default"))
                { mainTexture = image.texture, hideFlags = HideFlags.HideAndDontSave });

            void Append(Sprite image, bool shadow)
            {
                var bounds = sprite.bounds;
                var points = image.vertices;
                var coords = image.uv;
                var triangles = image.triangles;
                Color32 color = shadow ? new Color(.05f, .04f, .09f, .28f) : Color.white;
                foreach (var tree in _placements)
                {
                    int start = vertices.Count;
                    foreach (int index in triangles) indices.Add(start + index);
                    foreach (var point in points)
                    {
                        // Match UprightVisual's ground shadow and scaled bottom pivot.
                        var offset = shadow ? new Vector2(point.x * bounds.size.x, point.y * .42f)
                            : (point - Vector2.up * bounds.min.y) * tree.scale;
                        vertices.Add(tree.position + offset);
                        colors.Add(color);
                    }
                    uv.AddRange(coords);
                }
            }
        }

        internal void Draw()
        {
            if (Event.current.type != EventType.Repaint) return;
            if (_spots == null) return;
            foreach (var group in _spots)
                foreach (var point in group)
                {
                    float radius = HandleUtility.GetHandleSize(point) * .055f;
                    using (new Handles.DrawingScope(Color.black))
                        Handles.DrawSolidDisc(point, Vector3.forward, radius * 1.35f);
                    using (new Handles.DrawingScope(new Color(1f, .75f, .15f)))
                        Handles.DrawSolidDisc(point, Vector3.forward, radius);
                }
        }
    }
}
