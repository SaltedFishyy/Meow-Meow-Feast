using System.Collections.Generic;
using MMF.Data;
using UnityEngine;
using UnityEngine.Rendering;

namespace MMF.Truck
{
    /// <summary>Builds the shell and reveals the interior on entry. Other truck visuals share its paints and body.</summary>
    [RequireComponent(typeof(TruckArea))]
    public sealed class TruckVisual : MonoBehaviour
    {
        private static readonly int ZWrite = Shader.PropertyToID("_ZWrite");
        private static readonly Color PlainWall = new Color(0.12f, 0.14f, 0.16f);
        private static readonly Color Cream = new Color(0.8f, 0.71f, 0.54f);

        [SerializeField] private TruckTuning _tuning = null;
        [SerializeField] private Transform _player = null;
        [SerializeField] private Shader _shader = null;

        private readonly List<Material> _paints = new List<Material>();
        private readonly List<Material> _nearPaints = new List<Material>();
        private TruckArea _area;
        private Transform _body;
        private Mesh _cube;
        private float _fade;
        private float _alpha = 1f;

        /// <summary>Parent of everything that bobs with the shell.</summary>
        internal Transform Body => _body;
        /// <summary>Opacity shared by the shell parts between the camera and the interior.</summary>
        internal float NearAlpha => _alpha;
        internal float WallHeight => _tuning.WallHeight;
        internal float CabHeight => _tuning.WallHeight * _tuning.CabWallScale;

        private void Awake()
        {
            _area = GetComponent<TruckArea>();
            _cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            _body = new GameObject("Truck Body").transform;
            _body.SetParent(transform, false);
        }

        private void Start()
        {
            Color color = _area.HasCab ? Cream : PlainWall;
            Material far = Paint(color, false);
            Material near = Paint(color, true);
            for (int i = 0; i < 6; i++)
            {
                if (i == 1 && _area.HasCab) continue; // TruckCabVisual builds the nose.
                Transform wall = _area.Wall(i);
                Box("Truck Shell", wall.localPosition, wall.localScale, 0f, WallHeight, i < 4 ? far : near);
            }
        }

        /// <summary>Creates a paint. Near paints fade while the player is inside.</summary>
        internal Material Paint(Color color, bool near)
        {
            var material = new Material(_shader) { color = color };
            _paints.Add(material);
            if (near) _nearPaints.Add(material);
            if (color.a < 1f) SetDepth(material, false);
            return material;
        }

        /// <summary>Adds a box to the body, spanning the given heights above the ground.</summary>
        internal Transform Box(string label, Vector2 center, Vector2 size, float bottom, float top, Material paint) =>
            Part(label, _body, _cube, new Vector3(center.x, center.y, -(bottom + top) * 0.5f),
                new Vector3(size.x, size.y, top - bottom), paint);

        internal static Transform Part(string label, Transform parent, Mesh mesh, Vector3 position, Vector3 scale, Material paint)
        {
            GameObject part = new GameObject(label);
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = part.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = paint;
            renderer.sortingOrder = 1; // Draw faded surfaces after the floor.
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return part.transform;
        }

        private void LateUpdate()
        {
            float target = _area.Contains(_player.position) ? 1f : 0f;
            float duration = _tuning.FrontFadeSeconds;
            _fade = duration <= 0f ? target : Mathf.MoveTowards(_fade, target, Time.deltaTime / duration);
            float alpha = Mathf.Lerp(1f, _tuning.FrontWallAlpha, _fade);
            if (alpha == _alpha)
                return;

            bool changeDepth = (alpha == 1f) != (_alpha == 1f);
            foreach (Material paint in _nearPaints)
            {
                Color color = paint.color;
                color.a = alpha;
                paint.color = color;
                if (changeDepth) SetDepth(paint, alpha == 1f);
            }
            _alpha = alpha;
        }

        private static void SetDepth(Material material, bool opaque)
        {
            material.SetFloat(ZWrite, opaque ? 1f : 0f);
            material.renderQueue = (int)(opaque ? RenderQueue.Geometry : RenderQueue.Transparent);
        }

        private void OnDestroy()
        {
            foreach (Material paint in _paints) Destroy(paint);
        }
    }
}
