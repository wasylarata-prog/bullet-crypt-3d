using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace BulletCrypt.Core
{
    /// <summary>
    /// Two weapon slots drawn from a set of known weapon ids.
    /// Starts with the first two known weapons in the slots, the
    /// first one active. Single equip rule for the whole game:
    /// only the two slotted weapons can be wielded (TryEquip /
    /// Swap); a known weapon outside the slots — e.g. the one
    /// just replaced — cannot be re-equipped for free and only
    /// returns through Acquire (chest or paid shop recovery).
    /// </summary>
    public sealed class WeaponInventory
    {
        private readonly string[] _slots = new string[2];
        private readonly List<string> _knownList;
        private readonly ReadOnlyCollection<string> _knownWeapons;

        public WeaponInventory(IReadOnlyList<string> weaponIds)
        {
            if (weaponIds == null)
                throw new ArgumentNullException(nameof(weaponIds));
            if (weaponIds.Count < 2)
                throw new ArgumentException("At least two known weapons are required.", nameof(weaponIds));

            var known = new List<string>(weaponIds.Count);
            for (int i = 0; i < weaponIds.Count; i++)
            {
                string id = weaponIds[i];
                if (string.IsNullOrEmpty(id))
                    throw new ArgumentException("Weapon ids must not be null or empty.", nameof(weaponIds));
                if (known.Contains(id))
                    throw new ArgumentException("Duplicate weapon id: " + id, nameof(weaponIds));
                known.Add(id);
            }

            _knownList = known;
            _knownWeapons = known.AsReadOnly();
            _slots[0] = known[0];
            _slots[1] = known[1];
            ActiveSlot = 0;
        }

        /// <summary>All weapon ids this inventory knows about, in constructor order.</summary>
        public IReadOnlyList<string> KnownWeapons => _knownWeapons;

        /// <summary>Snapshot of the two equipped weapon ids, indexed by slot.</summary>
        public IReadOnlyList<string> Slots => new[] { _slots[0], _slots[1] };

        public int ActiveSlot { get; private set; }

        public string ActiveWeaponId => _slots[ActiveSlot];

        public string InactiveWeaponId => _slots[1 - ActiveSlot];

        /// <summary>
        /// Adds a weapon to the known set without putting it in a
        /// slot: known is not carried, so it stays unwieldable
        /// until Acquire. Returns false when it was already known.
        /// </summary>
        public bool Unlock(string id)
        {
            if (string.IsNullOrEmpty(id))
                throw new ArgumentException(
                    "Weapon id must not be null or empty.", nameof(id));
            if (_knownList.Contains(id))
                return false;
            _knownList.Add(id);
            return true;
        }

        /// <summary>True when the weapon occupies one of the two
        /// slots (active or inactive): only those are wieldable.</summary>
        public bool IsEquipped(string id)
        {
            return !string.IsNullOrEmpty(id) &&
                   (_slots[0] == id || _slots[1] == id);
        }

        /// <summary>Makes the inactive slot active and vice versa.
        /// Never reaches a known weapon outside the slots, and
        /// never swaps into a real empty slot (scrapped).</summary>
        public void Swap()
        {
            if (string.IsNullOrEmpty(_slots[1 - ActiveSlot]))
                return;
            ActiveSlot = 1 - ActiveSlot;
        }

        public bool InactiveIsEmpty =>
            string.IsNullOrEmpty(InactiveWeaponId);

        /// <summary>Vacía un hueco (desguace): queda vacío de
        /// verdad, sin arma gratis de sustitución.</summary>
        public void ClearSlot(int slot)
        {
            if (slot < 0 || slot > 1) return;
            _slots[slot] = null;
            if (ActiveSlot == slot &&
                !string.IsNullOrEmpty(_slots[1 - slot]))
                ActiveSlot = 1 - slot;
        }

        public void SetSlot(int slot, string id)
        {
            if (slot < 0 || slot > 1) return;
            if (!string.IsNullOrEmpty(id)) Unlock(id);
            _slots[slot] = id;
        }

        public void SetActiveSlot(int slot)
        {
            if (slot >= 0 && slot <= 1 &&
                !string.IsNullOrEmpty(_slots[slot]))
                ActiveSlot = slot;
        }

        /// <summary>
        /// Wields a weapon already in a slot (keys 1/2/3, touch
        /// CAMBIAR): that slot becomes active. A known weapon
        /// outside the slots, an unknown id or null/empty returns
        /// false and changes nothing — recovering it requires
        /// Acquire through a chest or the shop, never a free key.
        /// </summary>
        public bool TryEquip(string id)
        {
            if (_slots[0] == id)
            {
                ActiveSlot = 0;
                return true;
            }
            if (_slots[1] == id)
            {
                ActiveSlot = 1;
                return true;
            }
            return false;
        }

        /// <summary>
        /// Acquires a weapon from a chest or the shop (new, or a
        /// known one being recovered after paying): unlocks it if
        /// needed, puts it in the inactive slot and makes it
        /// active, so the replaced weapon leaves the slots and
        /// stops being wieldable. Acquiring a weapon already in a
        /// slot just activates that slot, never duplicates it.
        /// This is the only path that brings a weapon into a slot
        /// after the run starts.
        /// </summary>
        public void Acquire(string id)
        {
            if (string.IsNullOrEmpty(id))
                throw new ArgumentException(
                    "Weapon id must not be null or empty.", nameof(id));
            Unlock(id);
            if (TryEquip(id))
                return;
            // Hueco vacío real primero (desguace previo).
            int target = string.IsNullOrEmpty(
                    _slots[1 - ActiveSlot])
                ? 1 - ActiveSlot
                : string.IsNullOrEmpty(_slots[ActiveSlot])
                    ? ActiveSlot : 1 - ActiveSlot;
            _slots[target] = id;
            ActiveSlot = target;
        }
    }
}
