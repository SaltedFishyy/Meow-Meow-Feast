using System;
using System.Collections.Generic;
using AbilityStudio.Runtime;
using UnityEngine;

namespace AbilityStudio.Playground
{
    /// <summary>Shared clock-driven projectile poses, flight and purely visual skewers.</summary>
    internal sealed class ProjectilePresentation : IDisposable
    {
        private sealed class Flight
        {
            internal SkillProjectile Shot;
            internal SpriteRenderer Model;
            internal LineRenderer Trail;
            internal Vector3 Contact, Origin;
            internal double Start, HoldEnd, Finish = -1;
            internal readonly List<(SpriteRenderer body, float size)> Bodies = new();
        }

        private readonly SkillExecutor _executor;
        private readonly ISkillClock _clock;
        private readonly Func<string, Sprite, int, SpriteRenderer> _sprite;
        private readonly Func<ISkillTarget, (Transform body, Sprite sprite, Color tint)> _appearance;
        private readonly Action<UnityEngine.Object> _remove;
        private readonly Material _ink;
        private readonly Sprite _square;
        private Sprite _fork;
        private SpriteRenderer _held, _shine;
        private ProjectileStyle _style;
        private SkillReleaseSession _charge;
        private double _start, _ready;
        private readonly List<Flight> _flights = new();

        internal ProjectilePresentation(SkillExecutor executor, ISkillClock clock, Material ink, Sprite square,
            Func<string, Sprite, int, SpriteRenderer> sprite, Action<UnityEngine.Object> remove,
            Func<ISkillTarget, (Transform body, Sprite sprite, Color tint)> appearance)
        {
            _executor = executor; _clock = clock; _ink = ink; _square = square;
            _sprite = sprite; _remove = remove; _appearance = appearance;
            executor.ProjectilePreparing += Prepare;
            executor.ProjectileLaunched += Launch;
            executor.Hit += Hit;
        }

        private Sprite Art(ProjectileStyle style)
        {
            if (style.Look?.Sprite != null) return style.Look.Sprite;
            if (style.Look == null) return _square;
            if (_fork == null) _fork = ForkSprite.Make();
            return _fork;
        }

        private void Prepare(ProjectileStyle style, SkillReleaseSession session)
        {
            if (session == null ? style.Look == null : style.Pose == null && style.Ready == null) return;
            _style = style; _charge = session; _start = _clock.Time; _ready = -1;
            if (_held == null)
            {
                _held = _sprite("投掷前摇", null, 26);
                _shine = _sprite("蓄力高光", _square, 27);
            }
            _held.sprite = Art(style);
        }

        private void Hide()
        {
            _style = null; _charge = null;
            if (_held != null) _held.enabled = _shine.enabled = false;
        }

        private static Quaternion Facing(Transform camera, Vector3 direction, float angle)
        {
            var local = camera.InverseTransformDirection(direction);
            return camera.rotation * Quaternion.AngleAxis(Mathf.Atan2(local.y, local.x) * Mathf.Rad2Deg + angle, Vector3.forward);
        }

        // Move the entire billboard toward the lens along the viewing ray. Its lower edge
        // would otherwise intersect the opaque practice floor when aiming up the screen.
        private static Vector3 AboveFloor(Vector3 center, Transform camera, float extent)
        {
            float depth = center.z + extent + .05f;
            if (depth <= 0) return center;
            var ray = camera.position - center;
            return ray.z < -.001f ? center + ray * Mathf.Min(.25f, depth / -ray.z) : center;
        }

        private void DrawPose(double now, Transform camera)
        {
            if (_style == null) return;
            var caster = _style.Caster;
            if (caster is UnityEngine.Object obj && obj == null || caster is ISkillTarget target && !target.IsAlive ||
                (_charge == null ? now >= _start + _style.Windup : !_charge.IsCharging)) { Hide(); return; }
            float ratio = _charge?.ChargeRatio ?? Mathf.Clamp01((float)(now - _start) / _style.Windup);
            var aim = _style.FollowAim && caster is ILaunchAim pointer ? pointer.LaunchAim(_style.Aim) : _style.Aim;
            var dir = aim - caster.Position; dir.z = 0;
            dir = dir.sqrMagnitude < .0001f ? caster.Rotation * Vector3.right : dir.normalized;
            float radius = Mathf.Lerp(_style.MinRadius, _style.Radius, ratio);
            float size = radius * 2 * (_style.Look?.Scale ?? 1);
            float pull = (_style.Pose?.Pullback ?? .4f) * ratio;
            float offset = .35f - pull;
            float halfLength = size * .5f * _held.sprite.bounds.size.x / _held.sprite.bounds.size.y;
            float front = _executor.Walls.Distance(caster.Position, dir);
            float back = _executor.Walls.Distance(caster.Position, -dir);
            float fit = Mathf.Min(1, front / Mathf.Max(.001f, halfLength + offset));
            fit = Mathf.Min(fit, back / Mathf.Max(.001f, halfLength - offset));
            size *= fit;
            var center = caster.Position + camera.up * (.64f + .12f * ratio) + dir * (offset * fit);
            var rotation = Facing(camera, dir, _style.Look?.Angle ?? 0);
            center = AboveFloor(center, camera, size * .5f * _held.sprite.bounds.size.magnitude / _held.sprite.bounds.size.y);
            _held.enabled = _charge == null || _style.Pose != null;
            _held.transform.SetPositionAndRotation(center, rotation);
            _held.transform.localScale = Vector3.one * (size / _held.sprite.bounds.size.y);
            _shine.enabled = _charge != null;
            if (_charge == null) return;
            if (ratio >= 1 && _ready < 0) _ready = now;
            float flash = _ready < 0 || _style.Ready == null ? 0 : Mathf.Clamp01(1 - (float)(now - _ready) / _style.Ready.Duration);
            float glow = (_style.Pose?.Glow ?? 0) * ratio;
            _shine.color = new Color(1, .89f, .45f, Mathf.Clamp01(glow + flash));
            _shine.transform.SetPositionAndRotation(center + rotation * Vector3.right * (size * _held.sprite.bounds.size.x / _held.sprite.bounds.size.y * .38f),
                rotation * Quaternion.AngleAxis(32, Vector3.forward));
            _shine.transform.localScale = new Vector3(.06f + flash * .12f, size * (glow + flash), 1);
        }

        private void Launch(SkillProjectile shot)
        {
            if (_style?.Caster == shot.Style.Caster) Hide();
            if (!shot.Style.CustomView) return;
            var flight = new Flight { Shot = shot, Model = _sprite("飞行投射物", Art(shot.Style), 26), Origin = shot.Position, Start = _clock.Time };
            if (shot.Style.Trail != null)
            {
                var trail = flight.Model.gameObject.AddComponent<LineRenderer>();
                trail.sharedMaterial = _ink; trail.sortingOrder = 21; trail.useWorldSpace = true;
                trail.positionCount = 2; trail.startWidth = shot.Style.Trail.Width * Mathf.Lerp(1, 1.5f, shot.Charge); trail.endWidth = 0;
                flight.Trail = trail;
            }
            _flights.Add(flight);
        }

        private void Hit(SkillProjectile shot, ISkillTarget target)
        {
            if (shot.Style.Skewer == null || target.IsAlive) return;
            foreach (var flight in _flights)
            {
                if (flight.Shot != shot) continue;
                var look = _appearance(target);
                var copy = _sprite("串烧残影", look.sprite != null ? look.sprite : _square, 24);
                copy.color = look.tint;
                float size = look.body == null ? target.Radius * 2 : look.body.lossyScale.y * copy.sprite.bounds.size.y;
                flight.Bodies.Add((copy, size));
                break;
            }
        }

        internal void Hold(SkillProjectile shot, float seconds)
        {
            foreach (var flight in _flights)
            {
                if (flight.Shot != shot) continue;
                flight.Contact = shot.Position;
                flight.HoldEnd = _clock.Time + seconds;
                break;
            }
        }

        internal void Draw(double now, Transform camera)
        {
            DrawPose(now, camera);
            for (int i = _flights.Count - 1; i >= 0; --i)
            {
                var f = _flights[i];
                var shot = f.Shot;
                var style = shot.Style;
                bool skewered = f.Bodies.Count > 0;
                if (shot.HitWall && !skewered) { End(i); continue; }
                if (shot.Finished && f.Finish < 0) f.Finish = Math.Max(now, f.HoldEnd);
                float elapsed = f.Finish < 0 ? 0 : Mathf.Max(0, (float)(now - f.Finish));
                float duration = skewered ? style.Skewer.Duration : 0;
                if (f.Finish >= 0 && now >= f.Finish && elapsed >= Mathf.Max(duration, style.Trail?.Fade ?? 0))
                { End(i); continue; }

                float t = duration > 0 ? Mathf.Clamp01(elapsed / duration) : 0;
                float alpha = shot.Finished && now >= f.HoldEnd ? (skewered ? 1 - t*t : 0) : 1;
                var dir = shot.Direction;
                var point = now < f.HoldEnd ? f.Contact : shot.Position;
                if (skewered && !shot.HitWall && t > 0)
                    point += _executor.Walls.Limit(shot.Position, dir * style.Skewer.Distance, shot.Radius) * (t * (2 - t));
                float size = shot.Radius * 2 * (style.Look?.Scale ?? 1);
                // The fork tip follows its hit disc. Keep its shaft on this side when firing away from a wall.
                float available = _executor.Walls.Distance(point, -dir) + shot.Radius;
                float scale = Mathf.Min(size / f.Model.sprite.bounds.size.y, available / f.Model.sprite.bounds.size.x);
                size = scale * f.Model.sprite.bounds.size.y;
                float length = f.Model.sprite.bounds.size.x * scale;
                float angle = style.Look == null ? 0 : style.Look.Angle + style.Look.Spin * (float)(now - f.Start);
                var rotation = Facing(camera, dir, angle);
                var axis = Facing(camera, dir, 0) * Vector3.right;
                var tip = point + camera.up * .55f + axis * shot.Radius;
                var center = AboveFloor(tip - axis * (length * .5f), camera, (length + size) * .5f);
                tip = center + axis * (length * .5f);
                f.Model.transform.SetPositionAndRotation(center, rotation);
                f.Model.transform.localScale = Vector3.one * scale;
                f.Model.color = new Color(1, 1, 1, alpha);
                if (f.Trail != null)
                {
                    var tint = style.Trail.Tint;
                    tint.a *= 1 - Mathf.Clamp01(elapsed / style.Trail.Fade);
                    f.Trail.startColor = tint; f.Trail.endColor = Color.clear;
                    f.Trail.SetPosition(0, center);
                    f.Trail.SetPosition(1, center + _executor.Walls.Limit(point, -dir * Mathf.Min((point - f.Origin).magnitude, style.Trail.Length)));
                }
                if (!skewered) continue;
                float gap = Mathf.Min(style.Skewer.Spacing, .73f * length / Mathf.Max(1, f.Bodies.Count - 1));
                for (int j = 0; j < f.Bodies.Count; ++j)
                {
                    var (body, height) = f.Bodies[j];
                    float offset = .16f * length + (f.Bodies.Count - j - 1) * gap;
                    float sign = j % 2 == 0 ? -1 : 1;
                    body.transform.SetPositionAndRotation(tip - axis * offset + camera.up * (.07f * sign),
                        camera.rotation * Quaternion.AngleAxis(16 * sign, Vector3.forward));
                    body.transform.localScale = Vector3.one * (Mathf.Min(height, size * 1.12f) / body.sprite.bounds.size.y);
                    var color = body.color; color.a = alpha; body.color = color;
                }
            }
        }

        private void End(int index)
        {
            var flight = _flights[index];
            if (flight.Model != null) _remove(flight.Model.gameObject);
            foreach (var item in flight.Bodies) if (item.body != null) _remove(item.body.gameObject);
            _flights.RemoveAt(index);
        }

        internal void Clear()
        {
            Hide();
            while (_flights.Count > 0) End(_flights.Count - 1);
        }

        public void Dispose()
        {
            _executor.ProjectilePreparing -= Prepare;
            _executor.ProjectileLaunched -= Launch;
            _executor.Hit -= Hit;
            Clear();
            if (_fork != null) { _remove(_fork.texture); _remove(_fork); }
        }
    }
}
