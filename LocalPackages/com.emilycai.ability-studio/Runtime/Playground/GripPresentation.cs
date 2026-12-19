using System;
using System.Collections.Generic;
using AbilityStudio.Model;
using AbilityStudio.Runtime;
using UnityEngine;

namespace AbilityStudio.Playground
{
    /// <summary>Shared articulated jaws, target indicators and cosmetic death copies.</summary>
    internal sealed class GripPresentation
    {
        private readonly CombatWalls _walls;
        private readonly Func<string, Sprite, int, SpriteRenderer> _make;
        private readonly Action<UnityEngine.Object> _remove;
        private readonly Sprite _square;
        private readonly List<SpriteRenderer> _parts = new();
        private readonly List<Impact> _impacts = new();
        private GripCast _pose, _mark;
        private int _used;

        private sealed class Impact
        {
            internal HitFeedbackRequest Hit;
            internal PinchFeedback Effect;
            internal double Start;
            internal Vector3 Rest;
            internal Transform Body;
            internal SpriteRenderer Copy;
            internal float Size;
            internal Color Tint;
        }

        internal GripPresentation(CombatWalls walls, Func<string, Sprite, int, SpriteRenderer> make,
            Action<UnityEngine.Object> remove, Sprite square)
        { _walls = walls; _make = make; _remove = remove; _square = square; }

        internal void Begin(GripCast pose)
        {
            _pose = pose;
            if (pose.Grabbing && !pose.Charging) _mark = pose;
        }

        internal void Show(HitFeedbackRequest hit, double now, (Transform body, Sprite sprite, Color tint) look)
        {
            var impact = new Impact { Hit = hit, Start = now, Effect = (PinchFeedback)hit.Effect, Tint = look.tint };
            if (hit.Target.IsAlive)
            {
                if (look.body == null) return;
                for (int i = _impacts.Count - 1; i >= 0; --i)
                    if (_impacts[i].Body == look.body) End(i);
                impact.Body = look.body;
                impact.Rest = look.body.localScale;
            }
            else
            {
                impact.Size = look.body == null ? hit.Target.Radius * 2 : look.body.lossyScale.y;
                impact.Copy = _make(hit.Grip.Grabbing ? "夹回残影" : "夹碎残影", look.sprite != null ? look.sprite : _square, 26);
                impact.Copy.color = look.tint;
            }
            _impacts.Add(impact);
        }

        private static readonly Color Gold = new(1, .76f, .14f);
        private static readonly Color Steel = new(.69f, .88f, .97f);
        private static readonly Color Red = new(.95f, .27f, .15f);
        private static readonly Color Edge = new(.14f, .18f, .26f);

        private void Bar(Transform camera, Vector3 a, Vector3 b, float width, Color color, int order)
        {
            if (_parts.Count <= _used) _parts.Add(_make("夹臂与反馈", _square, order));
            var part = _parts[_used++];
            var d = camera.InverseTransformDirection(b - a);
            part.enabled = true; part.color = color; part.sortingOrder = order;
            part.transform.SetPositionAndRotation((a + b) * .5f - camera.forward * .08f,
                camera.rotation * Quaternion.AngleAxis(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, Vector3.forward));
            part.transform.localScale = new Vector3(new Vector2(d.x, d.y).magnitude + width * .35f, width, 1);
        }

        private void Highlight(Transform camera, ISkillTarget target, Color color, bool marked)
        {
            if (target == null || !target.IsAlive) return;
            var at = target.Position + camera.up * target.Radius;
            for (int i = -1; i <= 1; i += 2)
            {
                var corner = at + camera.right * (i * (target.Radius + .13f));
                var mid = corner - i * camera.right * .11f;
                Bar(camera, corner + camera.up * .17f, mid, .06f, color, 32);
                Bar(camera, corner - camera.up * .17f, mid, .06f, color, 32);
                if (!marked) continue;
                var peak = at + camera.up * (target.Radius + .14f);
                Bar(camera, peak, peak + camera.up * .16f + camera.right * (i * .13f), .085f, color, 32);
            }
        }

        internal void Draw(double now, Transform camera)
        {
            _used = 0;
            if (_pose != null && !_pose.Cancelled) DrawArms(_pose, now, camera);
            if (_mark?.Marked == true) Highlight(camera, _mark.Target, Gold, true);
            for (int i = _impacts.Count - 1; i >= 0; --i)
                if (!DrawImpact(_impacts[i], now, camera)) End(i);
            for (int i = _used; i < _parts.Count; ++i) _parts[i].enabled = false;
        }

        private void DrawArms(GripCast g, double now, Transform camera)
        {
            var origin = g.Origin;
            var direction = g.Direction;
            bool bite = g.Contact.HasValue;
            float age = (float)(now - (g.Contact ?? g.Start));
            float stretch = g.Charging ? 0 : bite ? 1 : Mathf.Clamp01(age / Mathf.Max(.001f, g.Windup));
            float travel = g.Grabbing && g.HasHit ? g.Travel : g.ActiveTime;
            float settle = bite && !g.Pending ? Mathf.Clamp01((age - Mathf.Max(travel, g.Stop)) / g.Motion.Settle) : 0;
            if (settle >= 1) { _pose = null; return; }
            var target = g.Grabbing && !bite ? g.Pick() : null;
            if (g.Charging) Highlight(camera, target, g.Charge >= 1 ? Gold : Steel, false);
            var point = g.Grabbing && bite && g.HasHit ? g.JawPosition(now) :
                target != null ? target.Position : origin + direction * g.Length;
            float reach = Mathf.Lerp(.24f, 1, stretch * stretch) * (1 - settle * settle);
            Vector3 jaw = _walls.Clip(origin, Vector3.Lerp(origin, point, reach), .055f);
            var axis = (jaw - origin).normalized;
            if (axis.sqrMagnitude < .001f) return;
            var side = new Vector3(-axis.y, axis.x, 0);
            float radius = bite && g.Grabbing && g.Target != null && g.Target.IsAlive ? g.Target.Radius : .36f;
            float opening = bite ? (g.Grabbing && g.HasHit ? radius * .78f : .07f + settle * .3f) :
                g.Width * g.Motion.OpenWidth * .48f * (1 - .68f * Mathf.Pow(stretch, 5));
            var lift = camera.up * .4f;
            var hinge = origin + (jaw - origin) * .22f;
            var bright = g.Charge >= 1 || g.Stop > 0 && age < g.Stop ? Gold : Steel;
            for (int i = -1; i <= 1; i += 2)
            {
                Vector3 Clip(Vector3 p) => _walls.Clip(origin, p, .055f) + lift;
                var start = Clip(origin - side * (.13f * i));
                var pivot = Clip(hinge);
                var elbow = Clip(Vector3.Lerp(hinge, jaw, .72f) + side * ((opening + .1f) * i));
                var lip = Clip(jaw + side * (opening * i));
                var tooth = Clip(jaw + side * (opening * i * .72f) + axis * .12f);
                Bar(camera, start, pivot, .17f, Edge, 24);
                Bar(camera, start, pivot, .11f, Red, 25);
                Bar(camera, pivot, elbow, .12f, Edge, 24);
                Bar(camera, pivot, elbow, .072f, Steel, 25);
                Bar(camera, elbow, lip, .18f, Edge, 27);
                Bar(camera, elbow, lip, .12f, bright, 28);
                Bar(camera, lip, tooth, .11f, Red, 29);
            }
            Bar(camera, hinge + lift - axis * .055f, hinge + lift + axis * .055f, .17f, Gold, 30);
        }

        private bool DrawImpact(Impact fx, double now, Transform camera)
        {
            var grip = fx.Hit.Grip;
            var style = fx.Effect;
            float age = (float)(now - fx.Start);
            Vector3 axis = fx.Hit.Direction;
            Vector3 side = new(-axis.y, axis.x, 0);
            if (fx.Copy == null)
            {
                if (fx.Body == null || !fx.Hit.Target.IsAlive || age >= style.Duration) return false;
                if (age <= grip.Stop) age = 0;
                float t = age / style.Duration;
                float squash = style.Amount * Mathf.Cos(t * Mathf.PI * 2) * (1 - t) * (1 - t);
                float weight = axis.x * axis.x - axis.y * axis.y;
                fx.Body.localScale = Vector3.Scale(fx.Rest, new Vector3(1 + squash * weight, 1 - squash * weight, 1));
                return true;
            }
            if (grip.Cancelled) return false;
            float progress = (age - (grip.Grabbing ? grip.Travel : grip.Stop)) / style.DeathTime;
            if (progress >= 1) return false;
            float u = Mathf.Clamp01(progress);
            float fade = 1 - u * u;
            var ground = grip.Grabbing ? grip.JawPosition(now) : fx.Hit.Position;
            var center = ground + camera.up * (.5f * fx.Size + style.Height * 4 * u * (1 - u)) - camera.forward * .06f;
            fx.Copy.transform.SetPositionAndRotation(center, camera.rotation * Quaternion.AngleAxis(35 * u, Vector3.forward));
            float size = fx.Size / fx.Copy.sprite.bounds.size.y;
            float squeeze = (1 - u) * style.Amount * (axis.x * axis.x - axis.y * axis.y);
            float scale = grip.Grabbing ? fade : 1 - Mathf.Clamp01(u * 3);
            fx.Copy.transform.localScale = new Vector3(1 + squeeze, 1 - squeeze, 1) * (size * scale);
            Color tint = Color.Lerp(fx.Tint, Color.white, .65f * Mathf.Clamp01(1 - age * 12));
            tint.a *= fade;
            fx.Copy.color = tint;
            if (u <= 0 || grip.Grabbing) return true;
            for (int i = 0; i < 8; i++)
            {
                var ray = axis * (i % 2 == 0 ? 1 : -1) + side * ((i / 2 - 1.5f) * .62f);
                var flight = _walls.Limit(ground, ray * (style.Distance * (1 + .18f * (i % 3))), .09f);
                var shard = center + flight * Mathf.Sqrt(u) + camera.up * (.08f * (i % 3) * Mathf.Sin(u * Mathf.PI));
                var d = Quaternion.AngleAxis(i * 51 + u * 240, Vector3.forward) * axis * (.09f * fade);
                Bar(camera, shard - d, shard + d, (.09f + .02f * (i % 3)) * fade, i % 3 == 0 ? Gold : tint, 29);
            }
            return true;
        }

        private void End(int i)
        {
            var impact = _impacts[i];
            if (impact.Copy != null) _remove(impact.Copy.gameObject);
            if (impact.Body != null) impact.Body.localScale = impact.Rest;
            _impacts.RemoveAt(i);
        }

        internal void Clear()
        {
            _pose = _mark = null;
            while (_impacts.Count > 0) End(_impacts.Count - 1);
            foreach (var part in _parts) if (part != null) part.enabled = false;
        }
    }
}
