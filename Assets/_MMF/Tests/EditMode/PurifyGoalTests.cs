using System;
using System.Reflection;
using MMF.Combat;
using MMF.Data;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MMF.Tests
{
    public sealed class PurifyGoalTests
    {
        [Test]
        public void CompletedFiresOnlyOnceAtTarget()
        {
            var tuning = ScriptableObject.CreateInstance<CustomerTuning>();
            var root = new GameObject();
            root.SetActive(false);
            try
            {
                var spawner = root.AddComponent<CustomerSpawner>();
                var goal = root.AddComponent<PurifyGoal>();
                var data = new SerializedObject(goal);
                data.FindProperty("_spawner").objectReferenceValue = spawner;
                data.FindProperty("_tuning").objectReferenceValue = tuning;
                data.ApplyModifiedPropertiesWithoutUndo();
                typeof(PurifyGoal).GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(goal, null);
                int completed = 0;
                goal.Completed += () => completed++;
                var purified = (Action)typeof(CustomerSpawner)
                    .GetField("CustomerPurified", BindingFlags.Instance | BindingFlags.NonPublic)
                    .GetValue(spawner);

                Assert.AreEqual(5, goal.Target);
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
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                UnityEngine.Object.DestroyImmediate(tuning);
            }
        }
    }
}
