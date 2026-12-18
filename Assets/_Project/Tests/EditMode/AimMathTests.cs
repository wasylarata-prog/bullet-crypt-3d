using System;
using BulletCrypt.Core;
using NUnit.Framework;

namespace BulletCrypt.Tests.EditMode
{
    public class AimMathTests
    {
        private static readonly float Pi = (float)Math.PI;

        [Test]
        public void NearestVisibleIndex_PicksClosestTarget()
        {
            var targets = new[] { new Float2(5f, 0f), new Float2(2f, 0f), new Float2(9f, 0f) };
            var visible = new[] { true, true, true };
            Assert.AreEqual(1, AimMath.NearestVisibleIndex(Float2.Zero, targets, visible, 20f));
        }

        [Test]
        public void NearestVisibleIndex_IgnoresInvisibleTargets()
        {
            var targets = new[] { new Float2(1f, 0f), new Float2(4f, 0f) };
            var visible = new[] { false, true };
            Assert.AreEqual(1, AimMath.NearestVisibleIndex(Float2.Zero, targets, visible, 20f));
        }

        [Test]
        public void NearestVisibleIndex_IgnoresOutOfRangeTargets()
        {
            var targets = new[] { new Float2(30f, 0f), new Float2(0f, 25f) };
            var visible = new[] { true, true };
            Assert.AreEqual(-1, AimMath.NearestVisibleIndex(Float2.Zero, targets, visible, 20f));
        }

        [Test]
        public void NearestVisibleIndex_TargetExactlyAtMaxRange_IsIncluded()
        {
            var targets = new[] { new Float2(6f, 8f) }; // distance exactly 10
            var visible = new[] { true };
            Assert.AreEqual(0, AimMath.NearestVisibleIndex(Float2.Zero, targets, visible, 10f));
        }

        [Test]
        public void NearestVisibleIndex_NoTargets_ReturnsMinusOne()
        {
            Assert.AreEqual(-1, AimMath.NearestVisibleIndex(
                Float2.Zero, new Float2[0], new bool[0], 20f));
        }

        [Test]
        public void NearestVisibleIndex_Tie_PicksFirstIndexDeterministically()
        {
            var targets = new[] { new Float2(3f, 4f), new Float2(-3f, -4f), new Float2(5f, 0f) };
            var visible = new[] { true, true, true };
            Assert.AreEqual(0, AimMath.NearestVisibleIndex(Float2.Zero, targets, visible, 20f));
        }

        [Test]
        public void NearestVisibleIndex_NegativeOrNaNMaxRange_ReturnsMinusOne()
        {
            var targets = new[] { new Float2(1f, 0f) };
            var visible = new[] { true };
            Assert.AreEqual(-1, AimMath.NearestVisibleIndex(Float2.Zero, targets, visible, -1f));
            Assert.AreEqual(-1, AimMath.NearestVisibleIndex(Float2.Zero, targets, visible, float.NaN));
        }

        [Test]
        public void NearestVisibleIndex_MismatchedListLengths_Throws()
        {
            var targets = new[] { new Float2(1f, 0f), new Float2(2f, 0f) };
            var visible = new[] { true };
            Assert.Catch<ArgumentException>(
                () => AimMath.NearestVisibleIndex(Float2.Zero, targets, visible, 20f));
        }

        [Test]
        public void ClampAssistAngle_WithinAssistRange_SnapsToTarget()
        {
            Assert.AreEqual(0.05f, AimMath.ClampAssistAngle(0f, 0.05f, 0.1f), TestHelpers.Tol);
            Assert.AreEqual(-0.05f, AimMath.ClampAssistAngle(0f, -0.05f, 0.1f), TestHelpers.Tol);
            // Exactly at the assist limit still snaps.
            Assert.AreEqual(0.1f, AimMath.ClampAssistAngle(0f, 0.1f, 0.1f), TestHelpers.Tol);
        }

        [Test]
        public void ClampAssistAngle_FarTarget_LeavesAimUnchanged()
        {
            Assert.AreEqual(0f, AimMath.ClampAssistAngle(0f, 1f, 0.1f), TestHelpers.Tol);
            Assert.AreEqual(0.5f, AimMath.ClampAssistAngle(0.5f, -1f, 0.1f), TestHelpers.Tol);
        }

        [Test]
        public void ClampAssistAngle_AcrossPiWrap_SnapsToTarget()
        {
            float aim = Pi - 0.02f;
            float target = -Pi + 0.02f; // only 0.04 rad away across the wrap
            Assert.AreEqual(target, AimMath.ClampAssistAngle(aim, target, 0.1f), TestHelpers.Tol);

            float aim2 = -Pi + 0.02f;
            float target2 = Pi - 0.02f;
            Assert.AreEqual(target2, AimMath.ClampAssistAngle(aim2, target2, 0.1f), TestHelpers.Tol);
        }

        [Test]
        public void ClampAssistAngle_FarAcrossPiWrap_LeavesAimUnchanged()
        {
            float aim = Pi - 0.02f;
            float target = -Pi + 0.5f; // 0.52 rad away across the wrap
            Assert.AreEqual(aim, AimMath.ClampAssistAngle(aim, target, 0.1f), TestHelpers.Tol);
        }

        [Test]
        public void AngleOf_CardinalDirections()
        {
            Assert.AreEqual(0f, AimMath.AngleOf(new Float2(1f, 0f)), TestHelpers.Tol);
            Assert.AreEqual(Pi / 2f, AimMath.AngleOf(new Float2(0f, 1f)), TestHelpers.Tol);
            Assert.AreEqual(Pi, AimMath.AngleOf(new Float2(-1f, 0f)), TestHelpers.Tol);
            Assert.AreEqual(-Pi / 2f, AimMath.AngleOf(new Float2(0f, -1f)), TestHelpers.Tol);
        }

        [Test]
        public void DirectionFromAngle_CardinalDirections()
        {
            TestHelpers.AssertFloat2(new Float2(1f, 0f), AimMath.DirectionFromAngle(0f));
            TestHelpers.AssertFloat2(new Float2(0f, 1f), AimMath.DirectionFromAngle(Pi / 2f));
            TestHelpers.AssertFloat2(new Float2(-1f, 0f), AimMath.DirectionFromAngle(Pi));
        }

        [Test]
        public void AngleAndDirection_RoundTrip()
        {
            float angle = -2f;
            Float2 dir = AimMath.DirectionFromAngle(angle);
            Assert.AreEqual(1f, dir.Length, TestHelpers.Tol);
            Assert.AreEqual(angle, AimMath.AngleOf(dir), 0.001f);
        }
    }
}
