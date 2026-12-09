using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// The coming wave before Battle (M10, the team's Google Flow "Option 2B"): a wooden frame with bone corners, the
    /// orange "WAVE n" plaque with the Shiba peeking from its left and a PREVIEW tag, and one slot per enemy kind
    /// (icon in a wooden ring, "x4" on the paw chip). A kind never met before in this run is a dark silhouette with a
    /// NEW! tag (GD 9.2: new threats are introduced; the line under the panel still says what they do).
    /// </summary>
    public sealed class WavePreviewPanel : MonoBehaviour
    {
        public const int MaxSlots = 8;
        static readonly Color Ink = new Color32(0x5A, 0x34, 0x18, 0xFF);
        static readonly Color Silhouette = new Color(0.17f, 0.11f, 0.07f, 1f);

        Image _frame, _plaque, _dog, _previewTag;
        Text _title, _more;
        readonly RectTransform[] _slots = new RectTransform[MaxSlots];
        readonly Image[] _icons = new Image[MaxSlots];
        readonly Image[] _newTags = new Image[MaxSlots];
        readonly Text[] _counts = new Text[MaxSlots];
        readonly bool[] _isNew = new bool[MaxSlots];
        float _w, _h;

        public string Title => _title.text;
        public Text TitleText => _title;
        public int SlotCount { get; private set; }
        public string CountText(int i) => _counts[i].text;
        public bool IsSilhouette(int i) => _isNew[i] && _icons[i].color == Silhouette;
        public bool HasNewTag(int i) => _newTags[i].gameObject.activeSelf;
        public RectTransform SlotRect(int i) => _slots[i];
        public RectTransform IconRect(int i) => (RectTransform)_icons[i].rectTransform.parent;
        public RectTransform ChipRect(int i) => (RectTransform)_counts[i].transform;
        public string MoreText => _more.text;
        public RectTransform MoreRect => (RectTransform)_more.transform;

        public static WavePreviewPanel Create(Transform parent)
        {
            var rt = UiFactory.Rect("WavePreview", parent);
            var p = rt.gameObject.AddComponent<WavePreviewPanel>();
            p._frame = Art(rt, "Frame", "wave-frame", false);
            var fs = KitArt.Popup("wave-frame");
            if (fs != null) UiSkin.Sliced(p._frame, fs, 40f); else p._frame.color = ItemPalette.Background;
            for (int i = 0; i < MaxSlots; i++)
            {
                p._slots[i] = UiFactory.Rect("Slot" + i, rt);
                UiFactory.Stretch(Art(p._slots[i], "Tile", "enemy-slot", false).rectTransform); // the slot is the tile
                // The holder keeps the place; the icon inside mirrors about its centre (right-facing art faces Doggo).
                var holder = UiFactory.Rect("IconHolder", p._slots[i]);
                p._icons[i] = UiFactory.Image("Icon", holder, Color.white);
                UiFactory.Stretch(p._icons[i].rectTransform);
                p._icons[i].rectTransform.pivot = new Vector2(0.5f, 0.5f);
                p._icons[i].preserveAspect = true;
                p._icons[i].raycastTarget = false;
                p._counts[i] = Bold(p._slots[i], "Count", 26, Ink);
                p._newTags[i] = Art(p._slots[i], "New", "tag-new", true);
                p._slots[i].gameObject.SetActive(false);
            }
            p._more = Bold(rt, "More", 34, Ink);
            p._dog = Art(rt, "Dog", "wave-dog", true);
            p._plaque = Art(rt, "Plaque", "wave-plaque", true);
            p._title = Bold(p._plaque.transform, "Title", 40, Color.white);
            UiFactory.Stretch((RectTransform)p._title.transform);
            var o = p._title.gameObject.AddComponent<Outline>();
            o.effectColor = new Color32(0x9A, 0x4A, 0x10, 0xFF);
            o.effectDistance = new Vector2(3f, -3f);
            p._previewTag = Art(rt, "PreviewTag", "tag-preview", true);
            return p;
        }

        static Image Art(Transform parent, string name, string sprite, bool keepAspect)
        {
            var img = UiFactory.Image(name, parent, Color.white);
            img.sprite = KitArt.Popup(sprite);
            img.preserveAspect = keepAspect;
            img.raycastTarget = false;
            img.enabled = img.sprite != null || name == "Frame";
            return img;
        }

        static Text Bold(Transform parent, string name, int size, Color color)
        {
            var t = UiFactory.Text(name, parent, "", size, TextAnchor.MiddleCenter, color);
            t.fontStyle = FontStyle.Bold;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            return t;
        }

        /// <summary>How many slots fit a panel this wide (frame rims, slot width and gaps).</summary>
        /// <summary>
        /// Slots that fit inside the rim for a wave with <paramref name="kinds"/> enemy kinds; when they don't all fit,
        /// room is kept for the "+k" label after the last slot.
        /// </summary>
        public static int Fits(float width, float height, int kinds)
        {
            float inner = width - 2 * Rim, step = SlotW(height) + Gap;
            int all = Mathf.FloorToInt((inner + Gap) / step);
            if (kinds <= all) return Mathf.Clamp(all, 1, MaxSlots);
            return Mathf.Clamp(Mathf.FloorToInt((inner - MoreW) / step), 1, MaxSlots); // n·step + MoreW ≤ inner
        }

        /// <summary>Inner edge of the painted wooden rim: slots and "+k" stay inside it.</summary>
        public const float Rim = 34f;
        const float Gap = 14f, PlaqueH = 76f, FrameTop = 36f, MoreW = 70f;
        static float SlotH(float h) => h - FrameTop - 2 * 18f - 12f;
        static float SlotW(float h) => SlotH(h) * 1.09f;

        public void Layout(float x, float y, float w, float h)
        {
            _w = w; _h = h;
            UiFactory.Place((RectTransform)transform, x, y, w, h);
            UiFactory.Place(_frame.rectTransform, 0f, FrameTop, w, h - FrameTop);
            float pw = PlaqueH * 2.6f;
            UiFactory.Place(_plaque.rectTransform, (w - pw) / 2f, 0f, pw, PlaqueH);
            ((RectTransform)_title.transform).offsetMin = new Vector2(0f, 4f); // on the plank, under the bone
            UiFactory.Place(_dog.rectTransform, (w - pw) / 2f - 58f, 2f, 70f, 72f);
            UiFactory.Place(_previewTag.rectTransform, (w + pw) / 2f - 44f, -6f, 104f, 58f);
            PlaceSlots();
        }

        void PlaceSlots()
        {
            if (_w <= 0f) return;
            float sh = SlotH(_h), sw = SlotW(_h), more = _more.text.Length > 0 ? MoreW : 0f;
            float row = SlotCount * sw + Mathf.Max(0, SlotCount - 1) * Gap + (more > 0f ? Gap + more : 0f);
            float x0 = (_w - row) / 2f, y0 = FrameTop + 18f + 10f;
            for (int i = 0; i < MaxSlots; i++)
            {
                float sx = x0 + i * (sw + Gap);
                UiFactory.Place(_slots[i], sx, y0, sw, sh);
                UiFactory.Place((RectTransform)_icons[i].rectTransform.parent, sw * 0.2f, sh * 0.1f, sw * 0.6f, sh * 0.62f);
                UiFactory.Place((RectTransform)_counts[i].transform, sw * 0.25f, sh * 0.74f, sw * 0.5f, sh * 0.22f);
                UiFactory.Place(_newTags[i].rectTransform, sw - sw * 0.42f, -sh * 0.08f, sw * 0.5f, sw * 0.5f);
            }
            UiFactory.Place((RectTransform)_more.transform, x0 + SlotCount * (sw + Gap), y0, more, sh * 0.8f);
        }

        /// <summary>Shows wave <paramref name="wave"/>: enemy codes in appearance order with counts; new ones as silhouettes.</summary>
        public void Show(int wave, IReadOnlyList<char> codes, IReadOnlyList<int> counts, int hidden, System.Func<char, bool> isNew)
        {
            _title.text = "WAVE " + wave;
            SlotCount = Mathf.Min(MaxSlots, codes.Count);
            for (int i = 0; i < MaxSlots; i++)
            {
                bool on = i < SlotCount;
                _slots[i].gameObject.SetActive(on);
                if (!on) { _isNew[i] = false; continue; }
                char c = codes[i];
                _isNew[i] = isNew(c);
                // New: a flat dark silhouette (the white hit-flash silhouette, tinted), not a darkened portrait.
                _icons[i].sprite = _isNew[i] ? GameArt.EnemyFlash(c) ?? GameArt.Enemy(c) : GameArt.Enemy(c);
                _icons[i].rectTransform.localScale = new Vector3(EnemyLook.Mirror(c) ? -1f : 1f, 1f, 1f);
                _icons[i].color = _isNew[i] ? Silhouette : Color.white;
                _newTags[i].gameObject.SetActive(_isNew[i]);
                _counts[i].text = "x" + counts[i];
            }
            _more.text = hidden > 0 ? "+" + hidden : "";
            PlaceSlots();
        }
    }
}
