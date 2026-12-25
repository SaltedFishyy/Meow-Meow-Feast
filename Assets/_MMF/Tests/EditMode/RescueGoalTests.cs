using System;
using System.Reflection;
using MMF.Combat;
using MMF.Data;
using MMF.Run;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MMF.Tests
{
    public sealed class RescueGoalTests
    {
        [TestCase(5)]
        [TestCase(1)]
        public void CompletedFiresOnlyOnceAtTarget(int target)
        {
            var root = new GameObject();
            var tuning = ScriptableObject.CreateInstance<MissionTuning>();
            root.SetActive(false);
            try
            {
                var spawner = root.AddComponent<CustomerSpawner>();
                var goal = root.AddComponent<RescueGoal>();
                var settings = new SerializedObject(tuning);
                settings.FindProperty("_rescueGoal").intValue = target;
                settings.ApplyModifiedPropertiesWithoutUndo();
                var data = new SerializedObject(goal);
                data.FindProperty("_spawner").objectReferenceValue = spawner;
                data.FindProperty("_tuning").objectReferenceValue = tuning;
                data.ApplyModifiedPropertiesWithoutUndo();
                typeof(RescueGoal).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(goal, null);
                typeof(RescueGoal).GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(goal, null);
                int completed = 0;
                goal.Completed += () => completed++;
                var purified = (Action)typeof(CustomerSpawner)
                    .GetField("CustomerPurified", BindingFlags.Instance | BindingFlags.NonPublic)
                    .GetValue(spawner);

                int changed = 0;
                goal.Changed += () => changed++;
                Assert.AreEqual(0, completed);
                Assert.AreEqual(target, goal.Target);
                Assert.AreEqual(0, goal.Rescued);
                for (int i = 1; i < goal.Target; i++)
                {
                    purified();
                    Assert.AreEqual(i, goal.Rescued);
                    Assert.AreEqual(0, completed);
                }
                purified();
                Assert.AreEqual(1, completed);
                purified();
                Assert.AreEqual(1, completed);
                Assert.AreEqual(target, changed);
                Assert.AreEqual(target, goal.Rescued);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                UnityEngine.Object.DestroyImmediate(tuning);
            }
        }
    }
}
