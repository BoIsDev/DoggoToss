using System;
using System.Collections.Generic;
using DoggoToss.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// M44: "CHOOSE YOUR KIT" — a run on levels 2–5 starts by picking one of three start kits. The popups' wood frame;
    /// one cream card per kit (its bag items, + its stash item, name and one line), tapped to choose. No close button:
    /// the run cannot start without a kit (Back goes Home, and the popup is still there on PLAY).
    /// </summary>
    public sealed class KitPopup : MonoBehaviour
    {
        static readonly Color Ink = new Color32(0x5A, 0x34, 0x18, 0xFF);
        const int Cards = 3;
        public const float RowH = 190f, RowGap = 16f, LineH = 56f;

        RectTransform _panel;
        Image _body, _plaque;
        Text _title, _line, _hint;
        readonly Button[] _cards = new Button[Cards];
        readonly Text[] _names = new Text[Cards], _blurbs = new Text[Cards];
        readonly Image[][] _icons = new Image[Cards][];
        readonly Text[] _plus = new Text[Cards];
        Action<int> _chosen;
        float _w, _h;

        public bool IsShown => gameObject.activeSelf;
        public Button Card(int i) => _cards[i];
        public Text Name(int i) => _names[i];
        public Text Blurb(int i) => _blurbs[i];
        public RectTransform Panel => _panel;
        public Text Title => _title;
        /// <summary>The cream body (the cards must sit inside its side borders).</summary>
        public RectTransform Body => _body.rectTransform;

        public static KitPopup Create(Transform parent)
        {
            var dim = UiFactory.Image("KitPopup", parent, new Color(0f, 0f, 0f, 0.55f), raycast: true);
            UiFactory.Stretch(dim.rectTransform);
            DimBleed.Add(dim);
            var k = dim.gameObject.AddComponent<KitPopup>();
            k._panel = UiFactory.Rect("Panel", dim.transform);
            k._body = UiFactory.Image("Body", k._panel, ItemPalette.Background, raycast: true);
            PopupFrame.Skin(k._body);
            k._plaque = UiFactory.Image("Plaque", k._panel, Color.white);
            k._plaque.sprite = KitArt.Popup("map-plaque");
            k._plaque.preserveAspect = true;
            k._plaque.enabled = k._plaque.sprite != null;
            k._title = UiFactory.Text("Title", k._plaque.transform, "CHOOSE YOUR KIT", 44, TextAnchor.MiddleCenter, Color.white);
            k._title.fontStyle = FontStyle.Bold;
            Outlined(k._title, Ink);
            k._line = UiFactory.Text("Line", k._panel, "", 32, TextAnchor.MiddleCenter, Ink);
            k._line.fontStyle = FontStyle.Bold;
            var cream = KitArt.Popup("cream-pill");
            for (int i = 0; i < Cards; i++)
            {
                int index = i;
                k._cards[i] = UiFactory.Button($"Kit{i}", k._panel, "", Color.white, () => k.Choose(index), out var label);
                label.gameObject.SetActive(false);
                if (cream != null) UiSkin.Sliced(k._cards[i].image, cream, 40f);
                else k._cards[i].image.color = new Color32(0xF6, 0xE7, 0xC8, 0xFF);
                k._icons[i] = new Image[3];
                for (int j = 0; j < 3; j++)
                {
                    var icon = UiFactory.Image($"Item{j}", k._cards[i].transform, Color.white);
                    icon.preserveAspect = true;
                    k._icons[i][j] = icon;
                }
                k._plus[i] = UiFactory.Text("Plus", k._cards[i].transform, "+", 40, TextAnchor.MiddleCenter, Ink);
                k._plus[i].fontStyle = FontStyle.Bold;
                k._names[i] = UiFactory.Text("Name", k._cards[i].transform, "", 36, TextAnchor.LowerLeft, Ink);
                k._names[i].fontStyle = FontStyle.Bold;
                k._names[i].horizontalOverflow = HorizontalWrapMode.Overflow;
                k._blurbs[i] = UiFactory.Text("Blurb", k._cards[i].transform, "", 26, TextAnchor.UpperLeft, new Color32(0x7A, 0x4A, 0x22, 0xFF));
                k._blurbs[i].resizeTextForBestFit = true;
                k._blurbs[i].resizeTextMinSize = 18;
                k._blurbs[i].resizeTextMaxSize = 26;
                k._blurbs[i].verticalOverflow = VerticalWrapMode.Truncate; // M49: best fit never shrinks text allowed to overflow
            }
            k._hint = UiFactory.Text("Hint", k._panel, "Tap a kit to start", 30, TextAnchor.MiddleCenter, Color.white);
            k._hint.fontStyle = FontStyle.Bold;
            Outlined(k._hint, Ink);
            dim.gameObject.SetActive(false);
            return k;
        }

        static void Outlined(Text t, Color ink)
        {
            var o = t.gameObject.AddComponent<Outline>();
            o.effectColor = ink;
            o.effectDistance = new Vector2(3f, -3f);
        }

        public void Layout(float width, float height)
        {
            _w = width; _h = height;
            float w = Mathf.Min(width - 2 * LayoutMath.Margin, 760f), ph = 150f, lift = ph * 0.55f;
            float content = 12f + LineH + 12f + Cards * RowH + (Cards - 1) * RowGap + 8f;
            float bh = PopupFrame.BodyHeight(content);
            UiFactory.Place(_panel, (width - w) / 2f, Mathf.Max(0f, (height - bh - lift) / 2f), w, bh + lift);
            UiFactory.Place(_body.rectTransform, 0f, lift, w, bh);
            float pw = ph * 534f / 233f;
            UiFactory.Place(_plaque.rectTransform, (w - pw) / 2f, 0f, pw, ph);
            WavePreviewPanel.OnPlank(_title.rectTransform, ph);
            // One line on the plank (it wrapped at 44): shrink to the plank's face.
            _title.horizontalOverflow = HorizontalWrapMode.Overflow;
            _title.fontSize = 44;
            while (_title.fontSize > 24 && _title.preferredWidth > pw * 0.8f) _title.fontSize -= 1;
            float y = lift + PopupFrame.Top + 12f;
            UiFactory.Place(_line.rectTransform, 60f, y, w - 120f, LineH);
            y += LineH + 12f;
            float side = 56f, rw = w - 2 * side;
            const float pad = 22f, big = 104f, small = 76f, plusW = 30f;
            for (int i = 0; i < Cards; i++)
            {
                UiFactory.Place((RectTransform)_cards[i].transform, side, y, rw, RowH);
                float x = pad, iy = (RowH - big) / 2f;
                PlaceIcon(i, 0, x, iy, big, small);
                x += big + 6f;
                PlaceIcon(i, 1, x, iy, big, small);
                x += big;
                UiFactory.Place(_plus[i].rectTransform, x, (RowH - big) / 2f, plusW, big);
                x += plusW;
                UiFactory.Place(_icons[i][2].rectTransform, x, (RowH - small) / 2f, small, small);
                x += small + pad;
                float tw = rw - x - pad;
                UiFactory.Place(_names[i].rectTransform, x, pad, tw, RowH * 0.42f - pad + 6f);
                FitName(_names[i], tw);
                UiFactory.Place(_blurbs[i].rectTransform, x, RowH * 0.42f + 10f, tw, RowH * 0.58f - pad - 10f);
                y += RowH + RowGap;
            }
            float by = PopupFrame.ButtonY(lift, bh);
            UiFactory.Place(_hint.rectTransform, side, by, rw, PopupFrame.ButtonH);
        }

        readonly bool[,] _single = new bool[Cards, 3];

        /// <summary>A bag toy in its slot. M59: a one-cell toy is drawn like the stash one, or the ball dwarfed the boomerang.</summary>
        void PlaceIcon(int card, int item, float x, float y, float slot, float small)
        {
            float s = _single[card, item] ? small : slot * 0.88f; // a two-cell toy fills its slot: air before the +
            UiFactory.Place(_icons[card][item].rectTransform, x + (slot - s) / 2f, y + (slot - s) / 2f, s, s);
        }

        /// <summary>Shows the kits of a level; <paramref name="chosen"/> gets the tapped kit's index (once).</summary>
        public void Show(string line, BalanceDef balance, Action<int> chosen)
        {
            var kits = balance.StartKits;
            _chosen = chosen;
            _line.text = line;
            for (int i = 0; i < Cards; i++)
            {
                bool has = kits != null && i < kits.Count;
                _cards[i].gameObject.SetActive(has);
                if (!has) continue;
                var kit = kits[i];
                _names[i].text = kit.Name;
                _blurbs[i].text = kit.Blurb;
                for (int j = 0; j < 3; j++)
                {
                    string id = j < 2 ? (j < kit.Bag.Count ? kit.Bag[j].item : null) : (kit.Stash.Count > 0 ? kit.Stash[0] : null);
                    var sprite = id != null ? KitArt.Item(id, 1) : null;
                    _icons[i][j].sprite = sprite;
                    _icons[i][j].enabled = sprite != null;
                    _single[i, j] = id != null && balance.Item(id).Footprint.Cells.Count == 1;
                }
                _plus[i].enabled = kit.Stash.Count > 0;
            }
            if (_w > 0f) Layout(_w, _h);
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            PopIn.Play(_panel, GetComponent<Image>(), 0.55f);
        }

        /// <summary>One line: the name shrinks (36 down to 22) until it fits.</summary>
        static void FitName(Text t, float width)
        {
            t.fontSize = 36;
            while (t.fontSize > 22 && t.preferredWidth > width - 4f) t.fontSize -= 1;
        }

        public void Hide()
        {
            if (gameObject.activeSelf) PopOut.Play((RectTransform)transform, _panel, 0.55f); // M56: shrinks away
            gameObject.SetActive(false);
        }

        void Choose(int index)
        {
            var chosen = _chosen;
            _chosen = null;
            if (chosen == null) return;
            Hide();
            chosen(index);
        }
    }
}
