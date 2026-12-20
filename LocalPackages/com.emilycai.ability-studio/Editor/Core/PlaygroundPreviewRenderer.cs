using System;
using System.Collections.Generic;
using AbilityStudio.Model;
using AbilityStudio.Runtime;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AbilityStudio.Editor
{
    /// <summary>Disposable offscreen presentation for the isolated editor playground.</summary>
    public sealed class PlaygroundPreviewRenderer : IDisposable
    {
        private readonly PreviewRenderUtility _preview;
        private readonly List<Material> _materials = new List<Material>();
        private readonly List<Material> _enemyColors = new();
        private readonly List<GameObject> _dummyBodies = new List<GameObject>(), _shots = new List<GameObject>();
        private readonly List<LineRenderer> _lines = new List<LineRenderer>();
        private readonly List<(Vector3[] points, double until)> _flashes = new List<(Vector3[], double)>();
        private readonly Material _blue, _orange, _cyan, _gray, _yellow, _red, _purple;
        private readonly GameObject _player;
        private readonly List<GameObject> _shadows = new();
        private readonly Material _shadow, _white;
        /// <summary>Host camera pitch and vertical FOV in degrees. The preview remains scene-independent.</summary>
        public static Func<Vector2> CameraSettings { get; set; }
        /// <summary>Opt in to the host's fixed orthographic projection for a practice asset.</summary>
        public static Func<SkillDefinition, bool> OrthographicPreview { get; set; }
        private bool _disposed;
        private readonly PlaygroundPreviewFeedback _feedback;
        /// <summary>Preview-only feedback presenter.</summary>
        public PlaygroundPreviewFeedback Feedback => _feedback;
        /// <summary>World advanced manually by the window.</summary>
        public PlaygroundSimulation Simulation { get; }
        /// <summary>Camera used for both rendering and pointer projection.</summary>
        public Camera Camera => _preview.camera;
        /// <summary>Creates only preview-scene objects and transient rendering resources.</summary>
        public PlaygroundPreviewRenderer()
        {
            _preview = new PreviewRenderUtility();
            try
            {
                Simulation = new PlaygroundSimulation(Camera.gameObject.scene);
                _feedback = new PlaygroundPreviewFeedback(Simulation, Camera);
                _blue = Material(new Color(.15f, .65f, 1)); _orange = Material(new Color(1, .4f, .12f));
                _cyan = Material(new Color(.12f, .9f, .8f)); _gray = Material(new Color(.2f, .27f, .32f));
                _yellow = Material(Color.yellow); _red = Material(new Color(.9f, .15f, .2f)); _purple = Material(new Color(.65f, .4f, 1));
                _white = Material(Color.white);
                _shadow = Material(new Color(.036f, .052f, .067f));
                var floor = Playground.PlaygroundArena.FloorRect;
                Body("Floor", PrimitiveType.Quad, new Vector3(0, 0, .04f), new Vector3(floor.width, floor.height, 1), Material(new Color(.065f, .1f, .13f)));
                for (int x = -14; x <= 14; x += 2) Body("Grid", PrimitiveType.Quad, new Vector3(x, 0, .02f), new Vector3(.025f, 22, 1), _gray);
                for (int y = -11; y <= 11; y += 2) Body("Grid", PrimitiveType.Quad, new Vector3(0, y, .02f), new Vector3(28, .025f, 1), _gray);
                _player = Body("Player", PrimitiveType.Quad, Vector3.zero, Vector3.one, _cyan);
                Camera.orthographic = false; Camera.nearClipPlane = .1f;
                SetProjection(16f / 9f);
                Camera.clearFlags = CameraClearFlags.SolidColor; Camera.backgroundColor = new Color(.025f, .04f, .06f); Camera.allowHDR = false;
                Simulation.Executor.AreaCast += (p, r) => Flash(Circle(p, r));
                Simulation.Executor.RectangleOutline += (p, d, l, w) => Flash(Rectangle(p, d, l, w));
                Simulation.Executor.ConeOutline += (p, d, r, a) => Flash(Cone(p, d, r, a));
                Simulation.Executor.Hit += (shot, target) => { if (!shot.Style.CustomView) Flash(Circle(target.Position, target.Radius + .2f)); };
            }
            catch { Dispose(); throw; }
        }
        private void SetProjection(float aspect)
        {
            Vector2 angles = CameraSettings?.Invoke() ?? new Vector2(45, 30);
            Camera.orthographic = OrthographicPreview?.Invoke(Simulation.Skill) == true;
            Camera.aspect = aspect;
            Camera.fieldOfView = angles.y;
            var rotation = Quaternion.Euler(angles.x - 90, 0, 0);
            // Fit the two near corners of the entire practice floor at every docked aspect.
            float pitch = angles.x * Mathf.Deg2Rad;
            float vertical = Mathf.Tan(angles.y * Mathf.Deg2Rad * .5f);
            float halfHeight = Mathf.Max(11.5f * Mathf.Sin(pitch), 14.5f / aspect);
            if (Camera.orthographic) Camera.orthographicSize = halfHeight;
            float distance = 11 * Mathf.Cos(pitch) + halfHeight / vertical;
            Camera.farClipPlane = distance + 40;
            Camera.transform.SetPositionAndRotation(rotation * Vector3.back * distance + _feedback.CameraOffset, rotation);
        }

        private void Stand(GameObject view, Vector3 feet, int index)
        {
            if (_shadows.Count <= index)
                _shadows.Add(Body("Contact shadow", PrimitiveType.Sphere, feet, Vector3.one, _shadow));
            var shadow = _shadows[index];
            shadow.SetActive(view.activeSelf);
            if (!view.activeSelf) return;
            shadow.transform.position = feet;
            shadow.transform.localScale = new Vector3(view.transform.localScale.x, .48f, .015f);
            if (!_feedback.IsRecoiling(view.transform)) view.transform.rotation = Camera.transform.rotation;
            view.transform.position = feet + Camera.transform.up * (view.transform.localScale.y * .5f);
        }

        private Material Material(Color color)
        {
            var shader = Shader.Find(GraphicsSettings.currentRenderPipeline == null ? "Unlit/Color" : "Universal Render Pipeline/Unlit");
            if (shader == null) throw new InvalidOperationException("Playground preview currently supports Built-in or URP rendering.");
            var material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave, color = color };
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            _materials.Add(material); return material;
        }
        private GameObject Body(string name, PrimitiveType shape, Vector3 position, Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(shape); go.name = name; go.hideFlags = HideFlags.HideAndDontSave;
            SceneManager.MoveGameObjectToScene(go, Simulation.Scene); go.transform.SetParent(Simulation.Root.transform);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.position = position; go.transform.localScale = scale; go.GetComponent<Renderer>().sharedMaterial = material; return go;
        }
        private Vector3[] Circle(Vector3 p, float radius)
        {
            var points = new Vector3[65];
            for (int i = 0; i < points.Length; i++) { float angle = i * Mathf.PI * 2 / 64; points[i] = Simulation.Executor.Walls.Clip(p, p + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * radius) + Vector3.back * .08f; }
            return points;
        }
        private Vector3[] Rectangle(Vector3 p, Vector3 d, float length, float width, float start = 0)
        {
            var points = new Vector3[RectangleGeometry.OutlineSamples + 1];
            for (int i = 0; i < points.Length; i++) points[i] = RectangleGeometry.OutlinePoint(Simulation.Executor.Walls, p, d, length, width, i, start) + Vector3.back * .08f;
            return points;
        }
        private Vector3[] Cone(Vector3 p, Vector3 d, float range, float angle)
        {
            var points = new Vector3[35]; points[0] = points[34] = p + Vector3.back * .08f;
            for (int i = 0; i <= 32; i++) points[i + 1] = Simulation.Executor.Walls.Clip(p, ConeGeometry.ArcPoint(p, d, range, angle, i / 32f)) + Vector3.back * .08f;
            return points;
        }
        private void Flash(Vector3[] points) => _flashes.Add((points, Simulation.Time + .3));
        /// <summary>Clears transient activation flashes when resetting or changing skills.</summary>
        public void ClearFlashes() { _flashes.Clear(); _feedback.Clear(); }
        private void Line(int index, Vector3[] points, Material material)
        {
            while (_lines.Count <= index)
            {
                var go = new GameObject("Skill outline") { hideFlags = HideFlags.HideAndDontSave };
                SceneManager.MoveGameObjectToScene(go, Simulation.Scene); go.transform.SetParent(Simulation.Root.transform);
                var line = go.AddComponent<LineRenderer>(); line.useWorldSpace = true; line.widthMultiplier = .065f;
                _lines.Add(line);
            }
            var item = _lines[index]; item.enabled = true; item.sharedMaterial = material;
            item.positionCount = points.Length; item.SetPositions(points);
        }
        /// <summary>Renders an offscreen texture without a Game view or Play Mode.</summary>
        public Texture Render(float width, float height)
        {
            var world = Simulation;
            SetProjection(width / height);
            Stand(_player, world.Position, 0);
            _player.GetComponent<Renderer>().sharedMaterial = world.FightingEnemies && world.Health.IsInvincible ? _white : _cyan;
            while (_dummyBodies.Count < world.Targets.Count) _dummyBodies.Add(Body("Dummy body", PrimitiveType.Quad, Vector3.zero, Vector3.one, _orange));
            for (int i = world.Targets.Count; i < _dummyBodies.Count; i++)
            {
                _dummyBodies[i].SetActive(false);
                if (i + 1 < _shadows.Count) _shadows[i + 1].SetActive(false);
            }
            for (int i = 0; i < world.Targets.Count; i++)
            {
                var target = world.Targets[i]; var body = _dummyBodies[i];
                body.SetActive(target.IsAlive);
                body.transform.localScale = new Vector3(target.Radius * 2, target.Radius * 2, 1);
                _feedback.RegisterBody(target, body.transform);
                Material tint = _orange;
                if (world.FightingEnemies)
                {
                    var enemy = world.Enemies[i];
                    if (_enemyColors.Count <= i) _enemyColors.Add(Material(enemy.Settings.Color));
                    tint = _enemyColors[i];
                    Color color = enemy.Tint;
                    tint.color = color;
                    if (tint.HasProperty("_BaseColor")) tint.SetColor("_BaseColor", color);
                }
                body.GetComponent<Renderer>().sharedMaterial = target.FlashRemaining > 0 ? _white :
                    target.IsStunned ? _yellow : world.FightingEnemies && world.Enemies[i].Warning ? tint :
                    target.IsBleeding ? _red : target.IsSlowed ? _purple : tint;
            }
            while (_shots.Count < world.Executor.Projectiles.Count) _shots.Add(Body("Projectile", PrimitiveType.Quad, Vector3.zero, Vector3.one, _cyan));
            for (int i = 0; i < _shots.Count; i++)
            {
                bool active = i < world.Executor.Projectiles.Count && !world.Executor.Projectiles[i].Style.CustomView; _shots[i].SetActive(active); if (!active) continue;
                var shot = world.Executor.Projectiles[i]; _shots[i].transform.position = shot.Position + Vector3.back * .2f;
                _shots[i].transform.localScale = Vector3.one * shot.Radius * 2;
            }
            var walls = world.Executor.Walls;
            int count = 0;
            foreach (var enemy in world.Enemies)
            {
                var action = enemy.Actions;
                if (enemy.Warning && action.WarningRadius > 0)
                    Line(count++, Circle(action.WarningCenter, action.WarningRadius), _red);
                if (enemy.Warning && action.WaveReach > 0)
                    Line(count++, Rectangle(action.WaveOrigin, action.Heading, action.WaveReach, action.WaveWidth), _red);
                if (action.Flying)
                    Line(count++, Rectangle(action.WaveFront, action.Heading, .06f, action.WaveWidth), _orange);
            }
            Line(count++, new[] { world.Position + Vector3.back * .1f, walls.Clip(world.Position, world.Position + world.Rotation * Vector3.right * 1.5f) + Vector3.back * .1f }, _cyan);
            if (world.Skill != null && !SkillValidator.HasErrors(world.Skill))
            {
                var direction = SkillPositions.Direction(world.Skill, world, world.Aim);
                var pending = world.Executor.PendingSwing(world);
                var slot = pending?.Finishing == true ? SkillKind.SpecialAttack : world.PreviewSlot;
                foreach (var attack in world.Skill.AttacksFor(slot))
                {
                    var p = SkillPositions.AttackPosition(world.Skill, attack, world, world.Aim);
                    direction = SkillPositions.AreaDirection(world.Skill, attack, world, world.Aim);
                    if (walls.Blocked(world.Position, p)) continue;
                    float clearance = 0;
                    if (attack is CircleAttack c) Line(count++, Circle(p, SkillChargeGeometry.Radius(world.Skill, c, world.ChargeRatio)), _blue);
                    else if (attack is LineThrustAttack r) Line(count++, Rectangle(p, direction, SkillChargeGeometry.Length(world.Skill, r, world.ChargeRatio), SkillChargeGeometry.Width(world.Skill, r, world.ChargeRatio)), _blue);
                    else if (attack is ConeAttack cone) Line(count++, Cone(p, direction, pending?.Range ?? SkillChargeGeometry.Range(world.Skill, cone, world.ChargeRatio), pending?.Angle ?? SkillChargeGeometry.Angle(world.Skill, cone, world.ChargeRatio)), _blue);
                    else if (attack is ProjectileAttack shot)
                    {
                        var flight = SkillChargeGeometry.Ballistics(world.Skill, shot, world.IsCharging ? world.ChargeRatio : 1);
                        clearance = flight.radius;
                        float range = Mathf.Min(flight.range, walls.Distance(p, direction, clearance));
                        if (shot.AimMode == 1) Line(count++, Rectangle(p, direction, range, clearance * 2), _blue);
                        Line(count++, new[] { p + Vector3.back * .08f, p + direction * range + Vector3.back * .08f }, _blue);
                    }
                    if (world.Skill.AreaGraph)
                        Line(count++, Circle(walls.Clip(p, pending != null && attack is ConeAttack ? p + Vector3.ClampMagnitude(world.Aim - p, pending.Range) : SkillPositions.AreaEndpoint(world.Skill, attack, world, world.Aim), clearance), .18f), _cyan);
                }
                var release = world.Skill.ReleaseFor(world.PreviewSlot);
                var endpoint = world.Skill.WeaponMode && release != null
                    ? SkillPositions.BranchEndpoint(world.Skill, release, world, world.Aim)
                    : SkillPositions.Endpoint(world.Skill, world, world.Aim);
                if (!world.Skill.AreaGraph) Line(count++, Circle(walls.Clip(world.Position, endpoint), .18f), _cyan);
                foreach (var rectangle in world.Skill.AttacksFor(world.PreviewSlot).OfType<LineThrustAttack>())
                {
                    float length = SkillChargeGeometry.Length(world.Skill, rectangle, world.ChargeRatio);
                    float tip = Mathf.Min(length, rectangle.TipLength);
                    var origin = SkillPositions.AttackPosition(world.Skill, rectangle, world, world.Aim);
                    direction = SkillPositions.AreaDirection(world.Skill, rectangle, world, world.Aim);
                    if (rectangle.Priority == 0 && tip > 0 && !walls.Blocked(world.Position, origin))
                        Line(count++, Rectangle(origin, direction, tip, SkillChargeGeometry.Width(world.Skill, rectangle, world.ChargeRatio), length - tip), _yellow);
                }
            }
            _flashes.RemoveAll(f => f.until < world.Time);
            foreach (var flash in _flashes) Line(count++, flash.points, _orange);
            for (int i = count; i < _lines.Count; i++) _lines[i].enabled = false;
            _feedback.DrawWeapons();
            for (int i = 0; i < world.Targets.Count; ++i)
            {
                var body = _dummyBodies[i];
                Stand(body, world.Targets[i].Position, i + 1);
                if (!world.FightingEnemies || !world.Enemies[i].Warning || _feedback.IsRecoiling(body.transform)) continue;
                var pose = world.Enemies[i].Actions;
                body.transform.localScale = Vector3.Scale(body.transform.localScale, new Vector3(1 - pose.Stretch, 1 + pose.Stretch, 1));
                body.transform.localRotation *= Quaternion.Euler(0, 0, pose.Turn * Mathf.Sign(pose.Heading.x));
                body.transform.position += pose.Heading * pose.Shift + Camera.transform.up * (world.Targets[i].Radius * pose.Stretch);
            }
            _preview.BeginPreview(new Rect(0, 0, width, height), GUIStyle.none);
            Texture texture;
            try { _preview.Render(true, false); }
            finally { texture = _preview.EndPreview(); }
            return texture;
        }
        /// <summary>Converts UI Toolkit top-left-origin viewport coordinates to a ground point.</summary>
        public bool GroundPoint(Vector2 local, Vector2 size, out Vector3 point)
        {
            point = default; if (size.x <= 0 || size.y <= 0) return false;
            var ray = Camera.ViewportPointToRay(new Vector3(local.x / size.x, 1 - local.y / size.y, 0));
            if (!new Plane(Vector3.forward, Vector3.zero).Raycast(ray, out float distance)) return false;
            point = ray.GetPoint(distance); return true;
        }
        /// <summary>Closes the preview scene and releases textures, materials and objects.</summary>
        public void Dispose()
        {
            if (_disposed) return; _disposed = true;
            _feedback?.Dispose(); Simulation?.Dispose(); _preview?.Cleanup();
            foreach (var material in _materials) if (material != null) Object.DestroyImmediate(material);
            _materials.Clear();
        }
    }
}

