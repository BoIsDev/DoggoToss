using System;
using System.Collections.Generic;
using DoggoToss.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// M24 enemy collection (step 4, the Flow mockup): every enemy kind on a wooden board — the ones met in a battle in their
    /// cream card with picture and name, the others as dark cards with a silhouette and "???" — a "n/12 FOUND" bar, and a
    /// detail panel for the tapped card (big picture, what it does, HP / speed / armour / damage to Doggo).
    /// </summary>
    public sealed class CollectionScreen : MonoBehaviour
    {
        static readonly Color Ink = new Color32(0x5A, 0x34, 0x18, 0xFF);
        static readonly Color Shadow = new Color(0.17f, 0.11f, 0.07f, 1f);
        /// <summary>The mockup's 3 columns; wide screens (iPad) switch to 4 so the cards fill the board.</summary>
        int Columns = 3;

        sealed class CardView
        {
            public Button Button;
            /// <summary>The card frame (Button.image is unset while the screen is inactive: Awake has not run).</summary>
            public Image Frame;
            public Image Icon;
            public Text Name;
            public Outline Glow;
            public Text Question;
            public Image Lock;
            public char Code;
            public bool Known;
        }

        readonly List<CardView> _cards = new List<CardView>();
        Image _bg, _board, _plaque, _track, _fill, _detailBg, _detailIcon;
        Text _title, _found, _dName, _dText, _dStats;
        RectTransform _detail, _inner, _detailInner;
        Image _peek, _paw, _detailTag, _ring, _statsPill, _backIcon;
        Text _detailTagText, _backLabel, _menuLabel;
        int _selected;
        Func<Bootstrap> _boot;
        float _w, _h;

        /// <summary>M32 (review: two back buttons): the ◀ BACK pill is the one way back (kept under this name for callers).</summary>
        public Button BackButton => BackPill;
        Button _roundBack;
        /// <summary>M25 (mockup): ◀ BACK and MAIN MENU under the board (both return to Home: the collection opens from there).</summary>
        public Button BackPill { get; private set; }
        public Button MainMenuButton { get; private set; }
        public bool IsShown => gameObject.activeSelf;
        public int CardCount => _cards.Count;
        public Button Card(int i) => _cards[i].Button;
        public char CodeOf(int i) => _cards[i].Code;
        public bool IsKnown(int i) => _cards[i].Known;
        public string NameOf(int i) => _cards[i].Name.text;
        public string FoundLabel => _found.text;
        public Text FoundText => _found;
        public Text TitleText => _title;
        public string DetailName => _dName.text;
        public string DetailText => _dText.text;
        public string DetailStats => _dStats.text;
        public Text DetailStatsText => _dStats;
        public RectTransform DetailRect => _detail;
        /// <summary>The board's cream inset and the detail panel's inner frame (cards and the picture stay inside).</summary>
        public RectTransform BoardInnerRect => _inner;
        public RectTransform BoardRect => _board.rectTransform;
        public RectTransform TrackRect => _track.rectTransform;
        public RectTransform DetailInnerRect => _detailInner;
        public int SelectedIndex => _selected;
        public int ColumnCount => Columns;
        /// <summary>User playtest: a clear gold frame drawn on top of the selected card (the outline hid under its neighbours).</summary>
        public RectTransform SelectionFrame => _select.rectTransform;
        public bool SelectionFrameShown => _select.gameObject.activeSelf;
        Image _select;
        public bool IsHighlighted(int i) => i == _selected && _select != null && _select.gameObject.activeSelf;
        public RectTransform DetailIconRect => _detailIcon.rectTransform;

        public static CollectionScreen Create(Transform parent, Func<Bootstrap> boot, Action back)
        {
            var root = UiFactory.Rect("Collection", parent);
            var c = root.gameObject.AddComponent<CollectionScreen>();
            c._boot = boot;
            c._bg = UiFactory.Image("Meadow", root, Color.white, raycast: true) /* white: a tint would dye the art (M25: the sky came out green) */;
            c._bg.sprite = KitArt.Popup("home-bg") ?? KitArt.Meadow;
            c._board = UiFactory.Image("Board", root, ItemPalette.Background);
            var bs = KitArt.Popup("body");
            if (bs != null) UiSkin.Sliced(c._board, bs, BoardEdge);
            c._inner = UiFactory.Rect("Inner", root);
            c._plaque = Art(root, "Plaque", "map-plaque"); // M32 (review): the LEVEL SELECT plaque — the gears read as Settings
            c._title = Bold(c._plaque.transform, "Title", 52, Color.white);
            c._title.text = "COLLECTION";
            Outlined(c._title, 3f);
            c._peek = Art(root, "Shiba", "home-shiba"); // peeking over the banner's right end
            c._roundBack = UiFactory.Button("Back", root, "", Color.white, () => { c.Hide(); back(); }, out var bl);
            c._roundBack.gameObject.SetActive(false);
            bl.text = "";
            var backs = KitArt.Popup("btn-back-green") ?? KitArt.Popup("btn-back");
            if (backs != null) { c._roundBack.image.sprite = backs; c._roundBack.image.preserveAspect = true; }
            else bl.text = "<";

            c._track = UiFactory.Image("Track", root, new Color32(0x7A, 0x52, 0x30, 0xFF));
            UiSkin.Sliced(c._track, KitArt.Gui(KitGui.HpTrack), 22f);
            c._fill = UiFactory.Image("Fill", c._track.transform, new Color32(0xF2, 0xA0, 0x2E, 0xFF)); // orange, as in the mockup
            c._found = Bold(root, "Found", 34, Color.white); // M50 (user): styled like the COLLECTION title, centred
            Outlined(c._found, 3f);
            c._paw = Art(c._track.transform, "Paw", "paw-marker"); // rides on the end of the fill

            c._detail = UiFactory.Rect("Detail", root);
            c._detailBg = UiFactory.Image("Bg", c._detail, ItemPalette.Background, raycast: true);
            var ds = KitArt.Popup("col-detail");
            if (ds != null) UiSkin.Sliced(c._detailBg, ds, 40f);
            UiFactory.Stretch(c._detailBg.rectTransform);
            c._detailInner = UiFactory.Rect("Inner", c._detail);
            c._ring = Art(c._detail, "Ring", "col-card"); // the portrait's frame (same wooden card as the grid)
            c._ring.preserveAspect = false;
            var dholder = UiFactory.Rect("IconHolder", c._detail); // the holder keeps the place; the icon mirrors about its centre
            c._detailIcon = UiFactory.Image("Icon", dholder, Color.white);
            UiFactory.Stretch(c._detailIcon.rectTransform);
            c._detailIcon.preserveAspect = true;
            c._detailIcon.raycastTarget = false;
            c._dName = Bold(c._detail, "Name", 42, Ink);
            c._dName.alignment = TextAnchor.MiddleLeft;
            c._dText = Bold(c._detail, "Text", 27, new Color32(0x7A, 0x52, 0x30, 0xFF));
            c._dText.fontStyle = FontStyle.Normal;
            c._dText.alignment = TextAnchor.UpperLeft;
            c._dText.horizontalOverflow = HorizontalWrapMode.Wrap;
            c._statsPill = UiFactory.Image("StatsPill", c._detail, new Color32(0xF6, 0xE7, 0xC8, 0xFF));
            var sp = KitArt.Popup("cream-pill");
            if (sp != null) UiSkin.Sliced(c._statsPill, sp, 34f);
            c._dStats = Bold(c._detail, "Stats", 25, Ink);
            c._dStats.alignment = TextAnchor.MiddleLeft;
            c._dStats.horizontalOverflow = HorizontalWrapMode.Overflow; // one line: FitStats shrinks it (M59)
            c._detailTag = UiFactory.Image("Tag", c._detail, new Color32(0xF6, 0xE7, 0xC8, 0xFF)); // "MONSTER DETAIL" on the top edge
            if (sp != null) UiSkin.Sliced(c._detailTag, sp, 34f);
            c._detailTagText = Bold(c._detailTag.transform, "Text", 28, Ink);
            c._detailTagText.text = "MONSTER DETAIL";
            UiFactory.Stretch(c._detailTagText.rectTransform);
            c.BackPill = ResultPanel.PillButton(root, "BackPill", "BACK", "button-green", () => { c.Hide(); back(); }, out c._backLabel);
            c._backIcon = Art(c.BackPill.transform, "Arrow", "icon-play");
            c._backIcon.rectTransform.localScale = new Vector3(-1f, 1f, 1f); // ◀
            c.MainMenuButton = ResultPanel.PillButton(root, "MainMenu", "MAIN MENU", "button-orange", () => { c.Hide(); back(); }, out c._menuLabel);
            root.gameObject.SetActive(false);
            return c;
        }

        static Image Art(Transform parent, string name, string sprite)
        {
            var img = UiFactory.Image(name, parent, Color.white);
            img.sprite = KitArt.Popup(sprite);
            img.preserveAspect = true;
            img.raycastTarget = false;
            img.enabled = img.sprite != null;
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

        /// <summary>Height, in screen px, of the board's wooden header band down to its stitched seam: the "body" sprite's
        /// 176-px top border is drawn <see cref="BoardEdge"/> px tall and its seam starts on row 128.</summary>
        public static float HeaderBand(float boardWidth) =>
            128f / 176f * Mathf.Min(BoardEdge, 0.5f * boardWidth);

        const float BoardEdge = 150f;
        /// <summary>From the cards' bottom to the board's: the wooden band, its stitched seam and a little cream (M59: the last row stood on the seam).</summary>
        const float BoardFoot = 144f;

        static void Outlined(Text t, float d)
        {
            var o = t.gameObject.AddComponent<Outline>();
            o.effectColor = Ink;
            o.effectDistance = new Vector2(d, -d);
        }

        /// <summary>Builds the cards once, from the balance's kinds (summoned children are not kinds of their own).</summary>
        void EnsureCards(BalanceDef b)
        {
            if (_cards.Count > 0) return;
            foreach (var e in b.Enemies)
            {
                if (e.IsSummon || Levels.IsHidden(e.Code)) continue; // M51: hidden kinds never show up, so no card
                var cv = new CardView { Code = e.Code };
                int index = _cards.Count;
                cv.Button = UiFactory.Button("Card" + e.Code, transform, "", Color.white, () => Select(index), out var l);
                l.text = "";
                cv.Frame = cv.Button.GetComponent<Image>();
                cv.Button.targetGraphic = cv.Frame;
                var holder = UiFactory.Rect("IconHolder", cv.Button.transform);
                cv.Icon = UiFactory.Image("Icon", holder, Color.white);
                UiFactory.Stretch(cv.Icon.rectTransform);
                cv.Icon.preserveAspect = true;
                cv.Icon.raycastTarget = false;
                cv.Name = Bold(cv.Button.transform, "Name", 24, Ink);
                var no = cv.Name.gameObject.AddComponent<Outline>(); // readable over the frame's wood too (review M24)
                no.effectColor = new Color(1f, 0.96f, 0.88f, 1f);
                no.effectDistance = new Vector2(2f, -2f);
                cv.Glow = cv.Frame.gameObject.AddComponent<Outline>(); // the selected card (review M24)
                cv.Glow.effectColor = new Color32(0xFF, 0xD2, 0x2E, 0xFF);
                cv.Glow.effectDistance = new Vector2(7f, -7f);
                cv.Glow.enabled = false;
                cv.Question = Bold(cv.Button.transform, "Question", 72, new Color(1f, 0.95f, 0.85f, 0.95f)); // "?" over an unknown one
                cv.Question.text = "?";
                var qo = cv.Question.gameObject.AddComponent<Outline>();
                qo.effectColor = Ink;
                qo.effectDistance = new Vector2(3f, -3f);
                cv.Lock = Art(cv.Button.transform, "Lock", "map-lock");
                _cards.Add(cv);
            }
            _select = UiFactory.Image("Selected", transform, Color.white);
            _select.sprite = KitArt.Popup("select-frame");
            if (_select.sprite != null) UiSkin.Sliced(_select, _select.sprite, 60f); // a thick gold rim: easy to see
            else _select.color = new Color32(0xFF, 0xCE, 0x2E, 0x80);
            _select.raycastTarget = false;
            _select.gameObject.SetActive(false);
            _detail.SetAsLastSibling();
        }

        public void Layout(float width, float height)
        {
            _w = width; _h = height;
            UiFactory.Place((RectTransform)transform, 0f, 0f, width, height);
            var ms = _bg.sprite;
            float aspect = ms != null ? ms.rect.width / ms.rect.height : 0.5625f;
            var full = UiFactory.FullScreen(transform.parent, width, height); // M59: over the notch bands too
            float bw = Mathf.Max(full.width, full.height * aspect), bh = bw / aspect;
            UiFactory.Place(_bg.rectTransform, full.center.x - bw / 2f, full.y, bw, bh);

            float m = LayoutMath.Margin;
            // M32 (review): the LEVEL SELECT plaque, one back button (the pill), the grid centred and the board hugging it; the
            // room left goes to the detail panel.
            float pw = Mathf.Min(width * 0.58f, 560f), ph = pw * 233f / 534f;
            UiFactory.Place(_plaque.rectTransform, (width - pw) / 2f, m, pw, ph);
            WavePreviewPanel.OnPlank(_title.rectTransform, ph);
            _title.fontSize = Mathf.RoundToInt(ph * 0.26f);
            while (_title.fontSize > 14 && _title.preferredWidth > pw * 0.78f) _title.fontSize -= 2;
            float pk = Mathf.Min(ph * 0.95f, m + ph * 0.62f - 4f), pkw = pk * 337f / 430f; // the Shiba sits on the plaque's right end
            UiFactory.Place(_peek.rectTransform, Mathf.Min(width - m - pkw, (width + pw) / 2f - pkw * 0.45f), m + ph * 0.62f - pk, pkw, pk);

            float btnH = Mathf.Min(100f, height * 0.06f), buttonsY = height - m - btnH;
            float boardTop = m + ph + 4f, ix = m + 60f, iw = width - 2 * m - 120f, iy = boardTop + 70f;
            float y = iy + 6f;
            // M50 (user): "n/12 FOUND" as big as the title (white, ink outline), centred on the whole board.
            float boardW = width - 2 * m;
            _found.fontSize = Mathf.RoundToInt(_title.fontSize * 0.9f);
            while (_found.fontSize > 14 && _found.preferredWidth > boardW - 40f) _found.fontSize -= 2;
            float fh = _found.fontSize + 16f;
            // M50b (user: "vẫn bị lệch"): centred in the board's wooden header band, not across its stitched seam.
            float band = HeaderBand(boardW);
            UiFactory.Place(_found.rectTransform, m, boardTop + (band - fh) / 2f, boardW, fh);
            y = boardTop + band + 22f; // the progress bar sits just under the seam
            UiFactory.Place(_track.rectTransform, ix + 20f, y, iw - 40f, 32f);
            y += 54f;
            PlaceFill();

            float gap = 18f, dhMin = Mathf.Min(300f, height * 0.16f);
            float gridRoom = Mathf.Max(0f, buttonsY - 18f - dhMin - 30f - BoardFoot - y); // above the panel and the board's bottom band
            // 3 columns (the mockup) unless 4 give clearly bigger cards (wide screens such as an iPad).
            Columns = 3;
            float best = 0f;
            for (int tryCols = 3; tryCols <= 4; tryCols++)
            {
                int tr = Mathf.Max(1, (_cards.Count + tryCols - 1) / tryCols);
                float size = Mathf.Min((iw - (tryCols - 1) * gap) / tryCols, (gridRoom - (tr - 1) * gap) / (tr * 1.05f));
                if (best <= 0f || size > best * 1.1f) { best = size; Columns = tryCols; }
            }
            int rows = Mathf.Max(1, (_cards.Count + Columns - 1) / Columns);
            if (gridRoom < (rows - 1) * gap) gap = 0f; // review M32: tiny / landscape windows — no gaps eating the panel's room
            float card = Mathf.Max(0f, Mathf.Min((iw - (Columns - 1) * gap) / Columns, (gridRoom - (rows - 1) * gap) / (rows * 1.05f)));
            float cardH = card * 1.05f, gridW = Columns * card + (Columns - 1) * gap, x0 = ix + (iw - gridW) / 2f;
            float gridBottom = y + rows * cardH + (rows - 1) * gap;
            float boardBottom = gridBottom + BoardFoot, detailY = boardBottom + 30f;
            float dh = Mathf.Max(0f, Mathf.Min(420f, buttonsY - 18f - detailY));
            UiFactory.Place(_board.rectTransform, m, boardTop, width - 2 * m, boardBottom - boardTop);
            UiFactory.Place(_inner, ix, iy, iw, Mathf.Max(0f, boardBottom - BoardFoot - iy));
            for (int i = 0; i < _cards.Count; i++)
            {
                int r = i / Columns, c = i % Columns;
                var cv = _cards[i];
                UiFactory.Place((RectTransform)cv.Button.transform, x0 + c * (card + gap), y + r * (cardH + gap), card, cardH);
                UiFactory.Place((RectTransform)cv.Icon.rectTransform.parent, card * 0.2f, cardH * 0.12f, card * 0.6f, cardH * 0.46f);
                UiFactory.Place(cv.Name.rectTransform, card * 0.1f, cardH * 0.6f, card * 0.8f, cardH * 0.14f); // on the cream, clear of the rim
                cv.Name.fontSize = Mathf.RoundToInt(Mathf.Clamp(card * 0.11f, 16f, 30f));
                UiFactory.Place(cv.Question.rectTransform, 0f, cardH * 0.08f, card, cardH * 0.5f);
                cv.Question.fontSize = Mathf.RoundToInt(card * 0.34f);
                UiFactory.Place(cv.Lock.rectTransform, card * 0.74f, cardH * 0.7f, card * 0.15f, card * 0.18f);
            }

            float dw = width - 2 * m;
            UiFactory.Place(_detail, m, detailY, dw, dh);
            float tagW = Mathf.Min(dw * 0.5f, 420f), tagH = 66f;
            UiFactory.Place(_detailTag.rectTransform, (dw - tagW) / 2f, -tagH * 0.5f, tagW, tagH);
            float pillW = (dw - 30f) / 2f;
            UiFactory.Place((RectTransform)BackPill.transform, m, buttonsY, pillW, btnH);
            UiFactory.Place((RectTransform)MainMenuButton.transform, m + pillW + 30f, buttonsY, pillW, btnH);
            ResultPanel.GroupPill(_backLabel, _backIcon, 38, 0.52f, mirrored: true); // M59: the flipped arrow hung on the pill's edge
            const float frame = 50f; // col-detail's wooden border + its inner line
            UiFactory.Place(_detailInner, frame, frame, Mathf.Max(0f, dw - 2 * frame), Mathf.Max(0f, dh - 2 * frame));
            float ip = frame + 8f, icon = Mathf.Max(0f, dh - 2 * ip);
            UiFactory.Place((RectTransform)_detailIcon.rectTransform.parent, ip + icon * 0.14f, ip + icon * 0.1f, icon * 0.72f, icon * 0.66f);
            UiFactory.Place(_ring.rectTransform, ip, ip - icon * 0.02f, icon, icon * 1.04f);
            float tx = ip + icon + 24f, tw = Mathf.Max(0f, dw - tx - ip), th = Mathf.Max(0f, dh - 2 * ip);
            UiFactory.Place(_dName.rectTransform, tx, ip, tw, th * 0.32f);
            UiFactory.Place(_dText.rectTransform, tx, ip + th * 0.34f, tw, th * 0.4f);
            UiFactory.Place(_dStats.rectTransform, tx + 22f, ip + th * 0.74f, tw - 44f, th * 0.26f);
            UiFactory.Place(_statsPill.rectTransform, tx, ip + th * 0.7f, tw, th * 0.34f);
            // Sizes follow the panel (short screens shrink it): name, two lines of text, one line of stats.
            _dName.fontSize = Mathf.RoundToInt(Mathf.Clamp(th * 0.32f * 0.78f, 12f, 42f));
            _dText.fontSize = Mathf.RoundToInt(Mathf.Clamp(th * 0.4f / 2.7f, 10f, 27f));
            _statsSize = Mathf.RoundToInt(Mathf.Clamp(th * 0.24f * 0.72f, 10f, 25f));
            FitStats();
            FitNames();
            PlaceSelection();
        }

        int _statsSize = 25;

        /// <summary>M59: an armoured enemy's longer line shrinks to stay on one row of its tag.</summary>
        void FitStats()
        {
            float room = _dStats.rectTransform.sizeDelta.x;
            _dStats.fontSize = _statsSize;
            while (room > 0f && _dStats.fontSize > 8 && _dStats.preferredWidth > room) _dStats.fontSize -= 1;
        }

        /// <summary>The gold frame sits over the selected card (a little bigger) and above every other card.</summary>
        void PlaceSelection()
        {
            if (_select == null || _selected < 0 || _selected >= _cards.Count) return;
            var card = (RectTransform)_cards[_selected].Button.transform;
            float grow = card.sizeDelta.x * 0.13f;
            UiFactory.Place(_select.rectTransform, card.anchoredPosition.x - grow, -card.anchoredPosition.y - grow,
                card.sizeDelta.x + 2 * grow, card.sizeDelta.y + 2 * grow);
            _select.gameObject.SetActive(true);
            _select.transform.SetSiblingIndex(_detail.GetSiblingIndex()); // above the cards, under the detail panel and buttons
        }

        void PlaceFill()
        {
            int known = 0;
            foreach (var cv in _cards) if (cv.Known) known++;
            float t = _cards.Count > 0 ? (float)known / _cards.Count : 0f;
            var tr = _track.rectTransform.sizeDelta;
            float fw = Mathf.Max(0f, (tr.x - 12f) * t);
            UiFactory.Place(_fill.rectTransform, 6f, 6f, fw, tr.y - 12f);
            float pz = tr.y * 1.6f;
            UiFactory.Place(_paw.rectTransform, 6f + fw - pz / 2f, -pz * 0.3f, pz, pz); // the paw marks how far the book is filled
        }

        void FitNames()
        {
            foreach (var cv in _cards)
            {
                var r = cv.Name.rectTransform.rect;
                while (cv.Name.fontSize > 10 && r.width > 0f && (cv.Name.preferredWidth > r.width || cv.Name.preferredHeight > r.height))
                    cv.Name.fontSize -= 1;
            }
        }

        public void Show()
        {
            var boot = _boot();
            EnsureCards(boot.Balance);
            int known = 0;
            foreach (var cv in _cards)
            {
                cv.Known = boot.Settings.HasSeen(cv.Code);
                if (cv.Known) known++;
                var frame = KitArt.Popup(cv.Known ? "col-card" : "col-card-locked");
                if (frame != null) { cv.Frame.sprite = frame; cv.Frame.color = Color.white; }
                else cv.Frame.color = cv.Known ? ItemPalette.Background : new Color32(0x6A, 0x48, 0x30, 0xFF);
                cv.Icon.sprite = cv.Known ? GameArt.Enemy(cv.Code) : GameArt.EnemyFlash(cv.Code) ?? GameArt.Enemy(cv.Code);
                cv.Icon.color = cv.Known ? Color.white : Shadow;
                cv.Icon.rectTransform.localScale = new Vector3(EnemyLook.Mirror(cv.Code) ? -1f : 1f, 1f, 1f);
                cv.Name.text = cv.Known ? boot.Balance.Enemy(cv.Code).Name : "???";
                cv.Name.color = cv.Known ? Ink : new Color32(0xF0, 0xE0, 0xC8, 0xFF);
                cv.Question.gameObject.SetActive(!cv.Known);
                cv.Lock.gameObject.SetActive(!cv.Known && cv.Lock.sprite != null);
            }
            _found.text = $"{known}/{_cards.Count} FOUND";
            if (_w > 0f) Layout(_w, _h);
            int first = 0;
            for (int i = 0; i < _cards.Count; i++) if (_cards[i].Known) { first = i; break; }
            Select(first);
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            ScreenFade.In(gameObject); // M35
        }

        public void Hide() => gameObject.SetActive(false);

        void Select(int index)
        {
            _selected = index;
            for (int i = 0; i < _cards.Count; i++) _cards[i].Glow.enabled = false; // replaced by the frame on top
            var cv = _cards[index];
            PlaceSelection();
            var boot = _boot();
            _detailIcon.sprite = cv.Icon.sprite;
            _detailIcon.color = cv.Icon.color;
            _detailIcon.rectTransform.localScale = cv.Icon.rectTransform.localScale;
            if (!cv.Known)
            {
                _dName.text = "???";
                _dText.text = "Not met yet — it shows up in a later wave. Meet it in a battle to fill this page.";
                _dStats.text = "";
                _statsPill.gameObject.SetActive(false);
                return;
            }
            _statsPill.gameObject.SetActive(true);
            var e = boot.Balance.Enemy(cv.Code);
            _dName.text = e.Name;
            string hint = EnemyHints.For(cv.Code);
            _dText.text = hint.Length > 0 ? char.ToUpperInvariant(hint[0]) + hint.Substring(1) + "." : "A plain monster: toss it back home.";
            var inv = System.Globalization.CultureInfo.InvariantCulture; // "x1.3" on every phone, not "x1,3" (review M24)
            string hp = e.FixedHp > 0 ? e.FixedHp.ToString(inv) : "x" + e.HpFactor.ToString("0.##", inv);
            _dStats.text = $"HP: {hp} | SPEED: x{e.SpeedFactor.ToString("0.##", inv)}" + (e.Armor > 0 ? $" | ARMOR: {e.Armor}" : "") + $" | DMG: {e.LeakDamage}";
            FitStats();
        }
    }
}
