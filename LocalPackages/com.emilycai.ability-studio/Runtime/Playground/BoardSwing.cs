using AbilityStudio.Model;
using AbilityStudio.Runtime;
using UnityEngine;

namespace AbilityStudio.Playground
{
    /// <summary>One visual board per caster, driven by accepted attacks and hit events.</summary>
    internal sealed class BoardSwing
    {
        private readonly SpriteRenderer _view;
        private ISkillCaster _caster;
        private Vector3 _direction;
        private float _windup, _returnTime;
        private double _start, _holdUntil;
        private bool _push;

        internal BoardSwing(SpriteRenderer view)
        {
            _view = view;
            _view.enabled = false;
        }

        internal void Start(ISkillCaster caster, AttackModule area, Vector3 direction, double now)
        {
            Clear();
            if (area.Motion == 0) return;
            _caster = caster;
            _push = area.Motion == 2;
            _direction = direction.sqrMagnitude > .0001f ? direction : Vector3.down;
            _start = now;
            _windup = area.Windup;
            _holdUntil = now + _windup;
            _returnTime = Mathf.Max(.09f, area.ActiveTime + area.Recovery);
            _view.enabled = true;
        }

        internal void StopAtContact(double now, float duration)
        {
            if (_view.enabled) _holdUntil = System.Math.Max(_holdUntil, now + duration);
        }

        internal void Clear() { _view.enabled = false; _caster = null; }

        internal void Draw(double now, Transform camera, CombatWalls walls)
        {
            if (!_view.enabled) return;
            float lift = _windup > 0 ? Mathf.Clamp01((float)(now - _start) / _windup) : 1;
            float recover = Mathf.Clamp01((float)(now - _holdUntil) / _returnTime);
            if (recover >= 1) { Clear(); return; }

            float swing = lift * lift * lift;
            float rebound = Mathf.Sin(Mathf.PI * Mathf.Min(1, recover * 2));
            float retract = Mathf.SmoothStep(0, 1, recover);
            float side = _direction.x < 0 ? -1 : 1;
            float reach = _push ? .35f + 1.25f * swing : .5f + .32f * swing;
            float raise = Mathf.Sin(lift * Mathf.PI);
            float height = _push ? .7f : 1.2f * (1 - swing) + .88f * raise + .26f * rebound + .1f;
            float scale = (1 - retract) * (1 + .18f * swing);
            float distance = reach * (1 - retract);
            float extent = distance + _view.sprite.bounds.extents.magnitude * scale;
            float fit = extent > 0 ? Mathf.Min(1, walls.Distance(_caster.Position, _direction) / extent) : 1;
            Vector3 position = _caster.Position + _direction * (distance * fit) + camera.up * height;
            Quaternion rotation;
            if (_push)
            {
                // Keep the broad side readable even on a horizontal push.
                float roll = Mathf.Atan2(Vector3.Dot(_direction, camera.up), Vector3.Dot(_direction, camera.right))
                    * Mathf.Rad2Deg - 90;
                rotation = camera.rotation * Quaternion.Euler(32 * swing, 0, roll);
            }
            else
            {
                float angle = side * (62 * (1 - swing) + 18 * rebound);
                var raised = camera.rotation * Quaternion.Euler(0, 0, angle);
                rotation = Quaternion.Slerp(raised, Quaternion.identity, swing * (1 - rebound * .3f));
            }
            _view.transform.SetPositionAndRotation(position + Vector3.back * .06f, rotation);
            _view.transform.localScale = Vector3.one * (scale * fit);
        }
    }
}
