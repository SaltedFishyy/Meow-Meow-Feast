using System;
using System.Reflection;
using MMF.Combat;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MMF.Tests
{
    public sealed class PurifyGoalTests
    {
        [TestCase(5)]
        [TestCase(6)]
        public void CompletedFiresOnlyOncePerStation(int target)
        {
            var root = new GameObject();
            root.SetActive(false);
            try
            {
                var spawner = root.AddComponent<CustomerSpawner>();
                var goal = root.AddComponent<PurifyGoal>();
                var data = new SerializedObject(goal);
                data.FindProperty("_spawner").objectReferenceValue = spawner;
                data.ApplyModifiedPropertiesWithoutUndo();
                typeof(PurifyGoal).GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(goal, null);
                int completed = 0;
                goal.Completed += () => completed++;
                var purified = (Action)typeof(CustomerSpawner)
                    .GetField("CustomerPurified", BindingFlags.Instance | BindingFlags.NonPublic)
                    .GetValue(spawner);

                int changed = 0;
                goal.Changed += () => changed++;
                goal.StartStation(target);
                Assert.AreEqual(1, changed);
                Assert.AreEqual(target, goal.Target);
                Assert.AreEqual(0, goal.Current);
                for (int i = 1; i < goal.Target; i++)
                {
                    purified();
                    Assert.AreEqual(i, goal.Current);
                    Assert.AreEqual(0, completed);
                }
                purified();
                Assert.AreEqual(1, completed);
                purified();
                Assert.AreEqual(1, completed);

                int nextTarget = target == 5 ? 6 : 5;
                goal.StartStation(nextTarget);
                Assert.AreEqual(0, goal.Current);
                Assert.AreEqual(nextTarget, goal.Target);
                for (int i = 0; i < nextTarget; i++) purified();
                Assert.AreEqual(2, completed);
                purified();
                Assert.AreEqual(2, completed);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }
    }
}
