using System;

namespace DoggoToss.Core
{
    /// <summary>M64: whom the ads are for. Unknown = not asked yet: no ads at all.</summary>
    public enum AgeGroup { Unknown = 0, Child = 1, Teen = 2, Adult = 3 }

    /// <summary>
    /// M64 (user: children under 13 play too): the age group from the birth YEAR alone. The birthday is not asked for, so
    /// the player counts as the younger of the two possible ages. Only the group is kept, never the year.
    /// </summary>
    public static class AgeRules
    {
        public const int TeenFrom = 13, AdultFrom = 18, OldestAge = 120;
        /// <summary>The year this was written: a phone whose clock says earlier is wrong.</summary>
        public const int EarliestNow = 2026;

        public static bool IsValid(int birthYear, int nowYear)
        {
            int now = Math.Max(nowYear, EarliestNow);
            return birthYear <= now && birthYear >= now - OldestAge;
        }

        public static AgeGroup GroupOf(int birthYear, int nowYear)
        {
            if (!IsValid(birthYear, nowYear)) return AgeGroup.Unknown;
            int youngest = Math.Max(nowYear, EarliestNow) - birthYear - 1;
            return youngest < TeenFrom ? AgeGroup.Child : youngest < AdultFrom ? AgeGroup.Teen : AgeGroup.Adult;
        }
    }
}
