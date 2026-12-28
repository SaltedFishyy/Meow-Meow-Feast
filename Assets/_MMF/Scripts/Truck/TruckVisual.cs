using MMF.Data;
using UnityEngine;
using UnityEngine.Rendering;

namespace MMF.Truck
{
    /// <summary>Builds the shell on the layout anchors and reveals the interior on entry.</summary>
    [RequireComponent(typeof(TruckArea))]
    public sealed class TruckVisual : MonoBehaviour
    {
        private static readonly int ZWrite = Shader.PropertyToID("_ZWrite");

        [SerializeField] private TruckTuning _tuning = null;
        [SerializeField] private Transform _player = null;
        [SerializeField] private Shader _shader = null;

        private TruckArea _area;
        private Material _walls;
        private Material _front;
        private float _fade;
        private float _alpha = 1f;

        private void Awake()
        {
            _area = GetComponent<TruckArea>();
            _walls = new Material(_shader) { color = new Color(0.12f, 0.14f, 0.16f) };
            _front = new Material(_walls);

            Mesh cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            float height = _tuning.WallHeight;
            for (int i = 0; i < 6; i++)
                AddBox(_area.Wall(i), cube, i < 4 ? _walls : _front, height * (i == 1 && _area.HasCab ? _tuning.CabWallScale : 1f));
            if (!_area.HasCab) return;
            AddBox(_area.Cab(0), cube, _walls, height * _tuning.CabWallScale);
            AddBox(_area.Cab(1), cube, _front, height * _tuning.CabWallScale);
        }

        private static void AddBox(Transform anchor, Mesh cube, Material material, float height)
        {
            GameObject box = new GameObject("Truck Shell");
            box.transform.SetParent(anchor, false);
            box.transform.localPosition = Vector3.back * (height * 0.5f);
            box.transform.localScale = new Vector3(1f, 1f, height);
            box.AddComponent<MeshFilter>().sharedMesh = cube;
            MeshRenderer renderer = box.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingOrder = 1; // Draw faded surfaces after the floor.
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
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
            SetOpacity(_front, alpha, changeDepth);
            _alpha = alpha;
        }

        private static void SetOpacity(Material material, float alpha, bool changeDepth)
        {
            Color color = material.color;
            color.a = alpha;
            material.color = color;
            if (!changeDepth)
                return;

            bool opaque = alpha == 1f;
            material.SetFloat(ZWrite, opaque ? 1f : 0f);
            material.renderQueue = (int)(opaque ? RenderQueue.Geometry : RenderQueue.Transparent);
        }

        private void OnDestroy()
        {
            Destroy(_walls);
            Destroy(_front);
        }
    }
}
