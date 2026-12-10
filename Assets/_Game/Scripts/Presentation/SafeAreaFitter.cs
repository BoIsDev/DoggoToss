using UnityEngine;

namespace DoggoToss.Presentation
{
    /// <summary>Keeps this RectTransform inside Screen.safeArea (notches, home indicator).</summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        Rect _applied;
        Vector4? _appliedSim;

        /// <summary>
        /// M27 device checks: notch / home-indicator insets as fractions of the screen (left, bottom, right, top) used instead of
        /// Screen.safeArea, so screenshots can show an iPhone's Dynamic Island band. Null on devices.
        /// </summary>
        public static Vector4? SimulatedInsets;

        void OnEnable() => Apply();
        void Update() { if (Screen.safeArea != _applied || SimulatedInsets != _appliedSim) Apply(); }

        void Apply()
        {
            var rt = (RectTransform)transform;
            var safe = Screen.safeArea;
            _applied = safe;
            _appliedSim = SimulatedInsets;
            if (SimulatedInsets is Vector4 f)
            {
                rt.anchorMin = new Vector2(f.x, f.y);
                rt.anchorMax = new Vector2(1f - f.z, 1f - f.w);
                rt.offsetMin = rt.offsetMax = Vector2.zero;
                return;
            }
            if (Screen.width <= 0 || Screen.height <= 0 || safe.width <= 0 || safe.height <= 0)
            {
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
            }
            else
            {
                rt.anchorMin = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height);
                rt.anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
            }
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
