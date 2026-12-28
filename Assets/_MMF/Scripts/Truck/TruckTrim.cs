using UnityEngine;

namespace MMF.Truck
{
    /// <summary>Builds decorative wheels, fenders, lights and the serving side. Nothing here collides.</summary>
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(TruckVisual))]
    public sealed class TruckTrim : MonoBehaviour
    {
        /// <summary>Radius used to convert travelled distance into wheel turns.</summary>
        internal const float WheelRadius = 0.65f;
        private const float WheelWidth = 0.2f;
        private const float FenderHeight = 0.5f;
        private const float Lift = 0.04f; // Keep thin trim in front of the wall face.
        private static readonly Color Tire = new Color(0.07f, 0.07f, 0.09f);
        private static readonly Color Hub = new Color(0.62f, 0.62f, 0.6f);
        private static readonly Color Light = new Color(0.98f, 0.85f, 0.4f);
        private static readonly Color White = new Color(0.9f, 0.88f, 0.82f);
        private static readonly Color Window = new Color(0.13f, 0.17f, 0.22f);

        private readonly Transform[] _wheels = new Transform[4];
        private TruckVisual _visual;
        private Mesh _round;
        private TextMesh _sign;

        /// <summary>Rolling parts. They do not bob with the body.</summary>
        internal Transform[] Wheels => _wheels;

        private void Start()
        {
            _visual = GetComponent<TruckVisual>();
            var area = GetComponent<TruckArea>();
            _round = Resources.GetBuiltinResource<Mesh>("New-Cylinder.fbx");
            Vector2 origin = transform.position;
            Rect outer = area.ExteriorRect, cab = area.CabRect;
            outer.position -= origin;
            cab.position -= origin;
            Material red = _visual.Paint(TruckCabVisual.Red, false), redNear = _visual.Paint(TruckCabVisual.Red, true);
            float front = (outer.xMax + cab.xMin) * 0.5f, rear = outer.xMin + 1f;
            float fenderLeft = cab.xMin + (outer.xMax - cab.xMax);
            Material light = _visual.Paint(Light, false), lightNear = _visual.Paint(Light, true);

            for (int side = 0; side < 2; side++)
            {
                bool near = side == 1;
                float sign = near ? -1f : 1f;
                float inner = cab.yMax, edge = outer.yMax;
                Material paint = near ? redNear : red;
                _visual.Box("Fender", new Vector2((fenderLeft + outer.xMax) * 0.5f, sign * (inner + edge) * 0.5f),
                    new Vector2(outer.xMax - fenderLeft, edge - inner), 0f, FenderHeight, paint);
                _visual.Box("Headlight", new Vector2(outer.xMax - 0.12f, sign * (inner + edge) * 0.5f),
                    new Vector2(0.3f, 0.45f), FenderHeight - 0.05f, FenderHeight + 0.22f, near ? lightNear : light);
                Material tire = _visual.Paint(Tire, near), hub = _visual.Paint(Hub, near);
                _wheels[side * 2] = Wheel(new Vector2(rear, sign * edge), sign, tire, hub);
                _wheels[side * 2 + 1] = Wheel(new Vector2(front, sign * edge), sign, tire, hub);
            }
            ServingSide(area, outer.yMin, redNear);
        }

        private Transform Wheel(Vector2 point, float side, Material tire, Material hub)
        {
            Transform wheel = new GameObject("Wheel").transform;
            wheel.SetParent(transform, false);
            wheel.localPosition = new Vector3(point.x, point.y + side * WheelWidth * 0.25f, -WheelRadius);
            float face = side * WheelWidth * 0.5f;
            TruckVisual.Part("Tire", wheel, _round, Vector3.zero,
                new Vector3(WheelRadius * 2f, WheelWidth * 0.5f, WheelRadius * 2f), tire);
            TruckVisual.Part("Hub", wheel, _round, Vector3.up * face, new Vector3(WheelRadius, 0.02f, WheelRadius), hub);
            Mesh cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            for (int i = 0; i < 2; i++)
                TruckVisual.Part("Spoke", wheel, cube, Vector3.up * (face + side * 0.03f),
                    i == 0 ? new Vector3(WheelRadius * 0.95f, 0.02f, 0.12f) : new Vector3(0.12f, 0.02f, WheelRadius * 0.95f), tire);
            return wheel;
        }

        private void ServingSide(TruckArea area, float face, Material red)
        {
            Material white = _visual.Paint(White, true);
            Transform left = area.Wall(4), right = area.Wall(5);
            foreach (Transform wall in new[] { left, right })
                _visual.Box("Stripe", new Vector2(wall.localPosition.x, face), new Vector2(wall.localScale.x, Lift), 0.12f, 0.38f, red);

            // Keep the window clear of the rear wheel and the door.
            float wallRight = left.localPosition.x + left.localScale.x * 0.5f;
            float width = Mathf.Min(2.4f, left.localScale.x * 0.5f);
            float x = wallRight - 0.3f - width * 0.5f;
            float top = _visual.WallHeight * 0.88f, bottom = _visual.WallHeight * 0.32f;
            _visual.Box("Window Frame", new Vector2(x, face), new Vector2(width, Lift * 1.5f), bottom, top, white);
            _visual.Box("Window", new Vector2(x, face), new Vector2(width - 0.16f, Lift * 2.5f), bottom + 0.08f, top, _visual.Paint(Window, true));

            const int stripes = 8;
            const float reach = 0.3f, drop = 0.16f;
            float length = new Vector2(reach, drop).magnitude;
            for (int i = 0; i < stripes; i++)
            {
                float step = (width + 0.3f) / stripes;
                Transform stripe = _visual.Box("Awning", new Vector2(x + (i - (stripes - 1) * 0.5f) * step, face - reach * 0.5f),
                    new Vector2(step, length), top - drop * 0.5f, top - drop * 0.5f + 0.05f, i % 2 == 0 ? red : white);
                stripe.localRotation = Quaternion.Euler(-Mathf.Atan2(drop, reach) * Mathf.Rad2Deg, 0f, 0f);
            }

            Vector2 board = new Vector2(Mathf.Min(1.9f, right.localScale.x * 0.6f), Lift * 1.5f);
            float middle = _visual.WallHeight * 0.68f;
            _visual.Box("Sign", new Vector2(right.localPosition.x, face), board, middle - 0.32f, middle + 0.32f, red);
            _sign = new GameObject("Sign Text").AddComponent<TextMesh>();
            _sign.transform.SetParent(_visual.Body, false);
            _sign.transform.localPosition = new Vector3(right.localPosition.x, face - Lift * 2f, -middle);
            _sign.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            _sign.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _sign.text = "MMF";
            _sign.fontSize = 64;
            _sign.characterSize = 0.09f;
            _sign.fontStyle = FontStyle.Bold;
            _sign.anchor = TextAnchor.MiddleCenter;
            _sign.GetComponent<MeshRenderer>().sharedMaterial = _sign.font.material;
            _sign.GetComponent<MeshRenderer>().sortingOrder = 1;
        }

        private void LateUpdate()
        {
            if (_sign.color.a == _visual.NearAlpha) return;
            _sign.color = new Color(1f, 1f, 1f, _visual.NearAlpha);
        }
    }
}
