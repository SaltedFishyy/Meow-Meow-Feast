using System.Collections.Generic;
using AbilityStudio.Model;
using AbilityStudio.Runtime;
using UnityEngine;
namespace MMF.Combat
{
    /// <summary>Reusable outlines for the held weapon's current attack; shares runtime geometry.</summary>
    public sealed class WorkshopAttackPreview : MonoBehaviour
    {
        private WorkshopWeaponController _controller;
        private Material _material;
        private readonly List<LineRenderer> _lines = new();
        private int _used;
        public void Bind(WorkshopWeaponController controller)
        {
            _controller = controller;
            _material = new Material(Shader.Find("Sprites/Default"));
        }
        private void LateUpdate()
        {
            _used = 0;
            if (_controller != null && _controller.TryGetPreview(out var skill, out var aim, out var charge))
            {
                DrawArea(skill, skill.Attack, aim, charge);
                for (int i = 0; i < skill.AdditionalAttacks.Count; i++) DrawArea(skill, skill.AdditionalAttacks[i], aim, charge);
            }
            for (int i = _used; i < _lines.Count; i++) _lines[i].enabled = false;
        }
        private void DrawArea(SkillDefinition skill, AttackModule area, Vector3 aim, float charge)
        {
            if (area == null) return;
            if (skill.WeaponMode)
            {
                if (skill.IntegratedAttacks)
                { if (skill.BindingSource(area.ModuleId, BindingRules.Trigger) != SkillDefinition.CoreLayoutId || skill.BindingOutput(area.ModuleId, BindingRules.Trigger) != _controller.PreviewPort) return; }
                else
                {
                    var release = skill.BindingSource(area.ModuleId, BindingRules.Cast);
                    if (release == null || skill.BindingSource(release, BindingRules.Trigger) != SkillDefinition.CoreLayoutId || skill.BindingOutput(release, BindingRules.Trigger) != _controller.PreviewPort) return;
                }
            }
            var origin = SkillPositions.AttackPosition(skill, area, _controller, aim);
            var walls = _controller.Walls;
            if (walls.Blocked(_controller.Position, origin)) return;
            var endpoint = SkillPositions.AreaEndpoint(skill, area, _controller, aim);
            float clearance = 0;
            var direction = SkillPositions.AreaDirection(skill, area, _controller, aim);
            if (area is CircleAttack circle) Circle(origin, SkillChargeGeometry.Radius(skill, circle, charge), Color.cyan);
            else if (area is LineThrustAttack rectangle)
            {
                float length = SkillChargeGeometry.Length(skill, rectangle, charge);
                float width = SkillChargeGeometry.Width(skill, rectangle, charge);
                Rectangle(origin, direction, length, width, Color.cyan);
                float tip = Mathf.Min(length, rectangle.TipLength);
                if (rectangle.Priority == 0 && tip > 0) Rectangle(origin, direction, tip, width, Color.yellow, length - tip);
            }
            else if (area is ConeAttack cone)
            {
                var swing = _controller.PendingSwing;
                float range = swing?.Range ?? SkillChargeGeometry.Range(skill, cone, charge);
                float angle = swing?.Angle ?? SkillChargeGeometry.Angle(skill, cone, charge);
                if (swing != null) endpoint = origin + Vector3.ClampMagnitude(aim - origin, range);
                var line = Line(34, true, Color.cyan); Point(line, 0, origin);
                for (int i = 1; i < 34; i++) Point(line, i, walls.Clip(origin, ConeGeometry.ArcPoint(origin, direction, range, angle, (i - 1f) / 32)));
            }
            else if (area is ProjectileAttack shot)
            {
                var flight = SkillChargeGeometry.Ballistics(skill, shot, charge);
                clearance = flight.radius;
                float range = Mathf.Min(flight.range, walls.Distance(origin, direction, clearance));
                Rectangle(origin, direction, range, clearance * 2, Color.cyan);
                var line = Line(2, false, Color.cyan); Point(line, 0, origin); Point(line, 1, origin + direction * range);
            }
            // The endpoint marks maximum mouse-targeted cast distance, independently of shape reach.
            Circle(walls.Clip(origin, endpoint, clearance), .12f, Color.yellow);
        }
        private LineRenderer Line(int count, bool loop, Color color)
        {
            if (_used == _lines.Count)
            {
                var go = new GameObject("武器攻击预览"); go.transform.SetParent(transform, false);
                var added = go.AddComponent<LineRenderer>(); added.sharedMaterial = _material;
                added.useWorldSpace = true; added.widthMultiplier = .025f; added.sortingOrder = 19; _lines.Add(added);
            }
            var line = _lines[_used++]; line.enabled = true; line.loop = loop;
            line.startColor = line.endColor = color; line.positionCount = count; return line;
        }
        private static void Point(LineRenderer line, int index, Vector3 point) => line.SetPosition(index, point + Vector3.back * .05f);
        private void Circle(Vector3 center, float radius, Color color)
        {
            var line = Line(48, true, color);
            for (int i = 0; i < 48; i++) { float a = i * Mathf.PI * 2 / 48; Point(line, i, _controller.Walls.Clip(center, center + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * radius)); }
        }
        private void Rectangle(Vector3 origin, Vector3 direction, float length, float width, Color color, float start = 0)
        {
            var line = Line(RectangleGeometry.OutlineSamples, true, color);
            for (int i = 0; i < line.positionCount; i++)
                Point(line, i, RectangleGeometry.OutlinePoint(_controller.Walls, origin, direction, length, width, i, start));
        }
        private void OnDisable() { foreach (var line in _lines) if (line != null) line.enabled = false; }
        private void OnDestroy() { if (_material != null) Destroy(_material); }
    }
}
