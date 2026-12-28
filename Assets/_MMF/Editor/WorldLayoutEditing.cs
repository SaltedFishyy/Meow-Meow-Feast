using System.Collections.Generic;
using MMF.Core;
using MMF.Data;
using UnityEditor;
using UnityEngine;

namespace MMF.Editor
{
    internal sealed class WorldLayoutEditing
    {
        private readonly WorldLayoutWindow _window;
        private int _hot;
        private int _point;
        private Vector2 _dragStart;
        private List<Vector2> _preview;
        private RegionShape _shape;
        private SceneView _owner;

        internal WorldLayoutEditing(WorldLayoutWindow window) => _window = window;

        internal static bool Project(Ray ray, out Vector2 hit)
        {
            bool success = new Plane(Vector3.forward, Vector3.zero).Raycast(ray, out float distance);
            hit = ray.GetPoint(distance);
            return success;
        }

        internal void Cancel()
        {
            if (_hot != 0 && GUIUtility.hotControl == _hot) GUIUtility.hotControl = 0;
            _hot = 0;
            _owner = null;
            _preview = null;
            _shape = null;
        }

        internal void Draw(SceneView view)
        {
            var e = Event.current;
            int id = GUIUtility.GetControlID(FocusType.Passive);
            int index = _window.Selected;
            var layout = _window.Layout;
            var controls = index < 0 ? null : _preview ?? layout.Regions[index].ControlPoints;
            var shape = index < 0 ? null : _shape ?? _window.Shapes[index];
            Vector2 center = _window.Map.center;
            bool hit = Project(HandleUtility.GUIPointToWorldRay(e.mousePosition), out var world);
            Vector2 local = world - center;
            bool navigate = e.alt || Tools.current == Tool.View || Tools.viewToolActive;
            if (e.type == EventType.Layout && !navigate) HandleUtility.AddControl(id, 0);
            if (e.type == EventType.MouseMove || e.type == EventType.KeyDown || e.type == EventType.KeyUp)
                view.Repaint();

            int point = -1, segment = -1;
            Vector2 insertion = default;
            if (controls != null && hit && !navigate && _hot == 0)
            {
                if (e.shift)
                    segment = Edge(shape, center, e.mousePosition, out insertion);
                else
                    point = Nearest(controls, center, e.mousePosition);
            }
            if (e.type == EventType.Repaint)
                Paint(center, controls, point, segment, insertion);

            if (_hot != 0)
            {
                if (_owner != view) return;
                if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape)
                {
                    Cancel();
                    e.Use();
                    SceneView.RepaintAll();
                }
                else if (GUIUtility.hotControl != _hot || e.type == EventType.Ignore)
                {
                    Cancel();
                    SceneView.RepaintAll();
                }
                else if (e.button == 0 && (e.type == EventType.MouseDrag || e.type == EventType.MouseUp))
                {
                    if (hit)
                    {
                        _preview[_point] = layout.Regions[index].ControlPoints[_point] + (local - _dragStart);
                        _shape = new RegionShape(_preview);
                    }
                    if (e.type == EventType.MouseUp)
                    {
                        if (!hit || _preview[_point].Equals(layout.Regions[index].ControlPoints[_point])) Cancel();
                        else _window.Finish(WorldLayoutEdits.SetPoints(layout, index, _preview));
                    }
                    e.Use();
                    SceneView.RepaintAll();
                }
                return;
            }

            if (navigate || e.type != EventType.MouseDown || e.button != 0 || GUIUtility.hotControl != 0) return;
            e.Use();
            if (!hit) return;
            if (segment >= 0)
            {
                int span = segment / (shape.Points.Count / controls.Count);
                _window.Finish(WorldLayoutEdits.Insert(layout, index, span, insertion));
            }
            else if (point >= 0 && e.control)
                _window.Finish(WorldLayoutEdits.DeletePoint(layout, index, point), controls.Count <= 3);
            else if (point >= 0)
            {
                _owner = view;
                GUIUtility.hotControl = _hot = id;
                _point = point;
                _dragStart = local;
                _preview = new List<Vector2>(controls);
            }
            else _window.Select(Pick(local));
        }

        private int Pick(Vector2 local)
        {
            int grass = -1;
            for (int i = 0; i < _window.Shapes.Length; i++)
            {
                if (!_window.Shapes[i].Contains(local)) continue;
                if (_window.Layout.Regions[i].Type == WorldLayout.Kind.Forest) return i;
                grass = i;
            }
            return grass;
        }

        private static int Nearest(IReadOnlyList<Vector2> controls, Vector2 center, Vector2 mouse)
        {
            float best = 9;
            int index = -1;
            for (int i = 0; i < controls.Count; i++)
            {
                float distance = Vector2.Distance(mouse, HandleUtility.WorldToGUIPoint(center + controls[i]));
                if (distance >= best) continue;
                best = distance;
                index = i;
            }
            return index;
        }

        private static int Edge(RegionShape shape, Vector2 center, Vector2 mouse, out Vector2 insertion)
        {
            insertion = default;
            float best = 8;
            int segment = -1;
            var points = shape.Points;
            for (int i = 0; i < points.Count; i++)
            {
                Vector2 a = center + points[i], b = center + points[(i + 1) % points.Count];
                Vector2 start = HandleUtility.WorldToGUIPoint(a);
                Vector2 delta = HandleUtility.WorldToGUIPoint(b) - start;
                if (delta.sqrMagnitude == 0) continue;
                Vector2 nearest = start + delta * Mathf.Clamp01(Vector2.Dot(mouse - start, delta) / delta.sqrMagnitude);
                float distance = Vector2.Distance(mouse, nearest);
                if (distance >= best || !Project(HandleUtility.GUIPointToWorldRay(nearest), out var hit)) continue;
                best = distance;
                segment = i;
                insertion = hit - center;
            }
            return segment;
        }

        private void Paint(Vector2 center, IReadOnlyList<Vector2> controls, int hover, int segment, Vector2 insertion)
        {
            bool invalid = _shape != null && !_shape.IsValid;
            for (int i = 0; i < _window.Shapes.Length; i++)
            {
                bool selected = i == _window.Selected;
                var points = (selected && _shape != null ? _shape : _window.Shapes[i]).Points;
                if (points.Count == 0) continue;
                var line = new Vector3[points.Count + 1];
                for (int j = 0; j < points.Count; j++) line[j] = center + points[j];
                line[points.Count] = line[0];
                Color color = _window.Layout.Regions[i].Type == WorldLayout.Kind.Forest
                    ? new Color(.15f, 1, .85f) : new Color(1, .9f, .25f);
                if (!selected) color *= .75f;
                else if (invalid) color = Color.red;
                using (new Handles.DrawingScope(color))
                    Handles.DrawAAPolyLine(selected ? 5 : 2, line);
            }
            if (controls == null) return;
            Handles.BeginGUI();
            if (invalid) FillInvalid(center);
            for (int i = 0; i < controls.Count; i++)
                Dot(center + controls[i], i == hover || (_hot != 0 && i == _point), invalid);
            if (segment >= 0) Dot(center + insertion, true, false);
            Handles.EndGUI();
        }

        // Even-odd scan lines also fill crossed previews, which have no usable triangles.
        private void FillInvalid(Vector2 center)
        {
            var outline = new Vector2[_shape.Points.Count];
            if (outline.Length == 0) return;
            float top = _owner.position.height, bottom = 0;
            for (int i = 0; i < outline.Length; i++)
            {
                outline[i] = HandleUtility.WorldToGUIPoint(center + _shape.Points[i]);
                top = Mathf.Min(top, outline[i].y);
                bottom = Mathf.Max(bottom, outline[i].y);
            }
            var crossings = new List<float>();
            bottom = Mathf.Min(bottom, _owner.position.height);
            for (float y = Mathf.Max(0, top); y < bottom; y += 2)
            {
                crossings.Clear();
                Vector2 a = outline[outline.Length - 1];
                foreach (var b in outline)
                {
                    if ((a.y > y) != (b.y > y))
                        crossings.Add(a.x + (y - a.y) * (b.x - a.x) / (b.y - a.y));
                    a = b;
                }
                crossings.Sort();
                for (int i = 1; i < crossings.Count; i += 2)
                    EditorGUI.DrawRect(new Rect(crossings[i - 1], y, crossings[i] - crossings[i - 1], 2),
                        new Color(1, 0, 0, .45f));
            }
        }

        private static void Dot(Vector2 world, bool highlight, bool invalid)
        {
            Vector2 p = HandleUtility.WorldToGUIPoint(world);
            float radius = highlight ? 8 : 6;
            var rect = new Rect(p.x - radius, p.y - radius, radius * 2, radius * 2);
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0,
                invalid ? Color.red : highlight ? Color.yellow : Color.white, 0, radius);
        }
    }
}
