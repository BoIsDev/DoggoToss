using UnityEngine;

namespace DoggoToss.Presentation
{
    /// <summary>Keeps this RectTransform inside Screen.safeArea (notches, home indicator).</summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        Rect _applied;

        void OnEnable() => Apply();
        void Update() { if (Screen.safeArea != _applied) Apply(); }

        void Apply()
        {
            var rt = (RectTransform)transform;
            var safe = Screen.safeArea;
            _applied = safe;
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
