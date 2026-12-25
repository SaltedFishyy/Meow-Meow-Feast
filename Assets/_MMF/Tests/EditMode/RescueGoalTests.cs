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

                var turned = (Action)typeof(CustomerSpawner)
                    .GetField("CustomerTurned", BindingFlags.Instance | BindingFlags.NonPublic)
                    .GetValue(spawner);
                goal.Failed += () => Assert.Fail("Failed after completion");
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
                for (int i = 0; i <= goal.TurnedLimit; i++) turned();
                Assert.AreEqual(0, goal.Turned);
                Assert.AreEqual(target, changed);
                Assert.AreEqual(target, goal.Rescued);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                UnityEngine.Object.DestroyImmediate(tuning);
            }
        }

        [TestCase(3)]
        [TestCase(1)]
        public void FailureFiresOnceAndLocksBothCounts(int limit)
        {
            var root = new GameObject();
            var tuning = ScriptableObject.CreateInstance<MissionTuning>();
            root.SetActive(false);
            try
            {
                var spawner = root.AddComponent<CustomerSpawner>();
                var goal = root.AddComponent<RescueGoal>();
                var settings = new SerializedObject(tuning);
                settings.FindProperty("_turnedLimit").intValue = limit;
                settings.ApplyModifiedPropertiesWithoutUndo();
                var data = new SerializedObject(goal);
                data.FindProperty("_spawner").objectReferenceValue = spawner;
                data.FindProperty("_tuning").objectReferenceValue = tuning;
                data.ApplyModifiedPropertiesWithoutUndo();
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                typeof(RescueGoal).GetMethod("Awake", flags).Invoke(goal, null);
                typeof(RescueGoal).GetMethod("OnEnable", flags).Invoke(goal, null);
                var turned = (Action)typeof(CustomerSpawner).GetField("CustomerTurned", flags).GetValue(spawner);
                var purified = (Action)typeof(CustomerSpawner).GetField("CustomerPurified", flags).GetValue(spawner);
                int failed = 0;
                int changed = 0;
                goal.Failed += () => failed++;
                goal.Changed += () => changed++;
                goal.Completed += () => Assert.Fail("Completed after failure");
                Assert.AreEqual(limit, goal.TurnedLimit);
                for (int i = 1; i <= limit; i++)
                {
                    turned();
                    Assert.AreEqual(i, goal.Turned);
                    Assert.AreEqual(i == limit ? 1 : 0, failed);
                }
                turned();
                for (int i = 0; i <= goal.Target; i++) purified();
                Assert.AreEqual(1, failed);
                Assert.AreEqual(limit, goal.Turned);
                Assert.AreEqual(0, goal.Rescued);
                Assert.AreEqual(limit, changed);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                UnityEngine.Object.DestroyImmediate(tuning);
            }
        }
    }
}
