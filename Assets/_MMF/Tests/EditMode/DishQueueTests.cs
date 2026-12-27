using MMF.Data;
using MMF.Truck;
using NUnit.Framework;
using UnityEngine;

namespace MMF.Tests
{
    public sealed class DishQueueTests
    {
        [Test]
        public void RefilledFirstSlotComesLastWithoutMovingOtherDishes()
        {
            var queue = new DishQueue();
            var dishes = new ItemDefinition[5];
            var recipe = ScriptableObject.CreateInstance<DishDefinition>();
            try
            {
                Assert.AreEqual(-1, queue.Reserve(null, false));
                for (int i = 0; i < dishes.Length; i++)
                {
                    dishes[i] = ScriptableObject.CreateInstance<ItemDefinition>();
                    typeof(ItemDefinition).GetField("_dish", System.Reflection.BindingFlags.Instance |
                        System.Reflection.BindingFlags.NonPublic).SetValue(dishes[i], recipe);
                }
                for (int i = 0; i < 4; i++)
                {
                    Assert.IsTrue(queue.TryAdd(dishes[i]));
                    Assert.AreSame(dishes[i], queue.DishAt(i));
                }
                Assert.IsTrue(queue.IsFull);
                Assert.IsFalse(queue.TryAdd(dishes[4]));
                Assert.AreEqual(0, queue.Reserve(null, false));
                Assert.AreSame(dishes[0], queue.DishAt(0));
                Assert.AreEqual(1, queue.RemainingAt(0));
                Assert.AreEqual(1, queue.EatersAt(0));
                queue.Cancel(0);
                Assert.AreEqual(0, queue.Reserve(null, false));
                queue.Finish(0);
                Assert.IsNull(queue.DishAt(0));
                Assert.IsFalse(queue.IsFull);
                Assert.IsTrue(queue.TryAdd(dishes[4]));
                Assert.AreSame(dishes[4], queue.DishAt(0));
                for (int i = 1; i < 4; i++)
                {
                    Assert.AreEqual(i, queue.Reserve(null, false));
                    Assert.AreSame(dishes[i], queue.DishAt(i));
                    queue.Finish(i);
                }
                Assert.AreEqual(0, queue.Reserve(null, false));
                queue.Finish(0);
                Assert.AreEqual(-1, queue.Reserve(null, false));
            }
            finally
            {
                Object.DestroyImmediate(recipe);
                foreach (var dish in dishes) Object.DestroyImmediate(dish);
            }
        }
    }
}
