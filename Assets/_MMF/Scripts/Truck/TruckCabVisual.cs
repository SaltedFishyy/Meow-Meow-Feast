using UnityEngine;

namespace MMF.Truck
{
    /// <summary>Builds the cab shell, windshield and dashboard, and keeps the steering wheel facing the camera.</summary>
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(TruckVisual))]
    public sealed class TruckCabVisual : MonoBehaviour
    {
        internal static readonly Color Red = new Color(0.62f, 0.16f, 0.13f);
        private static readonly Color Glass = new Color(0.38f, 0.62f, 0.7f, 0.85f);
        private static readonly Color Dash = new Color(0.17f, 0.21f, 0.29f);
        private static readonly Color Dial = new Color(0.6f, 0.6f, 0.52f);
        private const float SideThickness = 0.2f;
        private const float HoodScale = 0.5f;
        private const float DashHeight = 0.5f;
        private const float DashMargin = 0.25f;

        [SerializeField] private Transform _seat = null;
        [SerializeField] private Transform _steering = null;
        private Transform _camera;

        private void Start()
        {
            _camera = Camera.main.transform;
            var visual = GetComponent<TruckVisual>();
            var area = GetComponent<TruckArea>();
            Vector2 origin = transform.position;
            Rect kitchen = area.InteriorRect, cab = area.CabRect, outer = area.ExteriorRect;
            kitchen.position -= origin;
            cab.position -= origin;
            outer.position -= origin;
            float height = visual.CabHeight;
            float hood = height * HoodScale;
            Material cream = visual.Paint(new Color(0.8f, 0.71f, 0.54f), false);
            Material creamNear = visual.Paint(cream.color, true);
            Material red = visual.Paint(Red, false);
            Material redNear = visual.Paint(Red, true);

            // The kitchen's end wall frames the opening; the cab is lower and narrower.
            float wallEnd = kitchen.xMax + (outer.xMax - cab.xMax);
            Side(cab.yMax, outer.yMax, cream, red);
            Side(outer.yMin, cab.yMin, creamNear, redNear);
            void Side(float bottom, float top, Material end, Material paint)
            {
                Span("Kitchen End", kitchen.xMax, wallEnd, bottom, top, visual.WallHeight, end);
                bool upper = bottom > 0f;
                float inner = upper ? bottom : top - SideThickness;
                Span("Cab Side", wallEnd, outer.xMax, inner, inner + SideThickness, height, paint);
            }
            float left = cab.yMin - SideThickness, right = cab.yMax + SideThickness;
            Span("Nose", cab.xMax, outer.xMax, left, right, hood, red);

            // Slanted glass stays visible from the tilted camera.
            float run = cab.xMax - outer.xMax, rise = height - hood;
            Transform glass = visual.Box("Windshield", new Vector2((cab.xMax + outer.xMax) * 0.5f, 0f),
                new Vector2(0.06f, right - left), 0f, new Vector2(run, rise).magnitude, visual.Paint(Glass, false));
            glass.localPosition = new Vector3(glass.localPosition.x, 0f, -(hood + height) * 0.5f);
            glass.localRotation = Quaternion.Euler(0f, Mathf.Atan2(-run, rise) * Mathf.Rad2Deg, 0f);

            Transform board = area.Cab(2);
            Vector2 size = board.localScale;
            size.x -= DashMargin;
            visual.Box("Dashboard", (Vector2)board.localPosition + Vector2.right * (DashMargin * 0.5f), size, 0f, DashHeight,
                visual.Paint(Dash, false));
            Mesh round = Resources.GetBuiltinResource<Mesh>("New-Cylinder.fbx");
            Material dial = visual.Paint(Dial, false);
            for (int i = -1; i <= 1; i++)
            {
                Transform part = TruckVisual.Part("Dial", visual.Body, round, new Vector3(
                    board.localPosition.x, _seat.localPosition.y + i * 0.34f, -DashHeight), new Vector3(0.24f, 0.02f, 0.24f), dial);
                part.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }

            void Span(string label, float xMin, float xMax, float yMin, float yMax, float top, Material paint) =>
                visual.Box(label, new Vector2(xMin + xMax, yMin + yMax) * 0.5f, new Vector2(xMax - xMin, yMax - yMin), 0f, top, paint);
        }

        private void LateUpdate() => _steering.rotation = _camera.rotation;
    }
}
