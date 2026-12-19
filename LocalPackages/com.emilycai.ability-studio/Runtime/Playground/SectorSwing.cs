using System;
using AbilityStudio.Runtime;
using UnityEngine;

namespace AbilityStudio.Playground
{
    /// <summary>Clock-driven pose and swept trail. Contact is stamped by the combat sampler.</summary>
    internal sealed class SectorSwing : IDisposable
    {
        private readonly SkillExecutor _executor;
        private readonly ISkillClock _clock;
        private readonly Func<string, Sprite, int, SpriteRenderer> _sprite;
        private readonly Action<UnityEngine.Object> _remove;
        private readonly Material _ink;
        private Sprite _pan, _spark, _blade;
        private SpriteRenderer _weapon, _glint;
        private LineRenderer _trail;
        private SwingStyle _style;
        private SkillReleaseSession _session;
        private double _start, _heldUntil, _full;
        private float _side = 1, _nextSide = 1;

        internal SectorSwing(SkillExecutor executor, ISkillClock clock, Material ink,
            Func<string, Sprite, int, SpriteRenderer> sprite, Action<UnityEngine.Object> remove)
        {
            _executor = executor; _clock = clock; _ink = ink;
            _sprite = sprite; _remove = remove;
            executor.SwingStarted += Begin;
        }

        internal float Side => _side;

        private void Begin(SwingStyle style, SkillReleaseSession session)
        {
            Hide();
            if (!style.HasPose || session != null && style.ChargePose == null) return;
            if (_weapon == null)
            {
                _weapon = _sprite("扇形挥击", null, 27);
                _spark = PanSprite.MakeGlint();
                _glint = _sprite("挥击蓄满高光", _spark, 28);
                _trail = _weapon.gameObject.AddComponent<LineRenderer>();
                _trail.sharedMaterial = _ink; _trail.sortingOrder = 22; _trail.useWorldSpace = true;
                _trail.positionCount = 28;
                Hide();
            }
            _style = style; _session = session;
            _start = _clock.Time; _heldUntil = 0; _full = -1;
            _side = style.Motion?.Alternate == 1 ? _nextSide : 1;
            if (session == null && style.Motion?.Alternate == 1) _nextSide = -_side;
            if (style.Motion == null) return;
            if (style.Motion.Sprite != null) _weapon.sprite = style.Motion.Sprite;
            else if (style.Motion.Shape == 1) _weapon.sprite = _blade ??= CleaverSprite.Make();
            else _weapon.sprite = _pan ??= PanSprite.Make();
        }

        internal void Stop(SwingStyle swing, float duration)
        {
            if (_style == swing) _heldUntil = Math.Max(_heldUntil, _clock.Time + duration);
        }

        internal void Draw(double now, Transform camera, bool orthographic)
        {
            var s = _style;
            if (s == null) return;
            var caster = s.Caster;
            if (caster is UnityEngine.Object obj && obj == null || caster is ISkillTarget target && !target.IsAlive ||
                _session != null && !_session.IsCharging) { Hide(); return; }

            bool held = _session != null;
            float charge = held ? _session.ChargeRatio : s.Charge;
            bool contact = s.ContactTime.HasValue;
            float combo = s.Glow(now);
            bool glowing = s.Building && combo >= 1 && s.Motion != null;
            float elapsed = contact ? Mathf.Max(0, (float)(now - Math.Max(_heldUntil, s.ContactTime.Value))) : 0;
            float settle = s.Motion?.Settle ?? 0;
            if (contact && !glowing && elapsed >= Mathf.Max(settle, s.Trail?.Duration ?? 0)) { Hide(); return; }

            var direction = s.Direction;
            if (!contact && s.TrackAim && caster is ILaunchAim pointer)
            {
                var delta = pointer.LaunchAim(s.Aim) - caster.Position;
                delta.z = 0;
                if (delta.sqrMagnitude >= .0001f) direction = delta.normalized;
            }
            float windup = held ? 0 : contact ? 1 : Mathf.Clamp01((float)(now - _start) / Mathf.Max(.001f, s.Windup));
            float recover = settle > 0 ? Mathf.Clamp01(elapsed / settle) : 0;
            float sweep = contact ? .5f + .5f * Mathf.Clamp01(recover * 2) : .5f * windup * windup;
            float pull = (s.ChargePose?.Pullback ?? 0) * charge * (1 - windup);
            float arc = held ? Mathf.Lerp(s.Angle, s.FullAngle, charge) : s.Angle;
            float reach = held ? Mathf.Lerp(s.Range, s.FullRange, charge) : s.Range;
            float angle = _side * ((.5f - sweep) * arc + pull - 7 * Mathf.Sin(recover * Mathf.PI * 2));
            var arm = Quaternion.AngleAxis(angle, Vector3.forward) * direction;
            var hand = caster.Position + camera.up * .58f;
            float extension = reach * (s.Motion?.Reach ?? 1) * Mathf.Lerp(.62f, 1, windup);
            // The sprite extends past the impact point. Fit the far rim to the wall.
            float widthScale = 1.63f * (s.Motion?.Scale ?? 1);
            float limit = _executor.Walls.Distance(caster.Position, arm);
            var face = hand + arm * Mathf.Min(extension, limit / Mathf.Max(1, widthScale));
            if (s.Motion != null)
            {
                var local = camera.InverseTransformDirection(face - hand);
                float length = new Vector2(local.x, local.y).magnitude;
                float retract = 1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01((recover - .45f) / .55f));
                if (glowing) retract = Mathf.Max(.55f, retract);
                var rotation = camera.rotation * Quaternion.AngleAxis(Mathf.Atan2(local.y, local.x) * Mathf.Rad2Deg, Vector3.forward);
                // Project the grip forward along the viewing ray to avoid cutting through the ground.
                var ray = orthographic ? -camera.forward * Vector3.Distance(camera.position, hand) : camera.position - hand;
                float depth = ray.z < -.001f ? Mathf.Clamp((length * 1.75f + hand.z) / -ray.z, 0, .28f) : 0;
                var origin = hand + ray * depth;
                float width = length * widthScale * (orthographic ? 1 : 1 - depth) * retract;
                _weapon.enabled = retract > 0;
                _weapon.transform.SetPositionAndRotation(origin + rotation * Vector3.right * (width * (_weapon.sprite.pivot.x / _weapon.sprite.rect.width - .08f)), rotation);
                _weapon.transform.localScale = Vector3.one * (width / _weapon.sprite.bounds.size.x);
                _glint.enabled = held || glowing;
                _weapon.color = !s.Building && !s.Finishing ? Color.Lerp(Color.white, new Color(1, .94f, .75f), charge)
                    : Color.Lerp(Color.white, new Color(1, .78f, .35f), combo);
                if (glowing)
                {
                    _glint.transform.SetPositionAndRotation(origin + rotation * new Vector3(.78f, -.13f, 0) * width, camera.rotation);
                    _glint.transform.localScale = Vector3.one * width * (.35f + .08f * Mathf.Sin((float)now * 14));
                    _glint.color = new Color(1, .91f, .48f);
                }
                else if (held)
                {
                    if (charge >= 1 && _full < 0) _full = now;
                    float flash = _full < 0 ? 0 : Mathf.Clamp01(1 - (float)(now - _full) / s.ChargePose.Flash);
                    var rim = origin + rotation * new Vector3(.76f, .12f, 0) * width;
                    _glint.transform.SetPositionAndRotation(rim, camera.rotation * Quaternion.AngleAxis(12, Vector3.forward));
                    _glint.transform.localScale = Vector3.one * (width * (.28f * charge + .35f * flash));
                    _glint.color = new Color(1, 1, .82f, Mathf.Clamp01(charge * .83f + flash));
                }
            }
            var trail = s.Trail;
            _trail.enabled = trail != null && !held && sweep > .02f && elapsed < trail.Duration;
            if (!_trail.enabled) return;
            var color = Color.Lerp(trail.Tint, new Color(1, .7f, .13f, 1), combo);
            color.a *= 1 - elapsed / trail.Duration;
            _trail.startColor = Color.clear; _trail.endColor = color;
            _trail.startWidth = 0; _trail.endWidth = trail.Width;
            for (int i = 0; i < _trail.positionCount; ++i)
            {
                float u = sweep * i / (_trail.positionCount - 1);
                var point = ConeGeometry.ArcPoint(caster.Position, direction, s.Range, s.Angle, _side > 0 ? u : 1 - u);
                _trail.SetPosition(i, _executor.Walls.Clip(caster.Position, point) + camera.up * .58f);
            }
        }

        private void Hide()
        {
            _style = null; _session = null;
            if (_weapon != null) _weapon.enabled = _glint.enabled = _trail.enabled = false;
        }

        internal void Clear() { Hide(); _nextSide = 1; }

        public void Dispose()
        {
            _executor.SwingStarted -= Begin;
            Clear();
            if (_blade != null) { _remove(_blade.texture); _remove(_blade); }
            if (_pan != null) { _remove(_pan.texture); _remove(_pan); }
            if (_spark != null) { _remove(_spark.texture); _remove(_spark); }
        }
    }
}
