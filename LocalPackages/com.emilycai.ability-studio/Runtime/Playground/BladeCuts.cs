using System;
using System.Collections.Generic;
using AbilityStudio.Model;
using AbilityStudio.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AbilityStudio.Playground
{
    /// <summary>Clips a billboard into complementary polygons along the projected swing tangent.</summary>
    internal sealed class BladeCuts
    {
        private readonly Func<string, Sprite, int, SpriteRenderer> _make;
        private readonly Func<string, GameObject> _child;
        private readonly Material _ink;
        private readonly MaterialPropertyBlock _properties = new();
        private readonly Action<Object> _remove;
        private readonly Sprite _square;
        private readonly CombatWalls _walls;
        private readonly List<(Renderer view, double start, float duration, Vector3 origin,
            Vector3 delta, Vector3 scale, float spin, float height, Quaternion rotation, Mesh half, Color tint)> _pieces = new();

        internal BladeCuts(Func<string, Sprite, int, SpriteRenderer> make, Action<Object> remove, Sprite square,
            CombatWalls walls, Func<string, GameObject> child, Material ink)
        { _child = child; _ink = ink; _make = make; _remove = remove; _square = square; _walls = walls; }

        internal void Show(HitFeedbackRequest hit, Transform camera, double now, Sprite sprite, Color tint, float size, float side)
        {
            if (hit.Swing == null || camera == null || size <= 0) return;
            var tangent = Vector3.Cross(hit.Direction, Vector3.forward) * side;
            Vector2 line = camera.InverseTransformDirection(tangent);
            line.Normalize();
            if (line.sqrMagnitude < .5f) return;
            var center = hit.Position + camera.up * (size * .5f);
            if (hit.Effect is CutFeedback cut)
            {
                var mark = _make("切割刀痕", _square, 30);
                mark.color = Color.Lerp(Color.white, new Color(1, .81f, .25f), hit.Swing.ComboRatio);
                var angle = Quaternion.AngleAxis(Mathf.Atan2(line.y, line.x) * Mathf.Rad2Deg, Vector3.forward);
                var scale = new Vector3(size * 1.36f, cut.Width, 1);
                _pieces.Add((mark, now, cut.Duration, center, Vector3.zero, scale, 0, 0, camera.rotation * angle, null, mark.color));
                return;
            }
            if (!(hit.Effect is SliceFeedback slice)) return;
            sprite = sprite != null ? sprite : _square;
            var normal = new Vector2(-line.y, line.x);
            float boost = hit.Swing.Finishing ? hit.Swing.ComboRatio : 0;
            for (int sign = -1; sign <= 1; sign += 2)
            {
                var half = Half(sprite, normal * sign);
                var go = _child("致死切片");
                go.AddComponent<MeshFilter>().sharedMesh = half;
                var view = go.AddComponent<MeshRenderer>();
                view.sortingOrder = 24;
                view.sharedMaterial = _ink;
                _properties.Clear();
                _properties.SetTexture("_MainTex", sprite.texture);
                _properties.SetColor("_Color", tint);
                view.SetPropertyBlock(_properties);
                var movement = hit.Direction * (sign * side * slice.Distance * (1 + boost));
                var delta = _walls.Limit(hit.Position, movement, size * .25f);
                var scale = Vector3.one * (size * sprite.pixelsPerUnit / sprite.rect.height);
                _pieces.Add((view, now, slice.Duration, center, delta, scale,
                    sign * slice.Spin * (1 + boost), slice.Height * (1 + boost), camera.rotation, half, tint));
            }
        }

        private static Mesh Half(Sprite source, Vector2 normal)
        {
            var rect = source.rect;
            var half = new Mesh { hideFlags = HideFlags.HideAndDontSave };
            Vector2 middle = rect.size * .5f;
            var poly = new List<Vector2>(5);
            var previous = Vector2.zero;
            for (int i = 0; i < 4; i++)
            {
                var next = new Vector2(i == 1 || i == 2 ? rect.width : 0, i < 2 ? rect.height : 0);
                float a = Vector2.Dot(previous - middle, normal), b = Vector2.Dot(next - middle, normal);
                if (a * b < 0) poly.Add(Vector2.Lerp(previous, next, a / (a - b)));
                if (b >= 0) poly.Add(next);
                previous = next;
            }
            var vertices = new Vector3[poly.Count];
            var uv = new Vector2[poly.Count];
            for (int i = 0; i < poly.Count; ++i)
            {
                vertices[i] = (poly[i] - middle) / source.pixelsPerUnit;
                uv[i] = (rect.min + poly[i]) / new Vector2(source.texture.width, source.texture.height);
            }
            var triangles = new int[(poly.Count - 2) * 3];
            for (int i = 0; i < poly.Count - 2; ++i)
            { triangles[i * 3 + 1] = i + 1; triangles[i * 3 + 2] = i + 2; }
            half.vertices = vertices;
            half.uv = uv;
            half.triangles = triangles;
            return half;
        }

        internal void Draw(double now, Transform camera)
        {
            for (int i = _pieces.Count - 1; i >= 0; --i)
            {
                var p = _pieces[i];
                float t = Mathf.Clamp01((float)(now - p.start) / p.duration);
                if (t >= 1) { End(i); continue; }
                float ease = 1 - (1 - t) * (1 - t);
                var position = p.origin + p.delta * ease + camera.up * (4 * p.height * t * (1 - t));
                p.view.transform.SetPositionAndRotation(position, p.rotation * Quaternion.AngleAxis(p.spin * ease, Vector3.forward));
                float fade = p.half ? Mathf.Clamp01(4 * (1 - t)) : 1 - t;
                p.view.transform.localScale = p.half ? p.scale * fade : Vector3.Scale(p.scale, new Vector3(1, fade, 1));
                var color = p.tint; color.a *= fade;
                if (p.view is SpriteRenderer mark) mark.color = color;
                else
                {
                    p.view.GetPropertyBlock(_properties);
                    _properties.SetColor("_Color", color);
                    p.view.SetPropertyBlock(_properties);
                }
            }
        }

        private void End(int index)
        {
            var piece = _pieces[index];
            if (piece.view != null)
            {
                if (piece.half != null) _remove(piece.half);
                _remove(piece.view.gameObject);
            }
            _pieces.RemoveAt(index);
        }

        internal void Clear() { while (_pieces.Count > 0) End(_pieces.Count - 1); }
    }
}
