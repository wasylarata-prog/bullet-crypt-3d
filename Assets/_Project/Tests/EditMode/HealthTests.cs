using System;
using BulletCrypt.Core;
using NUnit.Framework;

namespace BulletCrypt.Tests.EditMode
{
    public class HealthTests
    {
        [Test]
        public void Constructor_StartsFullAndAlive()
        {
            var health = new Health(100f);
            Assert.AreEqual(100f, health.Max, TestHelpers.Tol);
            Assert.AreEqual(100f, health.Current, TestHelpers.Tol);
            Assert.IsFalse(health.IsDead);
        }

        [Test]
        public void Constructor_NonPositiveMax_Throws()
        {
            Assert.Catch<ArgumentException>(() => new Health(0f));
            Assert.Catch<ArgumentException>(() => new Health(-10f));
        }

        [Test]
        public void Constructor_NaNOrInfiniteMax_Throws()
        {
            Assert.Catch<ArgumentException>(() => new Health(float.NaN));
            Assert.Catch<ArgumentException>(() => new Health(float.PositiveInfinity));
            Assert.Catch<ArgumentException>(() => new Health(float.NegativeInfinity));
        }

        [Test]
        public void Damage_ReducesCurrentAndReturnsAppliedDamage()
        {
            var health = new Health(100f);
            float applied = health.Damage(30f);
            Assert.AreEqual(30f, applied, TestHelpers.Tol);
            Assert.AreEqual(70f, health.Current, TestHelpers.Tol);
            Assert.IsFalse(health.IsDead);
        }

        [Test]
        public void Damage_Overkill_ClampsAtZeroAndReturnsOnlyRemainingHealth()
        {
            var health = new Health(100f);
            health.Damage(80f);
            float applied = health.Damage(50f);
            Assert.AreEqual(20f, applied, TestHelpers.Tol);
            Assert.AreEqual(0f, health.Current, TestHelpers.Tol);
            Assert.IsTrue(health.IsDead);
        }

        [Test]
        public void Damage_ExactlyLethal_Kills()
        {
            var health = new Health(50f);
            Assert.AreEqual(50f, health.Damage(50f), TestHelpers.Tol);
            Assert.IsTrue(health.IsDead);
        }

        [Test]
        public void Damage_NonPositiveAmount_AppliesNothing()
        {
            var health = new Health(100f);
            Assert.AreEqual(0f, health.Damage(0f), TestHelpers.Tol);
            Assert.AreEqual(0f, health.Damage(-25f), TestHelpers.Tol);
            Assert.AreEqual(100f, health.Current, TestHelpers.Tol);
        }

        [Test]
        public void Damage_WhenDead_AppliesNothing()
        {
            var health = new Health(10f);
            health.Damage(10f);
            Assert.AreEqual(0f, health.Damage(5f), TestHelpers.Tol);
            Assert.AreEqual(0f, health.Current, TestHelpers.Tol);
        }

        [Test]
        public void Heal_RestoresAndReturnsHealedAmount()
        {
            var health = new Health(100f);
            health.Damage(60f);
            float healed = health.Heal(25f);
            Assert.AreEqual(25f, healed, TestHelpers.Tol);
            Assert.AreEqual(65f, health.Current, TestHelpers.Tol);
        }

        [Test]
        public void Heal_Overheal_ClampsAtMaxAndReturnsOnlyMissingHealth()
        {
            var health = new Health(100f);
            health.Damage(10f);
            float healed = health.Heal(50f);
            Assert.AreEqual(10f, healed, TestHelpers.Tol);
            Assert.AreEqual(100f, health.Current, TestHelpers.Tol);
        }

        [Test]
        public void Heal_NonPositiveAmount_HealsNothing()
        {
            var health = new Health(100f);
            health.Damage(40f);
            Assert.AreEqual(0f, health.Heal(0f), TestHelpers.Tol);
            Assert.AreEqual(0f, health.Heal(-10f), TestHelpers.Tol);
            Assert.AreEqual(60f, health.Current, TestHelpers.Tol);
        }

        [Test]
        public void Heal_WhenDead_DoesNotRevive()
        {
            var health = new Health(10f);
            health.Damage(10f);
            Assert.AreEqual(0f, health.Heal(10f), TestHelpers.Tol);
            Assert.AreEqual(0f, health.Current, TestHelpers.Tol);
            Assert.IsTrue(health.IsDead);
        }

        [Test]
        public void Reset_RefillsHealthAndRevives()
        {
            var health = new Health(80f);
            health.Damage(80f);
            Assert.IsTrue(health.IsDead);

            health.Reset();
            Assert.AreEqual(80f, health.Current, TestHelpers.Tol);
            Assert.IsFalse(health.IsDead);
        }

        [Test]
        public void Revive_DeadAtFraction_AliveIsNoOp_InvalidThrows()
        {
            var health = new Health(80f);
            Assert.IsFalse(health.Revive(0.5f),
                "Revivir vivo no es una curación.");
            Assert.AreEqual(80f, health.Current, TestHelpers.Tol);

            health.Damage(80f);
            Assert.IsTrue(health.IsDead);
            Assert.IsTrue(health.Revive(0.5f));
            Assert.AreEqual(40f, health.Current, TestHelpers.Tol);
            Assert.IsFalse(health.IsDead);

            health.Damage(40f);
            Assert.Catch<ArgumentOutOfRangeException>(
                () => health.Revive(0f));
            Assert.Catch<ArgumentOutOfRangeException>(
                () => health.Revive(1.5f));
            Assert.Catch<ArgumentOutOfRangeException>(
                () => health.Revive(float.NaN));
            Assert.IsTrue(health.IsDead);
        }
    }
}
