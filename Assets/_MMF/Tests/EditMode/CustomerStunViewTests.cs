using System.Reflection;
using MMF.Combat;
using MMF.Data;
using NUnit.Framework;
using UnityEngine;

namespace MMF.Tests
{
    public sealed class CustomerStunViewTests
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        [Test]
        public void SeatingRestoresStandingAppearanceAndOnlyOffsetsBody()
        {
            var root = new GameObject("Customer");
            var tuning = ScriptableObject.CreateInstance<VisualTuning>();
            var species = ScriptableObject.CreateInstance<SpeciesDefinition>();
            try
            {
                var customer = root.AddComponent<Customer>();
                var stun = root.AddComponent<CustomerStun>();
                var view = root.AddComponent<CustomerStunView>();
                Set(customer, "_body", root.AddComponent<Rigidbody2D>());
                Set(customer, "_collider", root.AddComponent<BoxCollider2D>());
                var body = new GameObject("Body").AddComponent<SpriteRenderer>();
                body.transform.SetParent(root.transform, false);
                var bar = new GameObject("Bar").transform;
                bar.SetParent(root.transform, false);
                var scale = new Vector3(0.83f, 1.17f, 1f);
                var position = new Vector3(0.1f, 0.2f, 0f);
                var height = new Vector3(0f, 1.27f, -3f);
                body.transform.localScale = scale;
                body.transform.localPosition = position;
                bar.localPosition = height;
                Set(species, "_color", Color.cyan);
                Set(customer, "<Species>k__BackingField", species);
                body.color = species.Color;
                Set(view, "_visual", body);
                Set(view, "_bar", bar);
                Set(view, "_visualTuning", tuning);
                typeof(CustomerStunView).GetMethod("Awake", Private).Invoke(view, null);

                var fallen = (System.Action)typeof(CustomerStun).GetField("StunnedChanged", Private).GetValue(stun);
                fallen();
                Assert.Less(body.transform.localScale.y, scale.y);
                Assert.AreNotEqual(species.Color, body.color);
                Assert.Less(bar.localPosition.y, height.y);

                typeof(Customer).GetMethod("Sit", Private).Invoke(customer, new object[] { Vector2.zero });
                Assert.AreEqual(scale, body.transform.localScale);
                Assert.AreEqual(Color.cyan, body.color);
                Assert.AreEqual(height, bar.localPosition);
                Assert.AreEqual(position + Vector3.down * 0.15f, body.transform.localPosition);

                body.color = Color.white;
                Set(tuning, "_seatedDrop", 0.3f);
                typeof(CustomerStunView).GetMethod("LateUpdate", Private).Invoke(view, null);
                Assert.AreEqual(position + Vector3.down * 0.3f, body.transform.localPosition);
                Assert.AreEqual(Color.white, body.color);
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(species);
                Object.DestroyImmediate(tuning);
            }
        }

        private static void Set(object target, string name, object value) =>
            target.GetType().GetField(name, Private).SetValue(target, value);
    }
}
