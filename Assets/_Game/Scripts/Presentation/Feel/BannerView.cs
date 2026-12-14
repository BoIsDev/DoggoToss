using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// Big moment banner (M7 A7): a tan ribbon with bold text that sweeps in from the left, pops, holds, then fades.
    /// Used for "Wave N", "Wave cleared!", the boss entrance. Stays active and blank when idle (no Graphic toggling).
    /// </summary>
    public sealed class BannerView : MonoBehaviour
    {
        const float Sweep = 0.18f, Fade = 0.3f;
        Image _plate;
        Text _text;
        float _left, _total;
        Vector2 _center;
        float _width;

        public string Caption => _text.text;
        public bool Showing => _left > 0f;
        public RectTransform Box => (RectTransform)transform;

        public static BannerView Create(Transform parent, string name)
        {
            var rt = UiFactory.Rect(name, parent);
            rt.pivot = new Vector2(0.5f, 0.5f);
            var b = rt.gameObject.AddComponent<BannerView>();
            b._plate = UiFactory.Image("Plate", rt, new Color32(0xE9, 0xB9, 0x7A, 0xFF));
            UiSkin.Sliced(b._plate, KitArt.Gui(KitGui.Plaque), 28f);
            UiFactory.Stretch(b._plate.rectTransform);
            b._text = UiFactory.Text("Text", rt, "", 64, TextAnchor.MiddleCenter, new Color32(0x5A, 0x34, 0x18, 0xFF));
            b._text.fontStyle = FontStyle.Bold;
            b._text.horizontalOverflow = HorizontalWrapMode.Overflow;
            var o = b._text.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(1f, 0.97f, 0.9f, 1f);
            o.effectDistance = new Vector2(3f, -3f);
            UiFactory.Stretch(b._text.rectTransform);
            b.SetAlpha(0f);
            return b;
        }

        /// <summary>Centre (parent space, y down) and size of the ribbon.</summary>
        public void Place(float cx, float cy, float width, float height)
        {
            _center = new Vector2(cx, cy);
            _width = width;
            var rt = Box;
            rt.sizeDelta = new Vector2(width, height);
            rt.anchoredPosition = new Vector2(cx, -cy);
            _text.fontSize = _baseSize = Mathf.RoundToInt(height * 0.55f);
        }

        /// <summary>Base size for multi-line rich text: Unity spaces lines by it, so sized lines need a small base.</summary>
        public void SetFontSize(int size) => _text.fontSize = _baseSize = size;

        int _baseSize;
        static readonly System.Text.RegularExpressions.Regex SizeTag = new System.Text.RegularExpressions.Regex(@"<size=(\d+)>");
        /// <summary>Room kept between the caption and the ribbon's rim on each side.</summary>
        public const float Pad = 28f;

        /// <summary>
        /// M49 (user): the caption never runs past the ribbon. Rich-text sizes are absolute (best fit cannot touch them),
        /// so a caption too wide or too tall has every size scaled down until it fits.
        /// </summary>
        string Fit(string text)
        {
            var size = Box.rect.size;
            if (size.x <= 0f || string.IsNullOrEmpty(text)) return text;
            float roomW = size.x - 2f * Pad, roomH = size.y - Pad;
            _text.fontSize = _baseSize;
            _text.text = text;
            float k = Mathf.Min(1f, roomW / Mathf.Max(1f, _text.preferredWidth), roomH / Mathf.Max(1f, _text.preferredHeight));
            if (k >= 0.999f) return text;
            k *= 0.97f;
            _text.fontSize = Mathf.Max(10, Mathf.FloorToInt(_baseSize * k));
            return SizeTag.Replace(text, mt => "<size=" + Mathf.Max(10, Mathf.FloorToInt(int.Parse(mt.Groups[1].Value) * k)) + ">");
        }

        /// <summary>The caption's needed width (tests: it stays inside the ribbon).</summary>
        public float TextWidth => _text.preferredWidth;

        /// <summary>The caption's needed height (tests: a multi-line banner stays inside its ribbon).</summary>
        public float TextHeight => _text.preferredHeight;

        public void Show(string text, float seconds)
        {
            _text.text = Fit(text);
            _left = _total = seconds;
            // Stays at its place in the field's draw order: under enemy HP bars and numbers (M7 review).
            Apply();
        }

        public void Hide()
        {
            _left = 0f;
            _text.text = "";
            SetAlpha(0f);
        }

        void SetAlpha(float a)
        {
            var c = _plate.color; c.a = a; _plate.color = c;
            var t = _text.color; t.a = a; _text.color = t;
        }

        void Update()
        {
            if (_left <= 0f) return;
            _left = Mathf.Max(0f, _left - Time.unscaledDeltaTime);
            if (_left <= 0f) { Hide(); return; }
            Apply();
        }

        void Apply()
        {
            float t = _total - _left;
            bool still = Juice.ReduceMotion;
            float x = still ? 0f : -_width * 1.2f * (1f - Ease.OutCubic(Mathf.Clamp01(t / Sweep)));
            float pop = still ? 1f : 1f + 0.12f * Ease.Punch(Mathf.Clamp01((t - Sweep) / 0.35f));
            var rt = Box;
            rt.anchoredPosition = new Vector2(_center.x + x, -_center.y);
            rt.localScale = new Vector3(pop, pop, 1f);
            SetAlpha(Mathf.Clamp01(_left / Fade));
        }
    }
}
