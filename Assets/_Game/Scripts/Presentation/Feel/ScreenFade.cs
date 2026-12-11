using UnityEngine;

namespace DoggoToss.Presentation
{
    /// <summary>M35 (step 5): a full screen (Home, Levels, Collection) fades in instead of snapping. Reduce Motion: at once.</summary>
    public sealed class ScreenFade : MonoBehaviour
    {
        public const float Time = 0.2f;
        CanvasGroup _group;
        float _t;

        public static void In(GameObject screen)
        {
            var f = screen.GetComponent<ScreenFade>();
            if (f == null) f = screen.AddComponent<ScreenFade>(); // not ??: Unity's missing component is not a C# null
            f._group = screen.GetComponent<CanvasGroup>();
            if (f._group == null) f._group = screen.AddComponent<CanvasGroup>();
            f._t = Juice.ReduceMotion ? Time : 0f;
            f._group.alpha = Juice.ReduceMotion ? 1f : 0f;
            f.enabled = !Juice.ReduceMotion;
        }

        void OnDisable() { if (_group != null) _group.alpha = 1f; }

        void Update()
        {
            _t += UnityEngine.Time.unscaledDeltaTime;
            _group.alpha = Mathf.Clamp01(_t / Time);
            if (_t >= Time) enabled = false;
        }
    }
}
