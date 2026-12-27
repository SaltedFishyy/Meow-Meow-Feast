using MMF.Cooking;
using MMF.Data;
using UnityEngine;

namespace MMF.UI
{
    /// <summary>Filters signed angular motion before the pot measures stirring strength.</summary>
    [DefaultExecutionOrder(110)]
    public sealed class SoupDragInput : StationDragInput
    {
        private const float SmoothingSeconds = 0.2f;
        private const float DeadZone = 0.15f;
        [SerializeField] private SoupPot _pot = null;
        private Vector2 _previous;
        private bool _pressedInPot;

        protected override ItemDefinition StationItem => _pot.Item;
        protected override bool TryPlace(ItemDefinition item) => _pot.TryPlace(item);
        protected override bool TryTakeBack(out ItemDefinition item) => _pot.TryTakeBack(out item);

        protected override void OnStationPress(Vector2 point, bool startedOnFood)
        {
            _previous = Offset(point);
            _pressedInPot = _previous.sqrMagnitude <= 1f;
        }

        private Vector2 Offset(Vector2 point)
        {
            Rect bounds = GetScreenRect(PanRect);
            return (point - bounds.center) / (bounds.width * 0.5f);
        }

        protected override void OnStationMove(Vector2 point)
        {
            if (!_pressedInPot) return;
            Vector2 current = Offset(point);
            float dt = Time.deltaTime;
            if (current.sqrMagnitude > 1f || current.sqrMagnitude <= DeadZone * DeadZone || dt <= 0f)
            {
                ResetMotion();
                return;
            }

            if (_previous.sqrMagnitude > DeadZone * DeadZone)
            {
                // A fast straight swipe can cross the dead zone between samples.
                Vector2 step = current - _previous;
                float t = step.sqrMagnitude > 0f ? Mathf.Clamp01(-Vector2.Dot(_previous, step) / step.sqrMagnitude) : 0f;
                if ((_previous + step * t).sqrMagnitude <= DeadZone * DeadZone)
                {
                    ResetMotion();
                    _previous = current;
                    return;
                }

                float speed = Vector2.SignedAngle(_previous, current) / (360f * dt);
                _pot.SetStirSpeed(Mathf.Lerp(_pot.StirTurnsPerSecond, speed, 1f - Mathf.Exp(-dt / SmoothingSeconds)));
            }
            _previous = current;
        }

        protected override void OnStationRelease(Vector2 point) { }

        protected override void OnDragEnded() => ResetMotion();

        private void ResetMotion()
        {
            _previous = Vector2.zero;
            if (_pot != null) _pot.SetStirSpeed(0f);
        }
    }
}
