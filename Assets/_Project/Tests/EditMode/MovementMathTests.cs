using BulletCrypt.Core;
using NUnit.Framework;

namespace BulletCrypt.Tests.EditMode
{
    public class MovementMathTests
    {
        [Test]
        public void StepVelocity_FromRest_AcceleratesTowardDesired()
        {
            // acceleration 20 * dt 0.1 = max step 2 toward (10, 0)
            Float2 v = MovementMath.StepVelocity(Float2.Zero, new Float2(10f, 0f), 20f, 30f, 0.1f);
            TestHelpers.AssertFloat2(new Float2(2f, 0f), v);
        }

        [Test]
        public void StepVelocity_NeverOvershootsDesired()
        {
            Float2 v = MovementMath.StepVelocity(new Float2(9f, 0f), new Float2(10f, 0f), 100f, 100f, 1f);
            TestHelpers.AssertFloat2(new Float2(10f, 0f), v);

            Float2 diagonal = MovementMath.StepVelocity(new Float2(2.9f, 3.9f), new Float2(3f, 4f), 100f, 100f, 1f);
            TestHelpers.AssertFloat2(new Float2(3f, 4f), diagonal);
        }

        [Test]
        public void StepVelocity_Stopping_UsesDecelerationNotAcceleration()
        {
            // desired zero -> deceleration 30 * 0.1 = step 3, even though acceleration is 100
            Float2 v = MovementMath.StepVelocity(new Float2(10f, 0f), Float2.Zero, 100f, 30f, 0.1f);
            TestHelpers.AssertFloat2(new Float2(7f, 0f), v);
        }

        [Test]
        public void StepVelocity_SlowingToSmallerMagnitude_UsesDeceleration()
        {
            Float2 v = MovementMath.StepVelocity(new Float2(10f, 0f), new Float2(4f, 0f), 100f, 30f, 0.1f);
            TestHelpers.AssertFloat2(new Float2(7f, 0f), v);
        }

        [Test]
        public void StepVelocity_SpeedingUp_UsesAccelerationNotDeceleration()
        {
            Float2 v = MovementMath.StepVelocity(new Float2(4f, 0f), new Float2(10f, 0f), 20f, 100f, 0.1f);
            TestHelpers.AssertFloat2(new Float2(6f, 0f), v);
        }

        [Test]
        public void StepVelocity_ReversingDirection_UsesAcceleration()
        {
            // Direction change over 90 degrees -> acceleration 50 * 0.1 = step 5 along (-20, 0)
            Float2 v = MovementMath.StepVelocity(new Float2(10f, 0f), new Float2(-10f, 0f), 50f, 10f, 0.1f);
            TestHelpers.AssertFloat2(new Float2(5f, 0f), v);
        }

        [Test]
        public void StepVelocity_PerpendicularTurnAtEqualMagnitude_UsesAcceleration()
        {
            // Dot == 0 and |desired| == |current|: turning uses acceleration
            // 50 * 0.1 = step 5 along delta (-10, 10), i.e. 5/sqrt(2) per axis.
            // Deceleration (10) would only step 1.
            Float2 v = MovementMath.StepVelocity(new Float2(10f, 0f), new Float2(0f, 10f), 50f, 10f, 0.1f);
            TestHelpers.AssertFloat2(new Float2(6.464466f, 3.535534f), v);
        }

        [Test]
        public void StepVelocity_ReversalToSmallerMagnitude_UsesAcceleration()
        {
            // Reversing to a smaller magnitude is still acceleration work:
            // step 50 * 0.1 = 5 toward (-4, 0), not deceleration's step 1.
            Float2 v = MovementMath.StepVelocity(new Float2(10f, 0f), new Float2(-4f, 0f), 50f, 10f, 0.1f);
            TestHelpers.AssertFloat2(new Float2(5f, 0f), v);
        }

        [Test]
        public void StepVelocity_DiagonalStepLengthIsLimited()
        {
            // desired (3, 4) has length 5; step 10 * 0.1 = 1 along (0.6, 0.8)
            Float2 v = MovementMath.StepVelocity(Float2.Zero, new Float2(3f, 4f), 10f, 10f, 0.1f);
            TestHelpers.AssertFloat2(new Float2(0.6f, 0.8f), v);
            Assert.AreEqual(1f, v.Length, TestHelpers.Tol);
        }

        [Test]
        public void StepVelocity_NonPositiveDt_ReturnsCurrent()
        {
            var current = new Float2(3f, -2f);
            TestHelpers.AssertFloat2(current, MovementMath.StepVelocity(current, new Float2(10f, 0f), 20f, 30f, 0f));
            TestHelpers.AssertFloat2(current, MovementMath.StepVelocity(current, new Float2(10f, 0f), 20f, 30f, -0.5f));
            TestHelpers.AssertFloat2(current, MovementMath.StepVelocity(current, new Float2(10f, 0f), 20f, 30f, float.NaN));
        }

        [Test]
        public void StepVelocity_AlreadyAtDesired_StaysThere()
        {
            var desired = new Float2(3f, 4f);
            TestHelpers.AssertFloat2(desired, MovementMath.StepVelocity(desired, desired, 20f, 30f, 0.1f));
        }

        [Test]
        public void StepVelocity_RepeatedSteps_ConvergeExactlyToDesired()
        {
            Float2 v = Float2.Zero;
            var desired = new Float2(6f, 0f);
            for (int i = 0; i < 100; i++)
                v = MovementMath.StepVelocity(v, desired, 20f, 30f, 1f / 60f);
            TestHelpers.AssertFloat2(desired, v);
        }
    }
}
