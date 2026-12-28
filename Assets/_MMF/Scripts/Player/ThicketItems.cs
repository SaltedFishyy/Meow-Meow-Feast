using System.Collections.Generic;
using MMF.Cooking;
using MMF.Core;
using MMF.Truck;
using UnityEngine;

namespace MMF.Player
{
    /// <summary>Slides loose ground items out of forest obstacles after landing.</summary>
    public sealed class ThicketItems : MonoBehaviour
    {
        private const float Clearance = 0.3f;
        private const float ContactTolerance = 0.00001f;
        private const float SlideSeconds = 0.2f;
        [SerializeField] private ForestTrees _trees = null;
        [SerializeField] private MapBounds _map = null;
        [SerializeField] private TruckArea _truck = null;

        private struct Slide
        {
            internal WorldItem Item;
            internal Vector2 Target;
            internal Vector2 Last;
            internal float Remaining;
        }

        private readonly List<Slide> _slides = new(16);

        private void LateUpdate()
        {
            var boxes = _trees.Thickets;
            Rect map = _map.WorldRect;
            Rect truck = _truck.ExteriorRect;
            for (int i = _slides.Count - 1; i >= 0; i--)
            {
                Slide slide = _slides[i];
                if (slide.Item == null || !slide.Item.isActiveAndEnabled ||
                    (Vector2)slide.Item.transform.position != slide.Last ||
                    !IsFree(slide.Target, boxes, map, truck))
                {
                    // A push or a moving truck can invalidate the old route.
                    _slides.RemoveAt(i);
                    continue;
                }

                Transform root = slide.Item.transform;
                Vector3 position = root.position;
                slide.Last = Vector2.Lerp(slide.Last, slide.Target, Time.deltaTime / slide.Remaining);
                root.position = new Vector3(slide.Last.x, slide.Last.y, position.z);
                slide.Remaining -= Time.deltaTime;
                if (slide.Remaining <= 0f) _slides.RemoveAt(i);
                else _slides[i] = slide;
            }

            var items = WorldItem.ActiveItems;
            for (int i = 0; i < items.Count; i++)
            {
                WorldItem item = items[i];
                if (MushroomSpot.IsRooted(item) || IsSliding(item)) continue;
                Vector2 point = item.transform.position;
                if (TryFindExit(point, boxes, map, truck, out Vector2 target))
                    _slides.Add(new Slide { Item = item, Last = point, Target = target, Remaining = SlideSeconds });
            }
        }

        private bool IsSliding(WorldItem item)
        {
            for (int i = 0; i < _slides.Count; i++)
                if (_slides[i].Item == item) return true;
            return false;
        }

        /// <summary>Finds the nearest clear point only for centers inside a thicket.</summary>
        public static bool TryFindExit(Vector2 point, IReadOnlyList<Rect> boxes, Rect map, Rect truck,
            out Vector2 target)
        {
            target = point;
            int index = 0;
            while (index < boxes.Count && !boxes[index].Contains(point)) index++;
            if (index == boxes.Count) return false;

            // For axis-aligned rectangles the closest free point is a projection
            // onto an edge or an intersection of two edges, including neighbouring boxes.
            float best = float.PositiveInfinity;
            for (int x = -1; x < 2 * (boxes.Count + 1); x++)
            {
                float px = Coordinate(point, boxes, truck, x, 0);
                float dx = px - point.x;
                if (dx * dx >= best) continue;
                for (int y = -1; y < 2 * (boxes.Count + 1); y++)
                {
                    Vector2 candidate = new(px, Coordinate(point, boxes, truck, y, 1));
                    float distance = (candidate - point).sqrMagnitude;
                    if (distance >= best || !IsFree(candidate, boxes, map, truck)) continue;
                    best = distance;
                    target = candidate;
                }
            }
            return best < float.PositiveInfinity;
        }

        private static float Coordinate(Vector2 point, IReadOnlyList<Rect> boxes, Rect truck, int edge, int axis)
        {
            if (edge < 0) return point[axis];
            Rect box = edge / 2 == boxes.Count ? truck : boxes[edge / 2];
            return edge % 2 == 0 ? box.min[axis] - Clearance : box.max[axis] + Clearance;
        }

        private static bool IsFree(Vector2 point, IReadOnlyList<Rect> boxes, Rect map, Rect truck)
        {
            if (!map.Contains(point) || Blocks(truck, point)) return false;
            for (int i = 0; i < boxes.Count; i++)
                if (Blocks(boxes[i], point)) return false;
            return true;
        }

        private static bool Blocks(Rect box, Vector2 p) =>
            p.x > box.xMin - Clearance + ContactTolerance && p.x < box.xMax + Clearance - ContactTolerance &&
            p.y > box.yMin - Clearance + ContactTolerance && p.y < box.yMax + Clearance - ContactTolerance;
    }
}
