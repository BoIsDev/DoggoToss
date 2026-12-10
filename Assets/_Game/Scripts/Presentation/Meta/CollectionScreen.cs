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
        const int Columns = 3; // the mockup's 3 columns: bigger cards, readable names

        sealed class CardView
        {
            public Button Button;
            /// <summary>The card frame (Button.image is unset while the screen is inactive: Awake has not run).</summary>
            public Image Frame;
            public Image Icon;
            public Text Name;
            public char Code;
            public bool Known;
        }

        readonly List<CardView> _cards = new List<CardView>();
        Image _bg, _board, _plaque, _track, _fill, _detailBg, _detailIcon;
        Text _title, _found, _dName, _dText, _dStats;
        RectTransform _detail;
        Func<Bootstrap> _boot;
        float _w, _h;

        public Button BackButton { get; private set; }
        public bool IsShown => gameObject.activeSelf;
        public int CardCount => _cards.Count;
        public Button Card(int i) => _cards[i].Button;
        public char CodeOf(int i) => _cards[i].Code;
        public bool IsKnown(int i) => _cards[i].Known;
        public string NameOf(int i) => _cards[i].Name.text;
        public string FoundLabel => _found.text;
        public string DetailName => _dName.text;
        public string DetailText => _dText.text;
        public string DetailStats => _dStats.text;
        public RectTransform DetailRect => _detail;
        public RectTransform DetailIconRect => _detailIcon.rectTransform;

        public static CollectionScreen Create(Transform parent, Func<Bootstrap> boot, Action back)
        {
            var root = UiFactory.Rect("Collection", parent);
            var c = root.gameObject.AddComponent<CollectionScreen>();
            c._boot = boot;
            c._bg = UiFactory.Image("Meadow", root, new Color32(0x9C, 0xD8, 0x6A, 0xFF), raycast: true);
            c._bg.sprite = KitArt.Meadow;
            c._board = UiFactory.Image("Board", root, ItemPalette.Background);
            var bs = KitArt.Popup("body");
            if (bs != null) UiSkin.Sliced(c._board, bs, 150f);
            c._plaque = Art(root, "Plaque", "map-plaque");
            c._title = Bold(c._plaque.transform, "Title", 52, Color.white);
            c._title.text = "COLLECTION";
            Outlined(c._title, 3f);
            c.BackButton = UiFactory.Button("Back", root, "", Color.white, () => { c.Hide(); back(); }, out var bl);
            bl.text = "";
            var backs = KitArt.Popup("btn-back");
            if (backs != null) { c.BackButton.image.sprite = backs; c.BackButton.image.preserveAspect = true; }
            else bl.text = "<";

            c._track = UiFactory.Image("Track", root, new Color32(0x7A, 0x52, 0x30, 0xFF));
            UiSkin.Sliced(c._track, KitArt.Gui(KitGui.HpTrack), 22f);
            c._fill = UiFactory.Image("Fill", c._track.transform, new Color32(0x6C, 0xC0, 0x3C, 0xFF));
            c._found = Bold(root, "Found", 34, Ink);

            c._detail = UiFactory.Rect("Detail", root);
            c._detailBg = UiFactory.Image("Bg", c._detail, ItemPalette.Background, raycast: true);
            var ds = KitArt.Popup("col-detail");
            if (ds != null) UiSkin.Sliced(c._detailBg, ds, 40f);
            UiFactory.Stretch(c._detailBg.rectTransform);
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
            c._dStats = Bold(c._detail, "Stats", 25, Ink);
            c._dStats.alignment = TextAnchor.MiddleLeft;
            c._dStats.horizontalOverflow = HorizontalWrapMode.Wrap;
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
                if (e.IsSummon) continue;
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
                _cards.Add(cv);
            }
            _detail.SetAsLastSibling();
        }

        public void Layout(float width, float height)
        {
            _w = width; _h = height;
            UiFactory.Place((RectTransform)transform, 0f, 0f, width, height);
            var ms = _bg.sprite;
            float aspect = ms != null ? ms.rect.width / ms.rect.height : 0.5625f;
            float bw = Mathf.Max(width, height * aspect), bh = bw / aspect;
            UiFactory.Place(_bg.rectTransform, (width - bw) / 2f, 0f, bw, bh);

            float m = LayoutMath.Margin;
            float back = Mathf.Min(130f, width * 0.13f);
            UiFactory.Place((RectTransform)BackButton.transform, m, m, back, back);
            float pw = Mathf.Min(width * 0.62f, 600f), ph = pw * 233f / 534f;
            UiFactory.Place(_plaque.rectTransform, (width - pw) / 2f, m, pw, ph);
            WavePreviewPanel.OnPlank(_title.rectTransform, ph);

            float boardTop = m + ph - 10f, dh = Mathf.Min(320f, height * 0.18f), boardBottom = height - m - dh - 16f;
            UiFactory.Place(_board.rectTransform, m, boardTop, width - 2 * m, boardBottom - boardTop);
            float pad = 70f, y = boardTop + 60f;
            UiFactory.Place(_found.rectTransform, pad, y, width - 2 * pad, 44f);
            y += 50f;
            UiFactory.Place(_track.rectTransform, pad + 40f, y, width - 2 * pad - 80f, 34f);
            y += 58f;
            PlaceFill();

            int rows = Mathf.Max(1, (_cards.Count + Columns - 1) / Columns);
            float gap = 18f, inner = width - 2 * pad;
            float card = Mathf.Min((inner - (Columns - 1) * gap) / Columns, (boardBottom - 70f - y - (rows - 1) * gap) / (rows * 1.05f));
            float cardH = card * 1.05f, gridW = Columns * card + (Columns - 1) * gap, x0 = (width - gridW) / 2f;
            for (int i = 0; i < _cards.Count; i++)
            {
                int r = i / Columns, c = i % Columns;
                var cv = _cards[i];
                UiFactory.Place((RectTransform)cv.Button.transform, x0 + c * (card + gap), y + r * (cardH + gap), card, cardH);
                UiFactory.Place((RectTransform)cv.Icon.rectTransform.parent, card * 0.18f, cardH * 0.12f, card * 0.64f, cardH * 0.56f);
                UiFactory.Place(cv.Name.rectTransform, card * 0.06f, cardH * 0.7f, card * 0.88f, cardH * 0.16f);
                cv.Name.fontSize = Mathf.RoundToInt(Mathf.Clamp(card * 0.12f, 18f, 32f));
            }

            float dw = width - 2 * m;
            UiFactory.Place(_detail, m, height - m - dh, dw, dh);
            float ip = 44f, icon = dh - 2 * ip;
            UiFactory.Place((RectTransform)_detailIcon.rectTransform.parent, ip, ip, icon, icon);
            float tx = ip + icon + 24f, tw = dw - tx - ip;
            UiFactory.Place(_dName.rectTransform, tx, dh * 0.14f, tw, dh * 0.22f);
            UiFactory.Place(_dText.rectTransform, tx, dh * 0.38f, tw, dh * 0.3f);
            UiFactory.Place(_dStats.rectTransform, tx, dh * 0.66f, tw, dh * 0.2f);
            FitNames();
        }

        void PlaceFill()
        {
            int known = 0;
            foreach (var cv in _cards) if (cv.Known) known++;
            float t = _cards.Count > 0 ? (float)known / _cards.Count : 0f;
            var tr = _track.rectTransform.sizeDelta;
            UiFactory.Place(_fill.rectTransform, 6f, 6f, Mathf.Max(0f, (tr.x - 12f) * t), tr.y - 12f);
        }

        void FitNames()
        {
            foreach (var cv in _cards)
            {
                float room = cv.Name.rectTransform.rect.width;
                while (cv.Name.fontSize > 10 && room > 0f && cv.Name.preferredWidth > room) cv.Name.fontSize -= 1;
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
            }
            _found.text = $"{known}/{_cards.Count} FOUND";
            if (_w > 0f) Layout(_w, _h);
            int first = 0;
            for (int i = 0; i < _cards.Count; i++) if (_cards[i].Known) { first = i; break; }
            Select(first);
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
        }

        public void Hide() => gameObject.SetActive(false);

        void Select(int index)
        {
            var cv = _cards[index];
            var boot = _boot();
            _detailIcon.sprite = cv.Icon.sprite;
            _detailIcon.color = cv.Icon.color;
            _detailIcon.rectTransform.localScale = cv.Icon.rectTransform.localScale;
            if (!cv.Known)
            {
                _dName.text = "???";
                _dText.text = "Not met yet — it shows up in a later wave. Meet it in a battle to fill this page.";
                _dStats.text = "";
                return;
            }
            var e = boot.Balance.Enemy(cv.Code);
            _dName.text = e.Name;
            string hint = EnemyHints.For(cv.Code);
            _dText.text = hint.Length > 0 ? char.ToUpperInvariant(hint[0]) + hint.Substring(1) + "." : "A plain monster: toss it back home.";
            string hp = e.FixedHp > 0 ? e.FixedHp.ToString() : "x" + e.HpFactor.ToString("0.##");
            _dStats.text = $"HP {hp} · SPEED x{e.SpeedFactor:0.##}" + (e.Armor > 0 ? $" · ARMOR {e.Armor}" : "") + $" · DAMAGE {e.LeakDamage}";
        }
    }
}
