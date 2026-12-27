using UnityEngine;

namespace MMF.Core
{
    /// <summary>Splits the live map at its vertical center line.</summary>
    public sealed class WorldZones : MonoBehaviour
    {
        [SerializeField] private MapBounds _map = null;
        [SerializeField] private Transform _forest = null;
        [SerializeField] private Transform _grass = null;

        /// <summary>Left half of the map in world coordinates.</summary>
        public Rect ForestRect => Half(_map.WorldRect, false);
        /// <summary>Right half of the map in world coordinates.</summary>
        public Rect GrassRect => Half(_map.WorldRect, true);

        private static Rect Half(Rect map, bool right) =>
            new Rect(right ? map.center.x : map.xMin, map.yMin, map.width * 0.5f, map.height);

        private void LateUpdate() => RefreshLayout();

        /// <summary>Fits both ground sprites to the current map.</summary>
        public void RefreshLayout()
        {
            Fit(_forest, ForestRect);
            Fit(_grass, GrassRect);
        }

        private static void Fit(Transform ground, Rect rect)
        {
            ground.position = rect.center;
            ground.localScale = new Vector3(rect.width, rect.height, 1f);
        }
    }
}
