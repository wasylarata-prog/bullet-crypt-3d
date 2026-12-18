using System;
using BulletCrypt.Core;
using NUnit.Framework;

namespace BulletCrypt.Tests.EditMode
{
    public class SplitMix64Tests
    {
        [Test]
        public void SameSeed_ProducesSameSequence()
        {
            var a = new SplitMix64(42UL);
            var b = new SplitMix64(42UL);
            for (int i = 0; i < 32; i++)
                Assert.AreEqual(a.NextUInt64(), b.NextUInt64(), "Diverged at index " + i);
        }

        [Test]
        public void DifferentSeed_ProducesDifferentSequence()
        {
            var a = new SplitMix64(1UL);
            var b = new SplitMix64(2UL);
            bool anyDifferent = false;
            for (int i = 0; i < 8; i++)
                anyDifferent |= a.NextUInt64() != b.NextUInt64();
            Assert.IsTrue(anyDifferent);
        }

        [Test]
        public void NextFloat01_AlwaysInZeroToOneExclusiveOfOne()
        {
            var rng = new SplitMix64(12345UL);
            for (int i = 0; i < 10000; i++)
            {
                float v = rng.NextFloat01();
                Assert.GreaterOrEqual(v, 0f);
                Assert.Less(v, 1f);
            }
        }

        [Test]
        public void NextFloat01_MeanIsNearOneHalf()
        {
            var rng = new SplitMix64(42UL);
            double sum = 0.0;
            const int samples = 10000;
            for (int i = 0; i < samples; i++)
                sum += rng.NextFloat01();
            Assert.AreEqual(0.5, sum / samples, 0.02);
        }

        [Test]
        public void Range_StaysWithinBounds()
        {
            var rng = new SplitMix64(7UL);
            for (int i = 0; i < 1000; i++)
            {
                float v = rng.Range(2f, 5f);
                Assert.GreaterOrEqual(v, 2f);
                Assert.LessOrEqual(v, 5f);
            }
        }

        [Test]
        public void Range_EqualBounds_ReturnsThatValue()
        {
            var rng = new SplitMix64(7UL);
            Assert.AreEqual(3f, rng.Range(3f, 3f), TestHelpers.Tol);
        }

        [Test]
        public void Range_MaxBelowMin_Throws()
        {
            var rng = new SplitMix64(7UL);
            Assert.Catch<ArgumentException>(() => rng.Range(5f, 2f));
        }

        [Test]
        public void NextInt_StaysInRangeAndIsDeterministic()
        {
            var a = new SplitMix64(99UL);
            var b = new SplitMix64(99UL);
            for (int i = 0; i < 1000; i++)
            {
                int v = a.NextInt(6);
                Assert.AreEqual(v, b.NextInt(6));
                Assert.GreaterOrEqual(v, 0);
                Assert.Less(v, 6);
            }
        }

        [Test]
        public void NextInt_One_AlwaysReturnsZero()
        {
            var rng = new SplitMix64(99UL);
            for (int i = 0; i < 100; i++)
                Assert.AreEqual(0, rng.NextInt(1));
        }

        [Test]
        public void NextInt_NonPositiveMax_Throws()
        {
            var rng = new SplitMix64(99UL);
            Assert.Catch<ArgumentException>(() => rng.NextInt(0));
            Assert.Catch<ArgumentException>(() => rng.NextInt(-3));
        }
    }
}
