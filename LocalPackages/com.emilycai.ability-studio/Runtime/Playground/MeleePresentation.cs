using System;
using System.Collections.Generic;
using AbilityStudio.Model;
using AbilityStudio.Runtime;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AbilityStudio.Playground
{
    /// <summary>Shared local presentation. No simulation transforms or clock values are written here.</summary>
    public sealed class MeleePresentation : IDisposable
    {
        private readonly SkillExecutor _executor;
        private readonly ISkillClock _clock;
        private readonly Camera _camera;
        private readonly GameObject _root;
        private readonly Func<ISkillTarget, (Transform body, Sprite sprite, Color tint)> _appearance;
        private readonly List<(Transform body, Vector3 rest, double start, SquashFeedback effect)> _poses = new();
        private readonly List<(SpriteRenderer copy, SpriteRenderer shadow, double start, HitFeedbackRequest hit, float size)> _flights = new();
        private readonly List<(LineRenderer line, double start, HitFeedbackRequest hit)> _waves = new();
        private readonly Sprite _board, _shadow, _square;
        private readonly Material _ink;
        private readonly BoardSwing _swing;
        private readonly SectorSwing _sector;
        private readonly BladeCuts _cuts;
        private readonly DamageNumbers _numbers;
        private readonly GripPresentation _jaws;
        private readonly ProjectilePresentation _projectiles;
        private readonly bool _editor;

        /// <summary>Creates a private rendering root in the supplied game or preview scene.</summary>
        public MeleePresentation(SkillExecutor executor, ISkillClock clock, Camera camera, Scene scene,
            Func<ISkillTarget, (Transform body, Sprite sprite, Color tint)> appearance, bool editor)
        {
            _executor = executor; _clock = clock; _camera = camera; _appearance = appearance; _editor = editor;
            _root = new GameObject("近战表现") { hideFlags = HideFlags.HideAndDontSave };
            SceneManager.MoveGameObjectToScene(_root, scene);
            _board = BoardSprites.Make(false);
            _shadow = BoardSprites.Make(true);
            var texture = Texture2D.whiteTexture;
            _square = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), Vector2.one * .5f, texture.width);
            _square.hideFlags = HideFlags.HideAndDontSave;
            _ink = new Material(Shader.Find("Sprites/Default")) { hideFlags = HideFlags.HideAndDontSave };
            _swing = new BoardSwing(SpriteView("砧板", _board, 24));
            _cuts = new BladeCuts(SpriteView, Remove, _square, executor.Walls, Child, _ink);
            _numbers = new DamageNumbers(Child);
            _jaws = new GripPresentation(executor.Walls, SpriteView, Remove, _square);
            executor.CooldownHint += ShowCooldown;
            executor.GripStarted += _jaws.Begin;
            _sector = new SectorSwing(executor, clock, _ink, SpriteView, Remove);
            _projectiles = new ProjectilePresentation(executor, clock, _ink, _square, SpriteView, Remove, appearance);
            executor.AttackStarted += Begin;
            executor.FeedbackRequested += Present;
            executor.ResetPerformed += Clear;
        }

        private void Begin(ISkillCaster caster, AttackModule area, Vector3 direction) =>
            _swing.Start(caster, area, direction, _clock.Time);

        /// <summary>Show actual health loss at the pre-despawn position.</summary>
        public void ShowLoss(Vector3 position, float height, float lost) =>
            _numbers.Show(position, height, lost, _clock.Time);

        private void ShowCooldown(Vector3 point, double until)
        {
            if (_camera != null && _root != null)
                _numbers.ShowCooldown(_camera.WorldToViewportPoint(point), until);
        }

        private GameObject Child(string name)
        {
            var go = new GameObject(name) { hideFlags = HideFlags.HideAndDontSave };
            SceneManager.MoveGameObjectToScene(go, _root.scene);
            go.transform.SetParent(_root.transform, false);
            return go;
        }

        private SpriteRenderer SpriteView(string name, Sprite sprite, int order)
        {
            var view = Child(name).AddComponent<SpriteRenderer>();
            view.sprite = sprite; view.sortingOrder = order;
            return view;
        }

        private void Present(HitFeedbackRequest hit)
        {
            if (_camera == null || _root == null) return;
            switch (hit.Effect)
            {
                case HitStopFeedback stop:
                    if (hit.Projectile != null) _projectiles.Hold(hit.Projectile, stop.Duration);
                    else if (hit.Swing != null) _sector.Stop(hit.Swing, stop.Duration);
                    else _swing.StopAtContact(_clock.Time, stop.Duration);
                    break;
                case PinchFeedback _ when hit.Grip != null:
                    _jaws.Show(hit, _clock.Time, _appearance(hit.Target));
                    break;
                case CutFeedback _:
                case SliceFeedback _:
                    var victim = _appearance(hit.Target);
                    float height = victim.body == null ? hit.Target.Radius * 2 : victim.body.lossyScale.y;
                    _cuts.Show(hit, _camera == null ? null : _camera.transform, _clock.Time, victim.sprite, victim.tint, height, _sector.Side);
                    break;
                case LaunchFeedback _:
                    var look = _appearance(hit.Target);
                    var copy = SpriteView("致死击飞", look.sprite != null ? look.sprite : _square, 23);
                    copy.color = look.tint;
                    float size = look.body == null ? hit.Target.Radius * 2 : look.body.lossyScale.y;
                    _flights.Add((copy, SpriteView("落影", _shadow, 1), _clock.Time, hit, size));
                    break;
                case SquashFeedback squash when hit.Target.IsAlive:
                    var body = _appearance(hit.Target).body;
                    if (body == null) break;
                    for (int i = _poses.Count - 1; i >= 0; i--)
                        if (_poses[i].body == body) Restore(i);
                    _poses.Add((body, body.localScale, _clock.Time, squash));
                    break;
                case ImpactFeedback _:
                    var line = Child("冲击").AddComponent<LineRenderer>();
                    line.sharedMaterial = _ink; line.sortingOrder = 18; line.useWorldSpace = true;
                    line.loop = hit.Radius > 0;
                    line.positionCount = hit.Swing != null ? 32 : line.loop ? 48 : 5;
                    _waves.Add((line, _clock.Time, hit));
                    break;
            }
        }

        /// <summary>Draws against the same clock as attack sampling, even during editor pause.</summary>
        public void Draw()
        {
            if (_camera == null || _root == null) return;
            double now = _clock.Time;
            var camera = _camera.transform;
            _swing.Draw(now, camera, _executor.Walls);
            _sector.Draw(now, camera, _camera.orthographic);
            _cuts.Draw(now, camera);
            _jaws.Draw(now, camera);
            _numbers.Draw(now, _camera);
            _projectiles.Draw(now, camera);
            for (int i = _poses.Count - 1; i >= 0; --i)
            {
                var pose = _poses[i];
                float t = (float)(now - pose.start) / pose.effect.Duration;
                if (t >= 1 || pose.body == null || !pose.body.gameObject.activeInHierarchy) { Restore(i); continue; }
                float squash = pose.effect.Amount * (1-t) * (1-t) * Mathf.Cos(t * Mathf.PI * 2);
                pose.body.localScale = Vector3.Scale(pose.rest, new Vector3(1+squash, 1-squash, 1));
            }
            for (int i = _flights.Count - 1; i >= 0; --i)
            {
                var flight = _flights[i];
                var effect = (LaunchFeedback)flight.hit.Effect;
                float elapsed = (float)(now - flight.start);
                float bounceTime = effect.BounceHeight > 0 ? effect.BounceDuration : 0;
                if (elapsed >= effect.Duration + bounceTime) { EndFlight(i); continue; }
                float t = Mathf.Clamp01(elapsed / effect.Duration);
                float bounce = bounceTime > 0 ? Mathf.Clamp01((elapsed - effect.Duration) / bounceTime) : 0;
                var hit = flight.hit;
                var ground = hit.Position + hit.Knockback * t;
                float arc = 4 * t * (1-t);
                float height = effect.Height * arc + effect.BounceHeight * 4 * bounce * (1 - bounce);
                float size = flight.size;
                float fade = Mathf.Clamp01((1 - (bounceTime > 0 ? bounce : t)) * 4);
                var spin = Quaternion.AngleAxis((hit.Knockback.x < 0 ? 1 : -1) * effect.SpinDegrees * t, Vector3.forward);
                flight.copy.transform.SetPositionAndRotation(ground + camera.up * (size * .5f + height), camera.rotation * spin);
                flight.copy.transform.localScale = Vector3.one * (size * fade / flight.copy.sprite.bounds.size.y);
                flight.shadow.transform.position = ground + Vector3.back * .02f;
                float footprint = size * (1 - .45f * arc) * fade;
                flight.shadow.transform.localScale = new Vector3(footprint, footprint * .65f, 1);
            }
            for (int i = _waves.Count - 1; i >= 0; --i)
            {
                var wave = _waves[i];
                float t = (float)(now - wave.start) / ((ImpactFeedback)wave.hit.Effect).Duration;
                if (t >= 1) { Remove(wave.line.gameObject); _waves.RemoveAt(i); continue; }
                DrawWave(wave.line, wave.hit, t);
            }
        }

        private void DrawWave(LineRenderer line, HitFeedbackRequest hit, float t)
        {
            line.startColor = line.endColor = new Color(1, .84f, .43f, 1-t);
            line.widthMultiplier = .12f * (1-t);
            var center = (line.loop ? hit.Origin : hit.Position) + Vector3.back * .08f;
            if (hit.Projectile != null)
            {
                var side = Vector3.Cross(Vector3.forward, hit.Direction);
                var point = center + hit.Direction * (hit.Projectile.Radius + .4f * t);
                float spread = .12f + .32f * t;
                for (int i = -2; i <= 2; i++)
                    line.SetPosition(i + 2, _executor.Walls.Clip(center, point + side * (spread * i * .5f) - hit.Direction * (spread * (i % 2 == 0 ? 1 : 0))));
            }
            else if (hit.Swing != null)
            {
                var swing = hit.Swing;
                float range = swing.Range * (.74f + .26f * (1 - (1-t)*(1-t)));
                for (int i = 0; i < line.positionCount; i++)
                    line.SetPosition(i, _executor.Walls.Clip(hit.Origin, ConeGeometry.ArcPoint(hit.Origin, hit.Direction,
                        range, swing.Angle, i / (line.positionCount - 1f))) + Vector3.back * .08f);
            }
            else if (line.loop)
            {
                float radius = hit.Radius * (1 - .7f * (1-t) * (1-t));
                for (int i = 0; i < line.positionCount; ++i)
                {
                    float a = 2 * Mathf.PI * i / line.positionCount;
                    line.SetPosition(i, _executor.Walls.Clip(center, center + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * radius));
                }
            }
            else
            {
                var side = Vector3.Cross(Vector3.forward, hit.Direction);
                for (int i = -2; i <= 2; ++i)
                    line.SetPosition(i+2, _executor.Walls.Clip(center, center + side * (.42f * i) + hit.Direction * (t - .12f * i*i)));
            }
        }

        private void EndFlight(int i)
        {
            Remove(_flights[i].copy.gameObject); Remove(_flights[i].shadow.gameObject);
            _flights.RemoveAt(i);
        }

        private void Restore(int i)
        {
            var pose = _poses[i];
            if (pose.body != null) pose.body.localScale = pose.rest;
            _poses.RemoveAt(i);
        }

        private void Remove(Object obj)
        {
            if (obj == null) return;
            if (_editor) Object.DestroyImmediate(obj); else Object.Destroy(obj);
        }

        private void Clear()
        {
            _sector.Clear();
            _cuts.Clear();
            _jaws.Clear();
            _numbers.Clear();
            _projectiles.Clear();
            while (_poses.Count > 0) Restore(_poses.Count-1);
            if (_root != null)
            {
                _swing.Clear();
                while (_flights.Count > 0) EndFlight(_flights.Count-1);
                foreach (var wave in _waves) Remove(wave.line.gameObject);
            }
            _waves.Clear(); _flights.Clear();
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            _executor.CooldownHint -= ShowCooldown;
            _executor.GripStarted -= _jaws.Begin;
            _executor.AttackStarted -= Begin;
            _executor.FeedbackRequested -= Present;
            _executor.ResetPerformed -= Clear;
            Clear();
            _sector.Dispose();
            _projectiles.Dispose();
            Remove(_root); Remove(_ink); Remove(_square);
            Remove(_board.texture); Remove(_board); Remove(_shadow.texture); Remove(_shadow);
        }
    }
}
