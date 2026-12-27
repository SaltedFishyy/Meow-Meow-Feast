using MMF.Combat;
using MMF.Data;
using MMF.Player;
using NUnit.Framework;
using UnityEngine;

namespace MMF.Tests
{
    public sealed class PlayerCarryTests
    {
        [TestCase(1f, true)]
        [TestCase(0.25f, false)]
        public void NearestUsesOnlyStunnedCandidatesInRange(float range, bool inRange)
        {
            var near = new GameObject("Near");
            var far = new GameObject("Far");
            try
            {
                near.transform.position = Vector3.right * 0.5f;
                far.transform.position = Vector3.right;
                var closest = near.AddComponent<Customer>();
                var stunned = new[] { closest, far.AddComponent<Customer>() };
                Assert.AreSame(inRange ? closest : null, PlayerCarry.Nearest(Vector2.zero, range, stunned));
            }
            finally
            {
                Object.DestroyImmediate(near);
                Object.DestroyImmediate(far);
            }
        }

        [Test]
        public void ResettingShovePreservesCarryAndUpgrade()
        {
            var player = new GameObject("Player");
            var tuning = ScriptableObject.CreateInstance<CarryTuning>();
            try
            {
                var movement = player.AddComponent<PlayerMovement>();
                movement.SetUpgradeSpeedMultiplier(2f);
                movement.SetCarry(tuning);
                movement.SetSpeedMultiplier(0.5f);
                movement.SetSpeedMultiplier(1f);
                Assert.AreEqual(2f * tuning.CarrySpeed, movement.WalkMultiplier);
                movement.SetCarry(null);
                Assert.AreEqual(2f, movement.WalkMultiplier);
            }
            finally
            {
                Object.DestroyImmediate(player);
                Object.DestroyImmediate(tuning);
            }
        }
    }
}
