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
            try
            {
                Assert.AreEqual(-1, queue.NextSlot);
                for (int i = 0; i < dishes.Length; i++)
                    dishes[i] = ScriptableObject.CreateInstance<ItemDefinition>();
                for (int i = 0; i < 4; i++)
                {
                    Assert.IsTrue(queue.TryAdd(dishes[i]));
                    Assert.AreSame(dishes[i], queue.DishAt(i));
                }
                Assert.IsTrue(queue.IsFull);
                Assert.IsFalse(queue.TryAdd(dishes[4]));
                Assert.AreEqual(0, queue.NextSlot);
                Assert.AreSame(dishes[0], queue.DishAt(0));
                queue.Remove(0);
                Assert.IsNull(queue.DishAt(0));
                Assert.IsFalse(queue.IsFull);
                Assert.IsTrue(queue.TryAdd(dishes[4]));
                Assert.AreSame(dishes[4], queue.DishAt(0));
                for (int i = 1; i < 4; i++)
                {
                    Assert.AreEqual(i, queue.NextSlot);
                    Assert.AreSame(dishes[i], queue.DishAt(i));
                    queue.Remove(i);
                }
                Assert.AreEqual(0, queue.NextSlot);
                queue.Remove(0);
                Assert.AreEqual(-1, queue.NextSlot);
            }
            finally
            {
                foreach (var dish in dishes) Object.DestroyImmediate(dish);
            }
        }
    }
}
