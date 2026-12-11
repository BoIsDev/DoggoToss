using UnityEngine;

namespace DoggoToss.Presentation
{
    /// <summary>M35 (step 5): the Victory reveal's timing — stars pop in turn, numbers count up. Pure: t is seconds since shown.</summary>
    public static class RewardReveal
    {
        public const float FirstStar = 0.3f, StarGap = 0.28f, StarPop = 0.3f, CountFrom = 0.25f, CountTo = 0.95f;

        public static float StarStart(int i) => FirstStar + StarGap * i;

        public static float StarScale(int i, float t)
        {
            float u = (t - StarStart(i)) / StarPop;
            if (u < 0f) return 0f;
            return u >= 1f ? 1f : Ease.OutBack(u);
        }

        public static int CountUp(int target, float t)
        {
            float u = Mathf.Clamp01((t - CountFrom) / (CountTo - CountFrom));
            return u >= 1f ? target : Mathf.FloorToInt(target * Ease.OutCubic(u));
        }

        public static float Duration(int stars) => Mathf.Max(CountTo, stars > 0 ? StarStart(stars - 1) + StarPop : 0f);

        public static bool Done(float t, int stars) => t >= Duration(stars);
    }
}
