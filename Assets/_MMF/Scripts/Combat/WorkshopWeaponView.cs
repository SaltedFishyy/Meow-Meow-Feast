using System.Collections.Generic;
using AbilityStudio.Runtime;
using AbilityStudio.Playground;
using MMF.Core;
using MMF.Data;
using UnityEngine;
namespace MMF.Combat
{
    /// <summary>Shows equipped workshop projectiles and short area outlines in the main scene.</summary>
    public sealed class WorkshopWeaponView : MonoBehaviour
    {
        private SkillExecutor _executor;
        private readonly List<(Transform root, Transform body)> _shots = new();
        private VisualTuning _visualTuning;
        private Sprite _shadowSprite;
        private readonly List<(GameObject view, float expires)> _areas = new();
        private Sprite _sprite;
        private Material _lineMaterial;
        private MeleePresentation _melee;
        private static (Transform, Sprite, Color) Appearance(ISkillTarget target)
        {
            if (target is MonsterSkillTarget monster && monster != null)
                return (monster.Body.transform, monster.Body.sprite, monster.BaseColor);
            return (null, null, Color.white);
        }
        /// <summary>Connects the executor and live projectile visuals.</summary>
        public void Bind(SkillExecutor executor, ISkillClock clock, Camera camera, VisualTuning visualTuning, Sprite shadowSprite)
        {
            _executor = executor;
            _visualTuning = visualTuning;
            _shadowSprite = shadowSprite;
            _melee = new MeleePresentation(executor, clock, camera, gameObject.scene, Appearance, false);
            Monster.Damaged += ShowLoss;
            _sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, Texture2D.whiteTexture.width, Texture2D.whiteTexture.height), Vector2.one * .5f, Texture2D.whiteTexture.width);
            _lineMaterial = new Material(Shader.Find("Sprites/Default"));
            executor.AreaCast += Circle; executor.RectangleOutline += Rectangle; executor.ConeOutline += Cone;
            executor.ResetPerformed += Clear;
        }
        private void ShowLoss(Monster monster, int lost)
        {
            if (monster.gameObject.scene == gameObject.scene && isActiveAndEnabled)
                _melee.ShowLoss(monster.transform.position, monster.Body.transform.lossyScale.y, lost);
        }
        private void LateUpdate()
        {
            if (_executor == null) return;
            _melee.Draw();
            while (_shots.Count < _executor.Projectiles.Count)
            {
                var go = new GameObject("工坊投射物"); go.transform.SetParent(transform, true);
                var body = UprightVisual.Create(go.transform, "Visual", _sprite, Color.cyan, _shadowSprite);
                _shots.Add((go.transform, body.transform));
            }
            for (int i = 0; i < _shots.Count; i++)
            {
                var (root, body) = _shots[i];
                bool active = i < _executor.Projectiles.Count && !_executor.Projectiles[i].Style.CustomView; root.gameObject.SetActive(active);
                if (!active) continue;
                var shot = _executor.Projectiles[i];
                root.position = shot.Position;
                float diameter = shot.Radius * 2f;
                Vector3 scale = transform.lossyScale;
                root.localScale = new Vector3(diameter / scale.x, diameter / scale.y, diameter / scale.z);
                // Undo the pooled root's uniform scale so height stays in world units.
                body.localPosition = Vector3.up * (diameter > 0f && _visualTuning != null
                    ? _visualTuning.BulletHeight / diameter : 0f);
            }
            for (int i = _areas.Count - 1; i >= 0; i--)
                if (Time.time >= _areas[i].expires) { Destroy(_areas[i].view); _areas.RemoveAt(i); }
        }
        private void Outline(Vector3[] points)
        {
            var go = new GameObject("工坊范围"); go.transform.SetParent(transform, true);
            var line = go.AddComponent<LineRenderer>(); line.sharedMaterial = _lineMaterial;
            line.useWorldSpace = true; line.loop = true; line.widthMultiplier = .04f;
            line.startColor = line.endColor = Color.cyan; line.sortingOrder = 20;
            line.positionCount = points.Length; line.SetPositions(points);
            _areas.Add((go, Time.time + .15f));
        }
        private void Circle(Vector3 center, float radius)
        {
            var points = new Vector3[48];
            for (int i = 0; i < points.Length; i++)
            { float angle = i * Mathf.PI * 2 / points.Length; points[i] = _executor.Walls.Clip(center, center + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * radius); }
            Outline(points);
        }
        private void Rectangle(Vector3 origin, Vector3 direction, float length, float width)
        {
            var points = new Vector3[RectangleGeometry.OutlineSamples];
            for (int i = 0; i < points.Length; i++)
                points[i] = RectangleGeometry.OutlinePoint(_executor.Walls, origin, direction, length, width, i);
            Outline(points);
        }
        private void Cone(Vector3 origin, Vector3 direction, float range, float angle)
        {
            var points = new Vector3[34]; points[0] = origin;
            for (int i = 1; i < points.Length; i++) points[i] = _executor.Walls.Clip(origin, ConeGeometry.ArcPoint(origin, direction, range, angle, (i - 1f) / (points.Length - 2)));
            Outline(points);
        }
        private void Clear()
        {
            foreach (var shot in _shots) if (shot.root != null) shot.root.gameObject.SetActive(false);
            foreach (var area in _areas) if (area.view != null) Destroy(area.view);
            _areas.Clear();
        }
        private void OnDestroy()
        {
            Monster.Damaged -= ShowLoss;
            _melee?.Dispose();
            if (_executor != null)
            { _executor.AreaCast -= Circle; _executor.RectangleOutline -= Rectangle; _executor.ConeOutline -= Cone; _executor.ResetPerformed -= Clear; }
            Clear(); if (_sprite != null) Destroy(_sprite); if (_lineMaterial != null) Destroy(_lineMaterial);
        }
    }
}
