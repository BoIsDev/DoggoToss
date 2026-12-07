using System;
using System.Collections.Generic;

namespace DoggoToss.Core
{
    /// <summary>5 fixed slots, one item each regardless of size. Slots never shift.</summary>
    public sealed class Stash
    {
        public const int Capacity = 5;

        readonly ItemInstance[] _slots = new ItemInstance[Capacity];

        public IEnumerable<ItemInstance> Items
        {
            get { foreach (var s in _slots) if (s != null) yield return s; }
        }

        public ItemInstance Get(int slot) => _slots[slot];

        public bool IsEmpty(int slot) => _slots[slot] == null;

        public int FirstEmpty()
        {
            for (int i = 0; i < Capacity; i++) if (_slots[i] == null) return i;
            return -1;
        }

        public bool TryFind(int uid, out int slot)
        {
            for (int i = 0; i < Capacity; i++)
                if (_slots[i] != null && _slots[i].Uid == uid) { slot = i; return true; }
            slot = -1;
            return false;
        }

        public void Put(int slot, ItemInstance item)
        {
            if (slot < 0 || slot >= Capacity || _slots[slot] != null || TryFind(item.Uid, out _))
                throw new InvalidOperationException($"Cannot put {item.Def.Id}#{item.Uid} in stash slot {slot}");
            _slots[slot] = item;
        }

        public bool Remove(int uid)
        {
            if (!TryFind(uid, out var slot)) return false;
            _slots[slot] = null;
            return true;
        }
    }
}
