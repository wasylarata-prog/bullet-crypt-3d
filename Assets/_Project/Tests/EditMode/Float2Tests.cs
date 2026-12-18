using BulletCrypt.Core;
using NUnit.Framework;

namespace BulletCrypt.Tests.EditMode
{
    public class Float2Tests
    {
        [Test]
        public void AddAndSubtract_ComponentWise()
        {
            TestHelpers.AssertFloat2(new Float2(4f, 6f), new Float2(1f, 2f) + new Float2(3f, 4f));
            TestHelpers.AssertFloat2(new Float2(-2f, -2f), new Float2(1f, 2f) - new Float2(3f, 4f));
            TestHelpers.AssertFloat2(new Float2(-1f, -2f), -new Float2(1f, 2f));
        }

        [Test]
        public void MultiplyByScalar_BothSides()
        {
            TestHelpers.AssertFloat2(new Float2(2f, -6f), new Float2(1f, -3f) * 2f);
            TestHelpers.AssertFloat2(new Float2(2f, -6f), 2f * new Float2(1f, -3f));
            TestHelpers.AssertFloat2(Float2.Zero, new Float2(1f, -3f) * 0f);
        }

        [Test]
        public void Length_AndLengthSquared_ThreeFourFive()
        {
            var v = new Float2(3f, 4f);
            Assert.AreEqual(5f, v.Length, TestHelpers.Tol);
            Assert.AreEqual(25f, v.LengthSquared, TestHelpers.Tol);
            Assert.AreEqual(0f, Float2.Zero.Length, TestHelpers.Tol);
        }

        [Test]
        public void Normalized_HasUnitLengthAndSameDirection()
        {
            Float2 n = new Float2(3f, 4f).Normalized;
            TestHelpers.AssertFloat2(new Float2(0.6f, 0.8f), n);
            Assert.AreEqual(1f, n.Length, TestHelpers.Tol);
        }

        [Test]
        public void Normalized_ZeroVector_ReturnsZero()
        {
            TestHelpers.AssertFloat2(Float2.Zero, Float2.Zero.Normalized);
        }

        [Test]
        public void Normalized_NaNComponent_ReturnsZero()
        {
            TestHelpers.AssertFloat2(Float2.Zero, new Float2(float.NaN, 1f).Normalized);
            TestHelpers.AssertFloat2(Float2.Zero, new Float2(1f, float.NaN).Normalized);
        }

        [Test]
        public void Distance_AndDot()
        {
            Assert.AreEqual(5f, Float2.Distance(new Float2(1f, 1f), new Float2(4f, 5f)), TestHelpers.Tol);
            Assert.AreEqual(0f, Float2.Distance(new Float2(2f, 2f), new Float2(2f, 2f)), TestHelpers.Tol);
            Assert.AreEqual(11f, Float2.Dot(new Float2(1f, 2f), new Float2(3f, 4f)), TestHelpers.Tol);
            Assert.AreEqual(0f, Float2.Dot(new Float2(1f, 0f), new Float2(0f, 1f)), TestHelpers.Tol);
        }

        [Test]
        public void Equality_ComparesComponents()
        {
            Assert.IsTrue(new Float2(1f, 2f) == new Float2(1f, 2f));
            Assert.IsTrue(new Float2(1f, 2f) != new Float2(1f, 3f));
            Assert.IsTrue(new Float2(1f, 2f).Equals(new Float2(1f, 2f)));
            Assert.AreEqual(new Float2(1f, 2f).GetHashCode(), new Float2(1f, 2f).GetHashCode());
        }
    }
}
