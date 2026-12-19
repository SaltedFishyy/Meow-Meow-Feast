using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace AbilityStudio.Playground
{
    /// <summary>Floating combat text for actual HP loss and mouse-click cooldown feedback.</summary>
    internal sealed class DamageNumbers
    {
        private sealed class Label
        {
            internal TextMesh Face, Shadow;
            internal Vector3 Position;
            internal double Start;
            internal float Height;
            internal bool Active;
        }

        private const float Lifetime = .72f;
        private readonly List<Label> _labels = new();
        private readonly Func<string, GameObject> _child;
        private Font _font;
        private Label _cooldown;
        private double _readyAt;
        private int _tenths;

        internal DamageNumbers(Func<string, GameObject> child) => _child = child;

        private TextMesh Create(string name, int order)
        {
            if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var text = _child(name).AddComponent<TextMesh>();
            text.font = _font;
            text.fontSize = 64;
            text.fontStyle = FontStyle.Bold;
            text.anchor = TextAnchor.MiddleCenter;
            var mesh = text.GetComponent<MeshRenderer>();
            mesh.sharedMaterial = _font.material;
            mesh.sortingOrder = order;
            return text;
        }

        internal void Show(Vector3 position, float height, float lost, double now)
        {
            if (!(lost > 0)) return;
            Label slot = null;
            int nearby = 0;
            foreach (var other in _labels)
            {
                if (!other.Active || now - other.Start >= Lifetime) { slot ??= other; continue; }
                if (now - other.Start < .25 && (other.Position - position).sqrMagnitude < 1.4f) nearby++;
            }
            if (slot == null)
            {
                slot = new Label { Face = Create("扣血", 51), Shadow = Create("扣血描边", 50) };
                _labels.Add(slot);
            }
            slot.Position = position; slot.Height = height + .88f + .42f * (nearby % 4);
            slot.Start = now; slot.Active = true;
            slot.Face.text = slot.Shadow.text = "-" + lost.ToString("0.##", CultureInfo.InvariantCulture) + " HP";
            slot.Face.gameObject.SetActive(true);
            slot.Shadow.gameObject.SetActive(true);
        }

        // Reuse one countdown at the latest click, separate from the damage label pool.
        internal void ShowCooldown(Vector3 viewport, double until)
        {
            if (until <= 0)
            {
                if (_cooldown != null) Hide(_cooldown);
                return;
            }
            if (_cooldown == null)
            {
                _cooldown = new Label { Face = Create("冷却提示", 53), Shadow = Create("冷却描边", 52) };
                _cooldown.Face.color = new Color(.55f, .94f, 1);
                _cooldown.Shadow.color = new Color(.025f, .08f, .16f);
            }
            _readyAt = until;
            _cooldown.Position = viewport;
            _cooldown.Active = true;
            _cooldown.Face.gameObject.SetActive(true);
            _cooldown.Shadow.gameObject.SetActive(true);
        }

        private void DrawCooldown(double now, Camera view)
        {
            if (_cooldown == null || !_cooldown.Active) return;
            double remaining = _readyAt - now;
            if (remaining <= 0) { Hide(_cooldown); return; }
            int tenths = Mathf.Max(1, Mathf.CeilToInt((float)(remaining * 10) - .00001f));
            if (_tenths != tenths)
            {
                _tenths = tenths;
                _cooldown.Face.text = _cooldown.Shadow.text =
                    (tenths / 10f).ToString("0.0", CultureInfo.InvariantCulture) + "s";
            }

            // Reproject a fixed click so camera motion never drags it along with a target.
            var anchor = _cooldown.Position;
            float inset = Mathf.Min(.45f, .085f / Mathf.Max(.1f, view.aspect));
            anchor.x = Mathf.Clamp(anchor.x, inset, 1 - inset);
            anchor.y = Mathf.Clamp(anchor.y + (anchor.y > .92f ? -.05f : .05f), .04f, .96f);
            anchor.z = view.nearClipPlane + 1;
            var p = view.ViewportToWorldPoint(anchor);
            var camera = view.transform;
            float height = view.orthographic ? 2 * view.orthographicSize :
                2 * anchor.z * Mathf.Tan(view.fieldOfView * Mathf.Deg2Rad * .5f);
            _cooldown.Face.transform.SetPositionAndRotation(p, camera.rotation);
            _cooldown.Shadow.transform.SetPositionAndRotation(
                p + height * (.0015f * camera.right - .002f * camera.up), camera.rotation);
            _cooldown.Face.transform.localScale = _cooldown.Shadow.transform.localScale = Vector3.one * (.005f * height);
        }

        internal void Draw(double now, Camera view)
        {
            DrawCooldown(now, view);
            var camera = view.transform;
            foreach (var label in _labels)
            {
                if (!label.Active) continue;
                float t = (float)(now - label.Start) / Lifetime;
                if (t >= 1) { Hide(label); continue; }
                float alpha = Mathf.Clamp01((1 - t) * 3.5f);
                var position = label.Position + camera.up * (label.Height + t * (1.75f - t)) - camera.forward * .25f;
                float scale = .062f * (1 + .26f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t * 4)));
                label.Face.color = new Color(1, .89f, .62f, alpha);
                label.Shadow.color = new Color(.19f, .055f, .05f, alpha);
                label.Face.transform.SetPositionAndRotation(position, camera.rotation);
                label.Shadow.transform.SetPositionAndRotation(position - camera.up * .035f + camera.right * .024f, camera.rotation);
                label.Face.transform.localScale = label.Shadow.transform.localScale = Vector3.one * scale;
            }
        }

        private static void Hide(Label label)
        {
            label.Active = false;
            if (label.Face != null) label.Face.gameObject.SetActive(false);
            if (label.Shadow != null) label.Shadow.gameObject.SetActive(false);
        }

        internal void Clear()
        {
            if (_cooldown != null) Hide(_cooldown);
            foreach (var label in _labels) Hide(label);
        }
    }
}
