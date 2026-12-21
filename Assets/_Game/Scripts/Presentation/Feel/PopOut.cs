using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// M56 (user's pick for Settings: close "Thu lại" 0.2 s): a closing popup shrinks a little and fades while its dim
    /// clears. The popup itself closes at once (everything that checks it sees it closed); a see-through copy of its panel
    /// plays the shrink on top and then removes itself. Reduce Motion: nothing.
    /// </summary>
    public sealed class PopOut : MonoBehaviour
    {
        public const float Time = 0.2f, To = 0.8f;

        RectTransform _panel;
        CanvasGroup _group;
        Image _dim;
        Vector3 _rest;
        float _dimAlpha, _t;

        /// <summary>Scale and alpha of the panel <paramref name="t"/> s into the close.</summary>
        public static float Pose(float t, out float alpha)
        {
            float u = Mathf.Clamp01(t / Time);
            alpha = 1f - u * u * u;
            const float c1 = 1.70158f * 0.6f, c3 = c1 + 1f; // a soft back-ease: a hair of swell, then in
            return Mathf.LerpUnclamped(1f, To, c3 * u * u * u - c1 * u * u);
        }

        /// <summary>Plays the close over <paramref name="root"/> (the popup's full-screen dim) for its <paramref name="panel"/>.
        /// Call just before the popup is hidden.</summary>
        public static PopOut Play(RectTransform root, RectTransform panel, float dimAlpha)
        {
            if (Juice.ReduceMotion || root == null || panel == null || !root.gameObject.activeInHierarchy) return null;
            var ghost = UiFactory.Rect(root.name + "Closing", root.parent);
            ghost.anchorMin = root.anchorMin; ghost.anchorMax = root.anchorMax; ghost.pivot = root.pivot;
            ghost.anchoredPosition = root.anchoredPosition; ghost.sizeDelta = root.sizeDelta;
            ghost.SetSiblingIndex(root.GetSiblingIndex() + 1);
            var p = ghost.gameObject.AddComponent<PopOut>();
            p._dim = ghost.gameObject.AddComponent<Image>();
            p._dim.color = new Color(0f, 0f, 0f, dimAlpha);
            p._dim.raycastTarget = false;
            p._dimAlpha = dimAlpha;
            var copy = Instantiate(panel.gameObject, ghost, false);
            foreach (var feel in copy.GetComponentsInChildren<MonoBehaviour>(true))
                if (!(feel is Graphic) && !(feel is BaseMeshEffect) && !(feel is Mask) && !(feel is RectMask2D)) feel.enabled = false; // pictures only
            p._panel = (RectTransform)copy.transform;
            p._group = copy.AddComponent<CanvasGroup>();
            p._group.blocksRaycasts = false;
            p._group.interactable = false;
            p._rest = p._panel.localScale;
            p.Apply();
            return p;
        }

        void Update()
        {
            _t += UnityEngine.Time.unscaledDeltaTime;
            if (_t >= Time) { gameObject.SetActive(false); Destroy(gameObject); return; } // hide first: no last frame without its fade
            Apply();
        }

        void Apply()
        {
            float k = Pose(_t, out float a);
            // Scale about the panel's middle (panels pivot top-left).
            var size = Vector2.Scale(_panel.rect.size, new Vector2(_rest.x, _rest.y));
            if (_t == 0f) _restPos = _panel.anchoredPosition;
            _panel.localScale = new Vector3(_rest.x * k, _rest.y * k, _rest.z);
            _panel.anchoredPosition = _restPos + Vector2.Scale(new Vector2(0.5f, 0.5f) - _panel.pivot, size) * (1f - k);
            _group.alpha = a;
            var c = _dim.color; c.a = _dimAlpha * (1f - Mathf.Clamp01(_t / Time)); _dim.color = c;
        }

        Vector2 _restPos;
    }
}
