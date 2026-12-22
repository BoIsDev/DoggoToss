using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// The coming wave before Battle (M10 Flow "Option 2B" art; M18 popup): a dimmed screen with a big wooden frame —
    /// the orange "WAVE n" plaque with the Shiba, a PREVIEW tag and every enemy kind of the wave in a grid (icon in its
    /// tile, "x4" count, name underneath). Kinds the player has never met in a battle are dark silhouettes with NEW! and
    /// "???" (the future collection fills them in). It stays until tapped, then folds into the "WAVE n" corner badge,
    /// which opens it again.
    /// </summary>
    public sealed class WavePreviewPanel : MonoBehaviour
    {
        /// <summary>Most kinds one wave can show (Last Stand's wave 5 has eleven).</summary>
        public const int MaxSlots = 12;
        const int Columns = 4;
        static readonly Color Ink = new Color32(0x5A, 0x34, 0x18, 0xFF);
        static readonly Color Silhouette = new Color(0.17f, 0.11f, 0.07f, 1f);

        Image _dim, _frame, _plaque, _dog, _previewTag, _closeX;
        Text _title, _more, _hint;
        RectTransform _panel;
        readonly RectTransform[] _slots = new RectTransform[MaxSlots];
        readonly RectTransform[] _rings = new RectTransform[MaxSlots];
        readonly Image[] _backs = new Image[MaxSlots];
        readonly Image[] _icons = new Image[MaxSlots];
        readonly Image[] _newTags = new Image[MaxSlots];
        readonly Text[] _counts = new Text[MaxSlots];
        readonly Text[] _names = new Text[MaxSlots];
        readonly bool[] _isNew = new bool[MaxSlots];
        readonly char[] _codes = new char[MaxSlots];
        /// <summary>The kind shown in slot i (valid below SlotCount).</summary>
        public char CodeAt(int i) => _codes[i];
        float _x, _y, _w, _h, _stageW, _stageH;
        RectTransform _box;
        Text _badgeText;
        Image _badgeNew;
        float _shrink = -1f, _badgeW = BadgeW;
        Vector2 _panelHome;

        /// <summary>The fold into the corner badge after a tap.</summary>
        public const float ShrinkSeconds = 0.35f;
        const float BadgeW = 196f;
        public Button Badge { get; private set; }
        public string BadgeText => _badgeText.text;
        public RectTransform BadgeTextRect => (RectTransform)_badgeText.transform;
        /// <summary>The popup is up (not folding, not the badge).</summary>
        public bool Expanded => _box.gameObject.activeSelf && _shrink < 0f;
        /// <summary>Up or still folding (anything under it is covered).</summary>
        public bool Open => _box.gameObject.activeSelf;
        /// <summary>The popup has folded into its badge.</summary>
        public event System.Action Folded;

        public string Title => _title.text;
        public Text TitleText => _title;
        public int SlotCount { get; private set; }
        public string CountText(int i) => _counts[i].text;
        public Text NameText(int i) => _names[i];
        public bool IsSilhouette(int i) => _isNew[i] && _icons[i].color == Silhouette;
        public bool HasNewTag(int i) => _newTags[i].gameObject.activeSelf;
        public RectTransform SlotRect(int i) => _slots[i];
        /// <summary>M21: the wooden ring (with its count chip) and the tan backing that wraps it.</summary>
        public RectTransform RingRect(int i) => _rings[i];
        public RectTransform BackRect(int i) => _backs[i].rectTransform;
        public RectTransform IconRect(int i) => (RectTransform)_icons[i].rectTransform.parent;
        public RectTransform ChipRect(int i) => (RectTransform)_counts[i].transform;
        /// <summary>Always empty since M18 (every kind has a slot); kept for older callers.</summary>
        public string MoreText => _more.text;
        public RectTransform PreviewTagRect => _previewTag.rectTransform;
        public bool PreviewTagShown => _previewTag.gameObject.activeInHierarchy;
        public RectTransform PanelRect => _panel;
        public Image Dim => _dim;

        public static WavePreviewPanel Create(Transform parent)
        {
            var root = UiFactory.Rect("WavePreview", parent);
            var p = root.gameObject.AddComponent<WavePreviewPanel>();
            var rt = UiFactory.Rect("Box", root); // the whole screen while open (placed in Layout)
            p._box = rt;
            p._dim = UiFactory.Image("Dim", rt, new Color(0f, 0f, 0f, 0.55f), raycast: true);
            DimBleed.Add(p._dim); // M27: dark over the notch / home-indicator bands too
            UiFactory.Stretch(p._dim.rectTransform);
            var tap = p._dim.gameObject.AddComponent<Button>(); // a tap anywhere folds it away
            tap.transition = Selectable.Transition.None;
            tap.onClick.AddListener(p.CloseTap);

            p._panel = UiFactory.Rect("Panel", rt);
            p._panel.pivot = new Vector2(0.5f, 0.5f);
            p._frame = Art(p._panel, "Frame", "wave-frame", false);
            var fs = KitArt.Popup("wave-frame");
            if (fs != null) UiSkin.Sliced(p._frame, fs, 40f); else p._frame.color = ItemPalette.Background;
            p._frame.raycastTarget = true;
            var ftap = p._frame.gameObject.AddComponent<Button>();
            ftap.transition = Selectable.Transition.None;
            ftap.onClick.AddListener(p.CloseTap);
            for (int i = 0; i < MaxSlots; i++)
            {
                p._slots[i] = UiFactory.Rect("Slot" + i, p._panel);
                // M21 (user): a tan backing that wraps the whole ring, then the ring + count chip on it.
                p._backs[i] = Art(p._slots[i], "Back", "enemy-slot-bg", false);
                var bgs = KitArt.Popup("enemy-slot-bg");
                if (bgs != null) UiSkin.Sliced(p._backs[i], bgs, 22f);
                UiFactory.Stretch(p._backs[i].rectTransform);
                p._rings[i] = UiFactory.Rect("Ring", p._slots[i]);
                UiFactory.Stretch(Art(p._rings[i], "Tile", "enemy-ring", false).rectTransform);
                // The holder keeps the place; the icon inside mirrors about its centre (right-facing art faces Doggo).
                var holder = UiFactory.Rect("IconHolder", p._rings[i]);
                p._icons[i] = UiFactory.Image("Icon", holder, Color.white);
                UiFactory.Stretch(p._icons[i].rectTransform);
                p._icons[i].rectTransform.pivot = new Vector2(0.5f, 0.5f);
                p._icons[i].preserveAspect = true;
                p._icons[i].raycastTarget = false;
                p._counts[i] = Bold(p._rings[i], "Count", 28, Ink);
                p._newTags[i] = Art(p._slots[i], "New", "tag-new", true);
                p._newTags[i].rectTransform.pivot = new Vector2(0.5f, 0.5f); // M55: wobbles about its middle
                p._names[i] = Bold(p._panel, "Name" + i, 26, Ink);
                p._slots[i].gameObject.SetActive(false);
                p._names[i].gameObject.SetActive(false);
            }
            p._more = Bold(p._panel, "More", 34, Ink);
            p._hint = Bold(p._panel, "Hint", 26, new Color32(0x8A, 0x60, 0x3A, 0xFF));
            p._hint.text = "TAP TO CONTINUE";
            p._dog = Art(p._panel, "Dog", "wave-dog", true);
            p._plaque = Art(p._panel, "Plaque", "wave-plaque", true);
            p._title = Bold(p._plaque.transform, "Title", 46, Color.white);
            UiFactory.Stretch((RectTransform)p._title.transform);
            var o = p._title.gameObject.AddComponent<Outline>();
            o.effectColor = new Color32(0x9A, 0x4A, 0x10, 0xFF);
            o.effectDistance = new Vector2(3f, -3f);
            p._previewTag = Art(p._panel, "PreviewTag", "tag-preview", true);
            p._previewTag.gameObject.SetActive(false); // M50 (user): no PREVIEW tag on the popup
            p._closeX = Art(p._panel, "CloseX", "close", true);

            // Corner badge: the plaque with "WAVE n" (and a NEW! tag when the wave brings an unknown enemy).
            p.Badge = UiFactory.Button("Badge", root, "", Color.white, p.Expand, out var bl);
            bl.text = "";
            var bs = KitArt.Popup("wave-plaque");
            if (bs != null) { p.Badge.image.sprite = bs; p.Badge.image.preserveAspect = true; }
            else p.Badge.image.color = new Color32(0xF0, 0x9A, 0x40, 0xFF);
            p._badgeText = Bold(p.Badge.transform, "Title", 30, Color.white);
            UiFactory.Stretch((RectTransform)p._badgeText.transform);

            var bo = p._badgeText.gameObject.AddComponent<Outline>();
            bo.effectColor = new Color32(0x9A, 0x4A, 0x10, 0xFF);
            bo.effectDistance = new Vector2(2f, -2f);
            p._badgeNew = Art(p.Badge.transform, "New", "tag-new", true);
            p._badgeNew.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            p.Badge.gameObject.SetActive(false);
            return p;
        }

        /// <summary>
        /// The Flow plaque has a bone on its top edge: its plank is ~27%–92% of the height. Text goes on the plank
        /// (user: "WAVE" sat too high). Also used by the LEVELS title.
        /// </summary>
        public static void OnPlank(RectTransform text, float plaqueHeight)
        {
            UiFactory.Stretch(text);
            text.offsetMax = new Vector2(0f, -plaqueHeight * 0.27f);
            text.offsetMin = new Vector2(0f, plaqueHeight * 0.08f);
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

        const float PlaqueH = 92f, FrameTop = 44f, Pad = 44f, Gap = 18f, NameH = 34f, HintH = 44f;

        /// <param name="x">Badge spot (stage space, y down) — the corner under the HUD.</param>
        /// <param name="stageW">The stage: the popup dims and centres on all of it.</param>
        public void Layout(float x, float y, float w, float h, float stageW, float stageH)
        {
            _x = x; _y = y; _w = w; _h = h; _stageW = stageW; _stageH = stageH;
            UiFactory.Place((RectTransform)transform, x, y, w, h);
            UiFactory.Place((RectTransform)Badge.transform, 0f, 0f, _badgeW, LayoutMath.BadgeHeight - 6f);
            OnPlank((RectTransform)_badgeText.transform, LayoutMath.BadgeHeight - 6f);
            UiFactory.Place(_badgeNew.rectTransform, _badgeW - 40f + 23f, 23f, 46f, 46f); // centre-pivoted (M55); M59: inside the card, or it stuck out over the stats panel
            UiFactory.Place(_box, -x, -y, stageW, stageH);
            PlacePanel();
        }

        void PlacePanel()
        {
            if (_stageW <= 0f) return;
            int n = Mathf.Max(1, SlotCount), rows = (n + Columns - 1) / Columns;
            float pw = Mathf.Min(_stageW - 2 * LayoutMath.Margin, 900f);
            float slot = Mathf.Min(190f, (pw - 2 * Pad - (Columns - 1) * Gap) / Columns);
            float cell = slot + NameH + Gap;
            float ph = FrameTop + PlaqueH * 0.55f + Pad * 0.6f + rows * cell + HintH + Pad * 0.7f;
            float scale = Mathf.Min(1f, (_stageH - 2 * LayoutMath.Margin) / ph);
            _panel.localScale = new Vector3(scale, scale, 1f);
            _panel.anchorMin = _panel.anchorMax = new Vector2(0f, 1f);
            _panel.sizeDelta = new Vector2(pw, ph);
            _panelHome = new Vector2(_stageW / 2f, -_stageH * 0.47f);
            _panel.anchoredPosition = _panelHome;

            UiFactory.Place(_frame.rectTransform, 0f, FrameTop, pw, ph - FrameTop);
            float plw = PlaqueH * 2.8f;
            UiFactory.Place(_plaque.rectTransform, (pw - plw) / 2f, 0f, plw, PlaqueH);
            OnPlank((RectTransform)_title.transform, PlaqueH);
            UiFactory.Place(_dog.rectTransform, (pw - plw) / 2f - 70f, 4f, 84f, 86f);
            UiFactory.Place(_previewTag.rectTransform, pw - 230f, FrameTop - 26f, 110f, 58f);
            UiFactory.Place(_closeX.rectTransform, pw - 96f, FrameTop - 36f, 84f, 84f);

            float top = FrameTop + PlaqueH * 0.55f + Pad * 0.6f;
            for (int i = 0; i < MaxSlots; i++)
            {
                int r = i / Columns, c = i % Columns;
                int inRow = Mathf.Min(Columns, n - r * Columns); // the last row is centred
                float rowW = inRow * slot + (inRow - 1) * Gap;
                float sx = (pw - rowW) / 2f + c * (slot + Gap), sy = top + r * cell;
                UiFactory.Place(_slots[i], sx, sy, slot, slot);
                // The ring (168x184 art) sits inside its backing with a margin all round.
                float rh = slot * 0.9f, rw = rh * 168f / 184f;
                UiFactory.Place(_rings[i], (slot - rw) / 2f, slot * 0.05f, rw, rh);
                // Icon in the ring's cream disc (~12%–87% wide, ~12%–72% tall, centred at 49%, 42%) — user: the ring wraps it.
                UiFactory.Place((RectTransform)_icons[i].rectTransform.parent, rw * 0.21f, rh * 0.16f, rw * 0.57f, rh * 0.52f);
                // The chip is ~16%–82% wide with its paw at ~28%–43%: the count sits after the paw (user).
                UiFactory.Place((RectTransform)_counts[i].transform, rw * 0.45f, rh * 0.74f, rw * 0.34f, rh * 0.2f);
                UiFactory.Place(_newTags[i].rectTransform, slot * 0.82f, slot * 0.16f, slot * 0.48f, slot * 0.48f); // centre-pivoted (M55)
                UiFactory.Place(_names[i].rectTransform, sx - Gap / 2f, sy + slot + 2f, slot + Gap, NameH);
            }
            UiFactory.Place(_hint.rectTransform, 0f, top + rows * cell, pw, HintH);
            UiFactory.Place((RectTransform)_more.transform, 0f, 0f, 0f, 0f);
        }

        /// <summary>Wave <paramref name="wave"/>: every kind in appearance order with its count; unknown ones as silhouettes.</summary>
        /// <param name="isNew">Not met in battle yet: a "???" silhouette.</param>
        /// <param name="tagNew">M50 (user): shows the NEW! tag (default: the same as isNew). Only once per kind.</param>
        public void Show(int wave, IReadOnlyList<char> codes, IReadOnlyList<int> counts, int hidden, System.Func<char, bool> isNew,
            System.Func<char, string> nameOf = null, System.Func<char, bool> tagNew = null)
        {
            bool anyNew = false;
            _title.text = "WAVE " + wave;
            SlotCount = Mathf.Min(MaxSlots, codes.Count);
            for (int i = 0; i < MaxSlots; i++)
            {
                bool on = i < SlotCount;
                _slots[i].gameObject.SetActive(on);
                _names[i].gameObject.SetActive(on);
                if (!on) { _isNew[i] = false; continue; }
                char c = codes[i];
                _codes[i] = c;
                _isNew[i] = isNew(c);
                // Unknown: a flat dark silhouette (the white hit-flash silhouette, tinted), not a darkened portrait.
                _icons[i].sprite = _isNew[i] ? GameArt.EnemyFlash(c) ?? GameArt.Enemy(c) : GameArt.Enemy(c);
                _icons[i].rectTransform.localScale = new Vector3(EnemyLook.Mirror(c) ? -1f : 1f, 1f, 1f);
                _icons[i].color = _isNew[i] ? Silhouette : Color.white;
                bool tag = _isNew[i] && (tagNew == null || tagNew(c));
                _newTags[i].gameObject.SetActive(tag);
                anyNew |= tag;
                _counts[i].text = "x" + counts[i];
                _names[i].text = _isNew[i] ? "???" : nameOf != null ? nameOf(c) : "";
                _names[i].fontSize = 26;
            }
            _more.text = hidden > 0 ? "+" + hidden : "";
            _badgeText.text = _title.text;
            _badgeNew.gameObject.SetActive(anyNew && _badgeNew.sprite != null);
            PlacePanel();
            for (int i = 0; i < SlotCount; i++) // long names ("Gorilla King") shrink to stay under their tile
            {
                float room = _slots[i].rect.width + Gap;
                while (_names[i].fontSize > 18 && _names[i].preferredWidth > room) _names[i].fontSize -= 2;
            }
        }

        /// <summary>Opens the popup (a new wave, or a tap on the badge). It stays until tapped.</summary>
        public void Expand()
        {
            _box.gameObject.SetActive(true);
            _panel.anchoredPosition = _panelHome;
            PlacePanel();
            SetDim(0.55f);
            Badge.gameObject.SetActive(false);
            transform.SetAsLastSibling(); // an overlay: over the threat line, the bag and the tutorial bubble
            _shrink = -1f;
        }

        /// <summary>Folds the popup into its corner badge now (a tap on it).</summary>
        public void CloseTap()
        {
            if (!_box.gameObject.activeSelf || _shrink >= 0f) return;
            _shrink = 0f;
            if (Juice.ReduceMotion) Collapse();
        }

        /// <summary>M44: shut at once, no fold and no Folded event (the kit choice comes before the wave preview).</summary>
        public void Shut()
        {
            _shrink = -1f;
            _box.gameObject.SetActive(false);
            Badge.gameObject.SetActive(true);
        }

        void Collapse()
        {
            _shrink = -1f;
            _box.gameObject.SetActive(false);
            Badge.gameObject.SetActive(true);
            Folded?.Invoke();
        }

        void SetDim(float a)
        {
            var c = _dim.color; c.a = a; _dim.color = c;
        }

        /// <summary>
        /// M55 (user's pick "Nảy lắc"): every <see cref="TagBeat"/> s a NEW tag swings and swells for <see cref="TagWobble"/> s.
        /// Returns the tilt in degrees and the scale.
        /// </summary>
        public static float TagPose(float time, out float scale)
        {
            float u = (time % TagBeat) / TagWobble;
            if (u >= 1f) { scale = 1f; return 0f; }
            scale = 1f + 0.15f * Mathf.Sin(u * Mathf.PI);
            return 15f * Ease.Wobble(u, 2f);
        }
        public const float TagBeat = 1.4f, TagWobble = 0.6f;

        void WobbleTags()
        {
            float r = 0f, s = 1f;
            if (!Juice.ReduceMotion) r = TagPose(Time.unscaledTime, out s);
            var rot = Quaternion.Euler(0f, 0f, r);
            var sc = new Vector3(s, s, 1f);
            foreach (var t in _newTags)
                if (t != null && t.gameObject.activeInHierarchy) { t.rectTransform.localRotation = rot; t.rectTransform.localScale = sc; }
            if (_badgeNew != null && _badgeNew.gameObject.activeInHierarchy) { _badgeNew.rectTransform.localRotation = rot; _badgeNew.rectTransform.localScale = sc; }
        }

        void Update()
        {
            WobbleTags();
            if (!_box.gameObject.activeSelf || _shrink < 0f) return;
            _shrink += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(_shrink / ShrinkSeconds);
            if (t >= 1f) { Collapse(); return; }
            // Fly to the badge in the corner and shrink into it.
            float e = Ease.OutCubic(t);
            var badgeCentre = new Vector2(_x + _badgeW / 2f, -(_y + LayoutMath.BadgeHeight / 2f));
            _panel.anchoredPosition = Vector2.Lerp(_panelHome, badgeCentre, e);
            float home = _panel.sizeDelta.x > 0f ? Mathf.Min(1f, (_stageH - 2 * LayoutMath.Margin) / _panel.sizeDelta.y) : 1f;
            float target = _panel.sizeDelta.x > 0f ? _badgeW / _panel.sizeDelta.x : 0.2f, s = Mathf.Lerp(home, target, e);
            _panel.localScale = new Vector3(s, s, 1f);
            SetDim(0.55f * (1f - e));
        }
    }
}
