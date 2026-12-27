using MMF.Cooking;
using MMF.Data;
using UnityEngine;

namespace MMF.UI
{
    /// <summary>Recognizes pan swipes and collects cooked food.</summary>
    [DefaultExecutionOrder(110)]
    public sealed class PanDragInput : StationDragInput
    {
        [SerializeField] private PanCooking _pan = null;
        [SerializeField, Range(0f, 1f)] private float _minimumSwipeWidthRatio = 0.15f;

        private Vector2 _pressPoint;
        private Vector2 _previousPoint;
        private float _minimumSwipeDistance;
        private bool _swipeHitFood;

        protected override ItemDefinition StationItem => _pan.Item;
        protected override bool TryPlace(ItemDefinition item) => _pan.TryPlace(item);
        protected override bool TryTakeBack(out ItemDefinition item) => _pan.TryTakeBack(out item);

        protected override void OnStationPress(Vector2 point, bool startedOnFood)
        {
            _pressPoint = _previousPoint = point;
            _minimumSwipeDistance = GetScreenRect(PanRect).width * _minimumSwipeWidthRatio;
            _swipeHitFood = startedOnFood;
        }

        protected override void OnStationMove(Vector2 point)
        {
            if (!_swipeHitFood && Food.enabled)
                _swipeHitFood = Intersects(_previousPoint, point, GetScreenRect(Food.rectTransform));
            _previousPoint = point;
        }

        protected override void OnStationRelease(Vector2 point)
        {
            if (!_swipeHitFood) return;

            float distanceSquared = (point - _pressPoint).sqrMagnitude;
            if (distanceSquared > 0f && distanceSquared >= _minimumSwipeDistance * _minimumSwipeDistance)
                FlipFood();
        }

        private void FlipFood()
        {
            if (!_pan.TryFlip(out ItemDefinition cooked) || cooked == null || Backpack.TryAdd(cooked))
                return;

            _pan.PutBackCooked(cooked);
            Backpack.ShowFailure();
        }

        private static bool Intersects(Vector2 start, Vector2 end, Rect rect)
        {
            Vector2 delta = end - start;
            float enter = 0f;
            float exit = 1f;
            return ClipAxis(start.x, delta.x, rect.xMin, rect.xMax, ref enter, ref exit) &&
                   ClipAxis(start.y, delta.y, rect.yMin, rect.yMax, ref enter, ref exit);
        }

        private static bool ClipAxis(float start, float delta, float min, float max, ref float enter, ref float exit)
        {
            if (delta == 0f) return start >= min && start <= max;

            float first = (min - start) / delta;
            float last = (max - start) / delta;
            enter = Mathf.Max(enter, Mathf.Min(first, last));
            exit = Mathf.Min(exit, Mathf.Max(first, last));
            return enter <= exit;
        }
    }
}
