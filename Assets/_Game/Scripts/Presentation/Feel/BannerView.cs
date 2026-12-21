using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// Big moment banner (M7 A7): a tan ribbon with bold text that sweeps in from the left, pops, holds, then fades.
    /// Used for "Wave N", "Wave cleared!", the boss entrance. Stays active and blank when idle (no Graphic toggling).
    /// M55 (user's pick "Đập xuống"): it slams down from big, jolts sideways, holds, then lifts off and fades.
    /// </summary>
    public sealed class BannerView : MonoBehaviour
    {
        public const float Slam = 0.2f, SlamFrom = 2.4f, Jolt = 0.25f, JoltPx = 9f, Exit = 0.25f;
        Image _plate;
        Text _text;
        float _left, _total;
        Vector2 _center;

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

        /// <summary>Scale, sideways jolt (px), lift (px, up) and alpha at <paramref name="t"/> s of <paramref name="total"/>.</summary>
        public static void Pose(float t, float total, float height, out float scale, out float jolt, out float lift, out float alpha)
        {
            float left = total - t;
            float exit = Mathf.Clamp01(1f - left / Exit);
            scale = t < Slam ? Mathf.Lerp(SlamFrom, 1f, Ease.InCubic(t / Slam)) : 1f;
            float j = (t - Slam) / Jolt;
            jolt = j > 0f && j < 1f ? JoltPx * Ease.Wobble(j, 3f) : 0f; // sideways only: never onto the HUD or the dock
            lift = height * 1.2f * Ease.InCubic(exit);
            alpha = Mathf.Min(Mathf.Clamp01(t / Slam * 2f), 1f - exit);
        }

        void Apply()
        {
            float t = _total - _left;
            var rt = Box;
            if (Juice.ReduceMotion)
            {
                rt.anchoredPosition = new Vector2(_center.x, -_center.y);
                rt.localScale = Vector3.one;
                SetAlpha(Mathf.Clamp01(_left / Exit));
                return;
            }
            Pose(t, _total, rt.sizeDelta.y, out float s, out float jolt, out float lift, out float a);
            rt.anchoredPosition = new Vector2(_center.x + jolt, -_center.y + lift);
            rt.localScale = new Vector3(s, s, 1f);
            SetAlpha(a);
        }
    }
}
