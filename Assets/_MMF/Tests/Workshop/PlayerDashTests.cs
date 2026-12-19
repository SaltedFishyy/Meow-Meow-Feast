using System.Linq;
using System.Reflection;
using AbilityStudio.Editor;
using AbilityStudio.Model;
using AbilityStudio.Runtime;
using MMF.Combat;
using MMF.Data;
using MMF.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MMF.Tests.Workshop
{
    public sealed class PlayerDashTests
    {
        [Test]
        public void SpaceIsBoundToDashInTheImportedGameplayMap()
        {
            var controls = AssetDatabase.LoadMainAssetAtPath("Assets/_MMF/Input/MMFControls.inputactions");
            using var asset = new SerializedObject(controls);
            var maps = asset.FindProperty("m_ActionMaps");
            var gameplay = Enumerable.Range(0, maps.arraySize).Select(maps.GetArrayElementAtIndex)
                .Single(map => map.FindPropertyRelative("m_Name").stringValue == "Gameplay");
            var bindings = gameplay.FindPropertyRelative("m_Bindings");
            var space = Enumerable.Range(0, bindings.arraySize).Select(bindings.GetArrayElementAtIndex)
                .Single(binding => binding.FindPropertyRelative("m_Path").stringValue == "<Keyboard>/space");
            Assert.That(space.FindPropertyRelative("m_Action").stringValue, Is.EqualTo("Dash"));
        }

        [TestCase(.02f)]
        [TestCase(.033f)]
        [TestCase(.3f)]
        public void DashUsesLastDiagonalAndStopsAtDistanceWithoutOvershoot(float dt)
        {
            var dash = new DashMotion();
            var diagonal = new Vector2(1, -1);
            dash.Remember(diagonal);
            dash.Remember(Vector2.zero);
            Assert.That(dash.TryStart(Vector2.zero, 10, 3, .15f, 1), Is.True);
            dash.Remember(Vector2.left);
            Assert.That(dash.TryStart(Vector2.up, 10.01, 3, .15f, 0), Is.False);
            var move = Vector2.zero;
            for (int i = 0; i < 20; i++) move += dash.Step(dt, 3, .15f);
            Assert.That(Vector2.Distance(move, diagonal.normalized * 3), Is.LessThan(.0001f));
            Assert.That(dash.Active, Is.False);
            Assert.That(dash.TryStart(Vector2.up, 10.99, 3, .15f, 1), Is.False);
            Assert.That(dash.TryStart(Vector2.up, 11, 3, .15f, 1), Is.True);
            Assert.That(dash.Step(.15f, 3, .15f), Is.EqualTo(Vector2.up * 3));
        }

        [Test]
        public void TenPhysicsStepsDoNotLeaveAnExtraInvincibleFrame()
        {
            var dash = new DashMotion();
            dash.TryStart(Vector2.zero, 0, 3, .2f, 1);
            var moved = Vector2.zero;
            for (int i = 0; i < 10; i++) moved += dash.Step(.02f, 3, .2f);
            Assert.That(dash.Active, Is.False);
            Assert.That(Vector2.Distance(moved, Vector2.down * 3), Is.LessThan(.0001f));
        }

        [Test]
        public void DashReadsLiveDistanceDurationAndCooldown()
        {
            var dash = new DashMotion();
            Assert.That(dash.TryStart(Vector2.right, 0, 3, .15f, 1), Is.True);
            Assert.That(dash.Step(.05f, 3, .15f).x, Is.EqualTo(1).Within(.001f));
            Assert.That(dash.Step(.1f, 5, .25f).x, Is.EqualTo(2).Within(.001f));
            Assert.That(dash.Step(.1f, 5, .25f).x, Is.EqualTo(2).Within(.001f));
            Assert.That(dash.TryStart(Vector2.left, .5, 5, .25f, .4f), Is.True);
            dash.Stop();
            Assert.That(dash.TryStart(Vector2.left, .6, 5, .25f, .4f), Is.False);
        }

        [Test]
        public void PreviewCrossesDummiesWithoutCancellingChargeAndStopsAtWalls()
        {
            var previous = PlaygroundSimulation.DashSettings;
            using var world = new PlaygroundSimulation();
            try
            {
                PlaygroundSimulation.DashSettings = () => (3f, .15f, 1f);
                world.Bind(AssetDatabase.LoadAssetAtPath<SkillDefinition>("Assets/_MMF/Data/Weapons/Demo_Tongs.asset"));
                world.SetAim(world.Position + Vector3.up * 6);
                var start = world.Position;
                var dummy = world.AddDummy(start + Vector3.right);
                float hp = world.Health.CurrentHp;
                Assert.That(world.Press(SkillKind.SpecialAttack), Is.EqualTo(CastResult.Charging));
                Assert.That(world.TryDash(Vector2.right), Is.True);
                world.Tick(.08f);
                world.Health.ApplyDamage(1, null);
                Assert.That(world.Health.CurrentHp, Is.EqualTo(hp));
                Assert.That(world.Position.x, Is.GreaterThan(dummy.Position.x));
                world.Tick(.08f);
                Assert.That(world.Position.x, Is.EqualTo(3).Within(.001f));
                Assert.That(world.IsCharging && world.ChargeRatio > 0, Is.True);
                world.Health.ApplyDamage(1, null);
                Assert.That(world.Health.CurrentHp, Is.EqualTo(hp - 1));
                Assert.That(world.TryDash(Vector2.right), Is.False);
                world.Reset();
                world.Executor.Walls.Solids = new[] { new Rect(2, start.y - 1, .01f, 2) };
                Assert.That(world.TryDash(Vector2.right), Is.True);
                world.Tick(.1f);
                Assert.That(world.Position.x, Is.EqualTo(2 - world.Radius).Within(.001f));
                Assert.That(world.Health.IsInvincible, Is.False);
                world.Tick(.1f);
                Assert.That(world.Position.x, Is.EqualTo(2 - world.Radius).Within(.001f));
            }
            finally { PlaygroundSimulation.DashSettings = previous; }
        }

        [Test]
        public void PreviewUsesPlayerTuningAndDoesNotInterruptHeldAttacks()
        {
            using var world = new PlaygroundSimulation();
            var tuning = AssetDatabase.LoadAssetAtPath<PlayerTuning>("Assets/_MMF/Data/Tuning/PlayerTuning.asset");
            Assert.That(PlaygroundSimulation.DashSettings(), Is.EqualTo((tuning.DashDistance, tuning.DashDuration, tuning.DashCooldown)));
            world.Bind(AssetDatabase.LoadAssetAtPath<SkillDefinition>("Assets/_MMF/Data/Weapons/Demo_Knife.asset"));
            world.SetAim(Vector3.right);
            world.Press(SkillKind.NormalAttack);
            world.Tick(.02f, Vector2.left);
            world.TryDash(Vector2.zero);
            world.Tick(.03f);
            Assert.That(world.Position.x, Is.LessThan(0));
            Assert.That(world.Repeating, Is.True);
            world.Reset();
            Assert.That(world.Health.IsInvincible || world.Repeating, Is.False);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void PrototypeDashIgnoresMonstersButHonorsSolidsAndReleasesImmunity(bool withWall)
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/_MMF/Scenes/Prototype.unity");
            var defaults = ScriptableObject.CreateInstance<PlayerTuning>();
            Monster monster = null;
            PlayerHitReaction reaction = null;
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            void Run(Component component, string method, params object[] args) =>
                component.GetType().GetMethod(method, flags).Invoke(component, args);
            try
            {
                var roots = scene.GetRootGameObjects();
                var movement = roots.SelectMany(go => go.GetComponentsInChildren<PlayerMovement>(true)).Single();
                using (var serialized = new SerializedObject(movement))
                {
                    var field = serialized.FindProperty("_tuning");
                    Assert.That(field.objectReferenceValue, Is.SameAs(AssetDatabase.LoadAssetAtPath<PlayerTuning>("Assets/_MMF/Data/Tuning/PlayerTuning.asset")));
                    field.objectReferenceValue = defaults;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }
                var health = movement.GetComponent<PlayerHealth>();
                var body = movement.GetComponent<Rigidbody2D>();
                var player = movement.GetComponent<Collider2D>();
                reaction = movement.GetComponent<PlayerHitReaction>();
                monster = roots.SelectMany(go => go.GetComponentsInChildren<Monster>(true))
                    .First(m => m.name.StartsWith("Cursed Dumpling", System.StringComparison.Ordinal));
                monster.gameObject.SetActive(true);
                Run(monster, "Awake"); Run(monster, "OnEnable");
                Run(movement, "Awake"); Run(health, "Awake"); Run(health, "OnEnable");
                Run(reaction, "Awake"); Run(reaction, "OnEnable");
                var origin = new Vector2(70, 70);
                movement.transform.position = origin;
                body.position = origin;
                monster.transform.position = origin + Vector2.right * 1.2f;
                monster.GetComponent<Rigidbody2D>().position = monster.transform.position;
                if (withWall)
                {
                    var wall = new GameObject("Dash test wall");
                    SceneManager.MoveGameObjectToScene(wall, scene);
                    wall.transform.position = origin + Vector2.right * 2.9f;
                    wall.AddComponent<BoxCollider2D>().size = new Vector2(.1f, 5);
                }
                Physics2D.SyncTransforms();
                movement.SetBlocked(true);
                Assert.That(movement.TryDash(Vector2.right), Is.False);
                movement.SetBlocked(false);
                Run(movement, "SetHitReactionControl", true);
                Assert.That(movement.TryDash(Vector2.right), Is.False);
                Run(movement, "SetHitReactionControl", false);
                Assert.That(movement.TryDash(Vector2.right), Is.True);
                int initial = health.Current;
                health.TakeHit(1, Vector2.left);
                Assert.That(health.Current, Is.EqualTo(initial));
                Run(reaction, "FixedUpdate");
                var enemy = monster.GetComponent<Collider2D>();
                Assert.That(Physics2D.GetIgnoreCollision(player, enemy), Is.True);
                for (int i = 0; i < 12; i++)
                {
                    Run(movement, "FixedUpdate");
                    body.position += body.linearVelocity * Time.fixedDeltaTime;
                }
                Run(reaction, "FixedUpdate");
                Assert.That(health.IsInvincible || movement.IsDashing, Is.False);
                Assert.That(Physics2D.GetIgnoreCollision(player, enemy), Is.False);
                Assert.That(body.linearVelocity, Is.EqualTo(Vector2.zero));
                Assert.That(body.position.x - origin.x, Is.EqualTo(withWall ? 2.35f : 3f).Within(.02f));
            }
            finally
            {
                if (reaction != null) Run(reaction, "OnDisable");
                if (monster != null) Run(monster, "OnDisable");
                EditorSceneManager.ClosePreviewScene(scene);
                Object.DestroyImmediate(defaults);
            }
        }
    }
}
