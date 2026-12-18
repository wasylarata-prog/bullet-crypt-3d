using System;
using BulletCrypt.Core;
using NUnit.Framework;

namespace BulletCrypt.Tests.EditMode
{
    public class WeaponInventoryTests
    {
        private static WeaponInventory NewInventory()
        {
            return new WeaponInventory(new[] { "rapid", "shotgun", "melee" });
        }

        [Test]
        public void Constructor_StartsWithFirstTwoWeaponsAndFirstActive()
        {
            WeaponInventory inv = NewInventory();
            Assert.AreEqual(2, inv.Slots.Count);
            Assert.AreEqual("rapid", inv.Slots[0]);
            Assert.AreEqual("shotgun", inv.Slots[1]);
            Assert.AreEqual(0, inv.ActiveSlot);
            Assert.AreEqual("rapid", inv.ActiveWeaponId);
            Assert.AreEqual("shotgun", inv.InactiveWeaponId);
        }

        [Test]
        public void Constructor_ExposesAllKnownWeapons()
        {
            WeaponInventory inv = NewInventory();
            Assert.AreEqual(3, inv.KnownWeapons.Count);
            CollectionAssert.Contains(inv.KnownWeapons, "rapid");
            CollectionAssert.Contains(inv.KnownWeapons, "shotgun");
            CollectionAssert.Contains(inv.KnownWeapons, "melee");
        }

        [Test]
        public void Constructor_FewerThanTwoWeapons_Throws()
        {
            Assert.Catch<ArgumentException>(() => new WeaponInventory(new[] { "rapid" }));
            Assert.Catch<ArgumentException>(() => new WeaponInventory(new string[0]));
            Assert.Catch<ArgumentException>(() => new WeaponInventory(null));
        }

        [Test]
        public void Constructor_DuplicateOrEmptyIds_Throw()
        {
            Assert.Catch<ArgumentException>(() => new WeaponInventory(new[] { "rapid", "rapid" }));
            Assert.Catch<ArgumentException>(() => new WeaponInventory(new[] { "rapid", "" }));
            Assert.Catch<ArgumentException>(() => new WeaponInventory(new[] { "rapid", null }));
        }

        [Test]
        public void Swap_TogglesActiveSlotAndBack()
        {
            WeaponInventory inv = NewInventory();
            inv.Swap();
            Assert.AreEqual(1, inv.ActiveSlot);
            Assert.AreEqual("shotgun", inv.ActiveWeaponId);
            Assert.AreEqual("rapid", inv.InactiveWeaponId);

            inv.Swap();
            Assert.AreEqual(0, inv.ActiveSlot);
            Assert.AreEqual("rapid", inv.ActiveWeaponId);
        }

        [Test]
        public void Acquire_NewWeapon_GoesToInactiveSlotAndBecomesActive()
        {
            WeaponInventory inv = NewInventory(); // slots [rapid, shotgun], active rapid
            inv.Acquire("melee");

            Assert.AreEqual("rapid", inv.Slots[0]);
            Assert.AreEqual("melee", inv.Slots[1]);
            Assert.AreEqual(1, inv.ActiveSlot);
            Assert.AreEqual("melee", inv.ActiveWeaponId);
            Assert.AreEqual("rapid", inv.InactiveWeaponId);
        }

        [Test]
        public void Acquire_AfterSwap_ReplacesTheInactiveSlot()
        {
            WeaponInventory inv = NewInventory();
            inv.Swap(); // active shotgun, inactive rapid
            inv.Acquire("melee");

            Assert.AreEqual("melee", inv.Slots[0]);
            Assert.AreEqual("shotgun", inv.Slots[1]);
            Assert.AreEqual(0, inv.ActiveSlot);
            Assert.AreEqual("melee", inv.ActiveWeaponId);
        }

        [Test]
        public void TryEquip_AlreadyEquippedInactiveWeapon_JustActivatesIt()
        {
            WeaponInventory inv = NewInventory();
            Assert.IsTrue(inv.TryEquip("shotgun"));

            Assert.AreEqual("rapid", inv.Slots[0]);
            Assert.AreEqual("shotgun", inv.Slots[1]);
            Assert.AreEqual(1, inv.ActiveSlot);
            Assert.AreEqual("shotgun", inv.ActiveWeaponId);
        }

        [Test]
        public void TryEquip_AlreadyActiveWeapon_ChangesNothing()
        {
            WeaponInventory inv = NewInventory();
            Assert.IsTrue(inv.TryEquip("rapid"));

            Assert.AreEqual(0, inv.ActiveSlot);
            Assert.AreEqual("rapid", inv.Slots[0]);
            Assert.AreEqual("shotgun", inv.Slots[1]);
        }

        [Test]
        public void TryEquip_KnownWeaponOutsideSlots_IsRejected()
        {
            // Corrección v0.4: conocida no es llevada. La tercera
            // arma del constructor está conocida pero fuera de los
            // huecos: ni tecla ni ciclo la empuñan gratis.
            WeaponInventory inv = NewInventory();
            Assert.IsFalse(inv.IsEquipped("melee"));
            Assert.IsFalse(inv.TryEquip("melee"));

            Assert.AreEqual(0, inv.ActiveSlot);
            Assert.AreEqual("rapid", inv.ActiveWeaponId);
            Assert.AreEqual("shotgun", inv.InactiveWeaponId);
            CollectionAssert.AreEqual(
                new[] { "rapid", "shotgun" }, inv.Slots);
        }

        [Test]
        public void TryEquip_UnknownWeapon_IsRejectedAndKeepsState()
        {
            WeaponInventory inv = NewInventory();
            Assert.IsFalse(inv.TryEquip("laser"));
            Assert.IsFalse(inv.TryEquip(null));
            Assert.IsFalse(inv.TryEquip(""));

            Assert.AreEqual(0, inv.ActiveSlot);
            Assert.AreEqual("rapid", inv.ActiveWeaponId);
            Assert.AreEqual("shotgun", inv.InactiveWeaponId);
        }

        [Test]
        public void SubstitutedWeapon_OnlyReturnsThroughAcquire()
        {
            // Cofre/tienda mete melee y la escopeta sale de los
            // huecos: sigue conocida pero no equipable ni ciclable.
            WeaponInventory inv = NewInventory();
            inv.Acquire("melee"); // slots [rapid, melee], active melee
            CollectionAssert.Contains(inv.KnownWeapons, "shotgun");
            Assert.IsFalse(inv.TryEquip("shotgun"),
                "La sustituida no se reequipa gratis.");
            Assert.AreEqual("melee", inv.ActiveWeaponId);

            // El ciclo (Swap/CAMBIAR) solo alterna los huecos.
            inv.Swap();
            Assert.AreEqual("rapid", inv.ActiveWeaponId);
            inv.Swap();
            Assert.AreEqual("melee", inv.ActiveWeaponId);

            // Recuperarla (tienda pagada) la devuelve a un hueco
            // sustituyendo al inactivo, sin duplicadas; la rápida
            // pasa a ser la no equipable.
            inv.Acquire("shotgun");
            CollectionAssert.AreEqual(
                new[] { "shotgun", "melee" }, inv.Slots);
            Assert.AreNotEqual(inv.Slots[0], inv.Slots[1],
                "Nunca duplicada en ambos huecos.");
            Assert.AreEqual(3, inv.KnownWeapons.Count,
                "Recuperar no duplica la conocida.");
            Assert.IsTrue(inv.TryEquip("melee"));
            Assert.IsTrue(inv.TryEquip("shotgun"));
            Assert.IsFalse(inv.TryEquip("rapid"),
                "La nueva sustituida tampoco se reequipa gratis.");
        }

        [Test]
        public void Acquire_AlreadySlottedWeapon_NeverDuplicates()
        {
            WeaponInventory inv = NewInventory();
            inv.Acquire("shotgun");
            CollectionAssert.AreEqual(
                new[] { "rapid", "shotgun" }, inv.Slots);
            Assert.AreEqual("shotgun", inv.ActiveWeaponId);
            inv.Acquire("shotgun");
            CollectionAssert.AreEqual(
                new[] { "rapid", "shotgun" }, inv.Slots);
            Assert.AreEqual(3, inv.KnownWeapons.Count);
        }

        [Test]
        public void Acquire_EmptyId_ThrowsAndKeepsState()
        {
            WeaponInventory inv = NewInventory();
            Assert.Catch<ArgumentException>(() => inv.Acquire(null));
            Assert.Catch<ArgumentException>(() => inv.Acquire(""));
            Assert.AreEqual("rapid", inv.ActiveWeaponId);
            CollectionAssert.AreEqual(
                new[] { "rapid", "shotgun" }, inv.Slots);
        }
    }
}
