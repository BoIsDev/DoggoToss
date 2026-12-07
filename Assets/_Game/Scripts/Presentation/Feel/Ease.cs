using UnityEngine;

namespace DoggoToss.Presentation
{
    /// <summary>Easing curves on t ∈ [0,1] (clamped). Static methods, so passing them as delegates allocates once.</summary>
    public static class Ease
    {
        public static float OutCubic(float t)
        {
            t = Mathf.Clamp01(t);
            float u = 1f - t;
            return 1f - u * u * u;
        }

        public static float OutBack(float t)
        {
            t = Mathf.Clamp01(t);
            const float c1 = 1.70158f, c3 = c1 + 1f;
            float u = t - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }

        public static float InOutSine(float t) => -(Mathf.Cos(Mathf.PI * Mathf.Clamp01(t)) - 1f) / 2f;

        /// <summary>0 → quick peak → damped wobble → 0. For pops and shakes.</summary>
        public static float Punch(float t)
        {
            t = Mathf.Clamp01(t);
            return Mathf.Sin(t * Mathf.PI * 2f) * (1f - t) * 1.6f;
        }
    }
}
