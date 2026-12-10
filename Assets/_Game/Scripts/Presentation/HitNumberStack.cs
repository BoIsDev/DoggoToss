namespace DoggoToss.Presentation
{
    public readonly struct HitNumber
    {
        public readonly int Slot;
        public readonly int Total;
        public readonly bool Crit;
        public readonly bool Merged;

        public HitNumber(int slot, int total, bool crit, bool merged)
        {
            Slot = slot;
            Total = total;
            Crit = crit;
            Merged = merged;
        }
    }

    /// <summary>
    /// GD 9.1 "limit numbers piling on the same enemy": hits on one enemy within a short window merge into one
    /// running total (crit sticks) instead of stacking unreadable numbers. Slots recycle oldest-first.
    /// </summary>
    public sealed class HitNumberStack
    {
        readonly int[] _key;
        readonly int[] _total;
        readonly bool[] _crit;
        readonly float[] _last;
        readonly float _window;
        int _next;

        public HitNumberStack(int capacity, float window)
        {
            _key = new int[capacity];
            _total = new int[capacity];
            _crit = new bool[capacity];
            _last = new float[capacity];
            _window = window;
            Clear();
        }

        public void Clear()
        {
            for (int i = 0; i < _key.Length; i++) { _key[i] = int.MinValue; _last[i] = float.NegativeInfinity; }
        }

        /// <summary>A hit on this key now would add to a live total (no new label).</summary>
        public bool WouldMerge(int key, float now)
        {
            for (int i = 0; i < _key.Length; i++) if (_key[i] == key && now - _last[i] <= _window) return true;
            return false;
        }

        public HitNumber Add(int key, int amount, bool crit, float now)
        {
            for (int i = 0; i < _key.Length; i++)
            {
                if (_key[i] != key || now - _last[i] > _window) continue;
                _total[i] += amount;
                _crit[i] |= crit;
                _last[i] = now;
                return new HitNumber(i, _total[i], _crit[i], true);
            }
            int slot = _next;
            _next = (_next + 1) % _key.Length;
            _key[slot] = key;
            _total[slot] = amount;
            _crit[slot] = crit;
            _last[slot] = now;
            return new HitNumber(slot, amount, crit, false);
        }
    }
}
