using System;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// M63: did the player earn the reward? AdMob does not promise that "earned" arrives before "closed", so a closed ad
    /// waits a moment for a late reward before it counts as closed early.
    /// </summary>
    public sealed class AdOutcome
    {
        public const float Grace = 0.5f;

        bool _earned, _closed;
        float _wait;

        public void Begin() { _earned = _closed = false; _wait = Grace; }
        public void Earned() => _earned = true;
        public void Closed() => _closed = true;
        public void Failed() { _earned = false; _closed = true; _wait = 0f; }

        /// <summary>True once the ad is over; <paramref name="rewarded"/> is then final.</summary>
        public bool Over(float dt, out bool rewarded)
        {
            rewarded = _earned;
            if (!_closed) return false;
            if (_earned) return true;
            _wait -= Math.Min(dt, 0.1f); // the long frame after the ad must not eat the wait
            return _wait <= 0f;
        }
    }

    /// <summary>M63: seconds until the next try: 2, 4, 8 … and at most 5 minutes (AdMob asks not to hammer a failed load).</summary>
    public sealed class AdRetry
    {
        public const float First = 2f, Max = 300f;
        float _next = First;

        public float Next()
        {
            float d = _next;
            _next = Math.Min(_next * 2f, Max);
            return d;
        }

        public void Reset() => _next = First;
    }

    /// <summary>M63: a loaded rewarded ad is only good for an hour.</summary>
    public static class AdAge
    {
        public static readonly TimeSpan Limit = TimeSpan.FromMinutes(55);

        /// <summary>Too old, or the phone's clock went back and its age is unknown.</summary>
        public static bool Expired(DateTime loadedUtc, DateTime nowUtc) => nowUtc - loadedUtc >= Limit || nowUtc < loadedUtc;
    }
}
