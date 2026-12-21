using UnityEngine;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// M35 (step 5): the Victory reveal's timing — stars land in turn, numbers count up. Pure: t is seconds since shown.
    /// M55 (user's pick on the effects page): each star slams down from 3x size and settles with a wobble ("Đập xuống");
    /// the numbers count up easing out, then punch big and flash gold ("Đếm xong đập mạnh").
    /// </summary>
    public static class RewardReveal
    {
        public const float FirstStar = 0.3f, StarGap = 0.28f, StarDrop = 0.2f, StarSettle = 0.2f, StarPop = StarDrop + StarSettle;
        public const float SlamFrom = 3f, CountFrom = 0.25f, CountTo = 0.95f, Punch = 0.3f, GoldFade = 0.3f;

        public static float StarStart(int i) => FirstStar + StarGap * i;

        /// <summary>The star's scale: 0 before its turn, 3 → 1 as it drops, then a settling wobble.</summary>
        public static float StarScale(int i, float t)
        {
            float u = t - StarStart(i);
            if (u < 0f) return 0f;
            if (u < StarDrop) return Mathf.Lerp(SlamFrom, 1f, Ease.InCubic(u / StarDrop));
            float v = (u - StarDrop) / StarSettle;
            return v >= 1f ? 1f : 1f - 0.15f * Ease.Wobble(v);
        }

        /// <summary>The star fades in while it drops.</summary>
        public static float StarAlpha(int i, float t) => Mathf.Clamp01((t - StarStart(i)) / StarDrop * 3f);

        /// <summary>The moment the star hits its slot (dust and a little shake).</summary>
        public static float StarLands(int i) => StarStart(i) + StarDrop;

        public static int CountUp(int target, float t)
        {
            float u = Mathf.Clamp01((t - CountFrom) / (CountTo - CountFrom));
            return u >= 1f ? target : Mathf.FloorToInt(target * Ease.OutCubic(u));
        }

        /// <summary>The numbers' scale: 1 while counting, a big springy punch when they reach the total.</summary>
        public static float CountScale(float t)
        {
            float v = (t - CountTo) / Punch;
            return v < 0f || v >= 1f ? 1f : 1f + 0.45f * Ease.Wobble(v, 2f);
        }

        /// <summary>How gold the numbers are: 1 at the punch, back to their ink by the end.</summary>
        public static float CountGold(float t)
        {
            float v = (t - CountTo) / GoldFade;
            return v < 0f || v >= 1f ? 0f : 1f - v;
        }

        public static float Duration(int stars) => Mathf.Max(CountTo + Mathf.Max(Punch, GoldFade), stars > 0 ? StarStart(stars - 1) + StarPop : 0f);

        public static bool Done(float t, int stars) => t >= Duration(stars);
    }
}
