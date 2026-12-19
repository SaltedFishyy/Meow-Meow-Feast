using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace AbilityStudio.Playground
{
    /// <summary>World-space HP loss labels. Their lifetime is independent of the victim's pooled body.</summary>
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

        internal void Draw(double now, Transform camera)
        {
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

        internal void Clear() { foreach (var label in _labels) Hide(label); }
    }
}
