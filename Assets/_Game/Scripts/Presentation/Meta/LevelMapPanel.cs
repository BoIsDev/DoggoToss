using System;
using System.Collections.Generic;
using DoggoToss.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// M23 level map (step 4, the Flow "trail" mockup): a full-screen meadow with a dirt path; the five levels are gold
    /// coins along it (stone + padlock while locked), stars under the ones won, the level being played glowing with the
    /// Shiba sitting on it. A tap selects a level — the wooden panel at the bottom gives its name and twist — and PLAY
    /// starts it (the PLAYING level just carries on). The back arrow closes the map.
    /// M47: twenty levels, five to a page: the coins show one page (levels 1–5, 6–10 …); the ◀ ▶ arrows turn it and the
    /// subtitle names it. The map opens on the page of the level being played.
    /// </summary>
    public sealed class LevelMapPanel : MonoBehaviour
    {
        static readonly Color Ink = new Color32(0x5A, 0x34, 0x18, 0xFF);
        /// <summary>Where each level sits on the trail art (fractions of the 756x1344 picture, from its top-left).</summary>
        /// Measured on the dirt (its centre at each height), above the bottom panel and spaced so stars never touch the next coin (user: the coins sat off the path).
        /// Heights picked where the zig-zagging dirt puts each coin well to the side of the next one (M31: the Shiba sits on the
        /// current coin and must not cover the one above); x comes from PathAt.
        static readonly Vector2[] Spots = { new Vector2(0.545f, 0.71f), new Vector2(0.74f, 0.59f), new Vector2(0.26f, 0.47f), new Vector2(0.43f, 0.375f), new Vector2(0.66f, 0.27f) };

        public const int PerPage = 5;
        public static int PageCount => (Levels.Count + PerPage - 1) / PerPage;
        public static int PageOf(int level) => (Levels.Clamp(level) - 1) / PerPage;
        int _page;
        /// <summary>The page shown (0: levels 1–5).</summary>
        public int Page => _page;
        public Button PrevPage { get; private set; }
        public Button NextPage { get; private set; }
        /// <summary>The level on the coin <paramref name="slot"/> of the page shown.</summary>
        int LevelAt(int slot) => _page * PerPage + slot + 1;
        /// <summary>The coin showing <paramref name="level"/>; the map turns to its page first.</summary>
        Node NodeOf(int level)
        {
            if (PageOf(level) != _page) ShowPage(PageOf(level));
            return _nodes[level - 1 - _page * PerPage];
        }

        sealed class Node
        {
            public Button Button;
            public Text Number;
            public Image Lock, Halo, CurrentTag;
            public Image[] Stars;
            public bool Locked, Current;
            public int Lit;
        }

        readonly List<Node> _nodes = new List<Node>();
        RectTransform _root, _detail;
        Image _bg, _plaque, _shiba, _detailBg;
        Text _title, _subtitle, _twist, _playLabel, _starsText, _tagText;
        Image _starsChip, _starsIcon, _nameTag, _playIcon;
        Func<Bootstrap> _boot;
        float _lw, _lh, _t;

        public Button CloseX { get; private set; }
        public Button PlayButton { get; private set; }
        public RectTransform Panel => _root;
        public RectTransform TitleRect => _title.rectTransform;
        public int CardCount => _nodes.Count;
        public Button Card(int level) => NodeOf(level).Button;
        public bool IsLocked(int level) => NodeOf(level).Locked;
        public bool IsCurrent(int level) => NodeOf(level).Current;
        public int StarsLit(int level) => NodeOf(level).Lit;
        public int Selected { get; private set; } = 1;
        /// <summary>The level named on the panel's tag ("LEVEL 2: NIGHT FLYERS").</summary>
        public string DetailName => _tagText.text;
        public string PlayLabel => _playLabel.text;
        public RectTransform ShibaRect => _shiba.rectTransform;
        public RectTransform CoinRect(int level) => (RectTransform)NodeOf(level).Button.transform;
        public bool StarsShown(int level) => NodeOf(level).Stars[0].gameObject.activeSelf;
        /// <summary>The page's name under the title ("LEVELS 6-10").</summary>
        public string PageName => _subtitle.text;
        public bool CurrentTagShown { get { foreach (var n in _nodes) if (n.CurrentTag.gameObject.activeSelf) return true; return false; } }
        /// <summary>The area of a coin's three stars (tests).</summary>
        public RectTransform StarsRect(int level) => NodeOf(level).Stars[1].rectTransform;
        float _artTop, _artH, _artLeft, _artW;
        Image _sky, _ground;
        readonly Image[] _sides = new Image[2];

        /// <summary>The dirt's centre (fraction of the art's width) at each height (fraction of its height, 0.26..0.71 step 0.03), measured on map-trail.png.</summary>
        static readonly float[] PathX = { 0.635f, 0.70f, 0.675f, 0.57f, 0.40f, 0.30f, 0.24f, 0.26f, 0.37f, 0.505f, 0.63f, 0.74f, 0.76f, 0.745f, 0.685f, 0.545f };

        /// <summary>Where the dirt runs at a height of the art (user/M29: a coin squeezed vertically still sits on the path).</summary>
        static float PathAt(float yFrac)
        {
            float t = Mathf.Clamp((yFrac - 0.26f) / 0.03f, 0f, PathX.Length - 1.001f);
            int i = (int)t;
            return Mathf.Lerp(PathX[i], PathX[i + 1], t - i);
        }

        /// <summary>Tests: how far a coin's centre is from the dirt at its height, as a fraction of the art's width.</summary>
        public float OffPathBy(int level)
        {
            var b = (RectTransform)NodeOf(level).Button.transform;
            float cx = b.anchoredPosition.x + b.sizeDelta.x / 2f, cy = -b.anchoredPosition.y + b.sizeDelta.y / 2f;
            if (_artH <= 0f) return 1f;
            return Mathf.Abs((cx - _artLeft) / _artW - PathAt((cy - _artTop) / _artH));
        }
        /// <summary>The run behind the map is still going (CONTINUE); after a win or loss the next run starts fresh.</summary>
        bool _continuing;

        /// <summary>The texts the selected level shows (its number on the node, its name and twist in the panel).</summary>
        public Text[] Texts(int level) => level == Selected
            ? new[] { NodeOf(level).Number, _tagText, _twist, _playLabel }
            : new[] { NodeOf(level).Number };

        /// <summary>PLAY on another opened level.</summary>
        public event Action<int> LevelChosen;
        /// <summary>PLAY on the PLAYING level: carry on with the run (closes Home too).</summary>
        public event Action CurrentChosen;

        public static LevelMapPanel Create(Transform parent, Func<Bootstrap> boot)
        {
            var root = UiFactory.Rect("LevelMap", parent);
            var p = root.gameObject.AddComponent<LevelMapPanel>();
            p._root = root;
            p._boot = boot;
            p._bg = UiFactory.Image("Trail", root, Color.white, raycast: true) /* white: a tint would dye the art (M25: the sky came out green) */;
            p._bg.sprite = KitArt.Popup("map-trail");
            p._sky = UiFactory.Image("Sky", root, new Color32(0x6E, 0xC1, 0xEB, 0xFF)); // above the art on wide screens
            p._sky.transform.SetSiblingIndex(0);
            p._ground = UiFactory.Image("Ground", root, new Color32(0x7B, 0xA4, 0x55, 0xFF)); // M59: under the art, down to the screen's edge
            p._ground.raycastTarget = false;
            p._ground.transform.SetSiblingIndex(0);
            for (int i = 0; i < 2; i++) // mirrored copies either side when the art is narrower than the screen
            {
                p._sides[i] = UiFactory.Image("Side" + i, root, Color.white);
                p._sides[i].sprite = p._bg.sprite;
                p._sides[i].raycastTarget = false;
                p._sides[i].transform.SetSiblingIndex(2);
            }
            var halos = new Image[PerPage]; // every halo under every node (a glow never covers a neighbour)
            for (int i = 0; i < halos.Length; i++) halos[i] = Art(root, "Halo" + (i + 1), "map-halo");
            for (int slot = 0; slot < PerPage; slot++) p._nodes.Add(p.MakeNode(slot, halos[slot]));
            p._shiba = Art(root, "Shiba", "home-shiba");

            p._plaque = Art(root, "Plaque", "map-plaque");
            p._title = Bold(p._plaque.transform, "Title", 58, Color.white);
            p._title.text = "LEVEL SELECT"; // the mockup's two lines: DOGGO TOSS over LEVEL SELECT
            Outlined(p._title, 3f);
            p._subtitle = Bold(p._plaque.transform, "Subtitle", 26, new Color32(0xFF, 0xF2, 0xD8, 0xFF));
            p._subtitle.text = "LEVELS 1-5";
            Outlined(p._subtitle, 2f);
            // M47: page arrows, the back arrow's art (the right one mirrored).
            p.PrevPage = p.Arrow("PrevPage", -1);
            p.NextPage = p.Arrow("NextPage", +1);

            p._starsChip = UiFactory.Image("Stars", root, new Color32(0xE9, 0xB9, 0x7A, 0xFF)); // "8/15 ★" top right
            UiSkin.Sliced(p._starsChip, KitArt.Gui(KitGui.Plaque), 22f);
            p._starsText = Bold(p._starsChip.transform, "Count", 32, Color.white);
            Outlined(p._starsText, 2f);
            p._starsIcon = Art(p._starsChip.transform, "Star", "map-star");

            p.CloseX = UiFactory.Button("Back", root, "", Color.white, p.Hide, out var bl);
            bl.text = "";
            var bs = KitArt.Popup("btn-back");
            if (bs != null) { p.CloseX.image.sprite = bs; p.CloseX.image.preserveAspect = true; }
            else bl.text = "<";

            p._detail = UiFactory.Rect("Detail", root);
            p._detailBg = UiFactory.Image("Bg", p._detail, ItemPalette.Background, raycast: true);
            var ds = KitArt.Popup("home-bar") ?? KitArt.Popup("col-detail"); // the mockup's cream panel with bone corners
            if (ds != null) UiSkin.Sliced(p._detailBg, ds, 60f);
            UiFactory.Stretch(p._detailBg.rectTransform);
            p._twist = Bold(p._detail, "Twist", 28, new Color32(0x7A, 0x52, 0x30, 0xFF));
            p._twist.fontStyle = FontStyle.Normal;
            p._twist.alignment = TextAnchor.UpperLeft;
            p._twist.horizontalOverflow = HorizontalWrapMode.Wrap;
            p.PlayButton = ResultPanel.PillButton(p._detail, "Play", "PLAY", "button-green", p.Play, out p._playLabel);
            p._playIcon = Art(p.PlayButton.transform, "Icon", "icon-play");
            p._nameTag = UiFactory.Image("Tag", p._detail, new Color32(0xF6, 0xE7, 0xC8, 0xFF)); // "LEVEL 2 · NIGHT FLYERS" on the panel's top edge
            var ps = KitArt.Popup("cream-pill");
            if (ps != null) UiSkin.Sliced(p._nameTag, ps, 40f);
            p._tagText = Bold(p._nameTag.transform, "Text", 30, Ink);
            UiFactory.Stretch(p._tagText.rectTransform);
            root.gameObject.SetActive(false);
            return p;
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

        Button Arrow(string name, int step)
        {
            var b = UiFactory.Button(name, _root, "", Color.white, () => TurnPage(step), out var l);
            l.text = "";
            var s = KitArt.Popup("btn-back-green") ?? KitArt.Popup("btn-back"); // green: not the map's own (brown) back button
            if (s != null) { b.image.sprite = s; b.image.preserveAspect = true; }
            else l.text = step < 0 ? "<" : ">";
            if (step > 0) b.transform.localScale = new Vector3(-1f, 1f, 1f);
            return b;
        }

        void TurnPage(int step)
        {
            int page = Mathf.Clamp(_page + step, 0, PageCount - 1);
            if (page == _page) return;
            AudioPlayer.Play(Sfx.Pick);
            ShowPage(page);
        }

        /// <summary>Shows the levels of <paramref name="page"/> on the coins; the Shiba stays with the selected level.</summary>
        public void ShowPage(int page)
        {
            _page = Mathf.Clamp(page, 0, PageCount - 1);
            int first = _page * PerPage + 1, last = Mathf.Min(Levels.Count, first + PerPage - 1);
            _subtitle.text = $"LEVELS {first}-{last}";
            PrevPage.gameObject.SetActive(_page > 0);
            NextPage.gameObject.SetActive(_page < PageCount - 1);
            Render();
            _seat = PageOf(Selected) == _page ? Selected - 1 - _page * PerPage : -1;
            PlaceShiba();
        }

        float _numberSize = 64f;
        /// <summary>M47: two digits (10–20) a size smaller, inside the coin's face.</summary>
        void SizeNumber(Node n, int level) => n.Number.fontSize = Mathf.RoundToInt(_numberSize * (level >= 10 ? 0.8f : 1f));

        Node MakeNode(int slot, Image halo)
        {
            var n = new Node();
            n.Halo = halo;
            n.Button = UiFactory.Button("Level" + (slot + 1), _root, "", Color.white, () => Choose(LevelAt(slot)), out var l);
            l.text = "";
            n.Button.image.preserveAspect = true;
            n.Number = Bold(n.Button.transform, "Number", 64, Color.white);
            n.Number.text = (slot + 1).ToString();
            Outlined(n.Number, 3f);
            n.Lock = Art(n.Button.transform, "Lock", "map-lock");
            n.Lock.rectTransform.pivot = new Vector2(0.5f, 0.5f); // M55: the unlock shakes it about its middle
            n.CurrentTag = UiFactory.Image("Current", n.Button.transform, new Color32(0xF6, 0xE7, 0xC8, 0xFF)); // "CURRENT" under the node
            var cs = KitArt.Popup("cream-pill");
            if (cs != null) UiSkin.Sliced(n.CurrentTag, cs, 30f);
            n.CurrentTag.raycastTarget = false;
            var ct = Bold(n.CurrentTag.transform, "Text", 22, Ink);
            ct.text = "CURRENT";
            UiFactory.Stretch(ct.rectTransform);
            n.Stars = new Image[3];
            for (int i = 0; i < 3; i++) n.Stars[i] = Art(n.Button.transform, "Star" + i, "map-star");
            return n;
        }

        public void Layout(float width, float height)
        {
            _lw = width; _lh = height;
            UiFactory.Place(_root, 0f, 0f, width, height);
            var ts = _bg.sprite;
            float aspect = ts != null ? ts.rect.width / ts.rect.height : 0.5625f;
            var full = UiFactory.FullScreen(transform.parent, width, height); // M59: the art covers the notch bands too
            float bw = Mathf.Max(full.width, full.height * aspect), bh = bw / aspect, bx = full.center.x - bw / 2f;
            float m = LayoutMath.Margin;
            float back = Mathf.Min(130f, width * 0.13f);
            UiFactory.Place((RectTransform)CloseX.transform, m, m, back, back);
            float pw = Mathf.Min(width * 0.58f, 560f), ph = pw * 233f / 534f;
            UiFactory.Place(_plaque.rectTransform, (width - pw) / 2f, m, pw, ph);
            UiFactory.Place(_subtitle.rectTransform, 0f, ph * 0.3f, pw, ph * 0.2f);
            UiFactory.Place(_title.rectTransform, 0f, ph * 0.48f, pw, ph * 0.36f);
            _subtitle.fontSize = Mathf.RoundToInt(ph * 0.13f);
            _title.fontSize = Mathf.RoundToInt(ph * 0.24f);
            float cw = Mathf.Min(200f, width * 0.19f), ch = cw * 0.36f;
            UiFactory.Place(_starsChip.rectTransform, width - m - cw, m + 6f, cw, ch);
            UiFactory.Place(_starsText.rectTransform, 10f, 0f, cw - ch - 14f, ch);
            UiFactory.Place(_starsIcon.rectTransform, cw - ch * 1.1f, -ch * 0.1f, ch * 1.2f, ch * 1.2f);

            float dh = Mathf.Min(300f, height * 0.17f), dw = width - 2 * m;
            UiFactory.Place(_detail, m, height - m - dh, dw, dh);
            // M47: the page arrows sit just above the panel, at the screen's sides (clear of the coins, which keep to the path).
            float arrow = back * 0.8f, ay = height - m - dh - arrow - 40f;
            UiFactory.Place((RectTransform)PrevPage.transform, m, ay, arrow, arrow);
            var nr = (RectTransform)NextPage.transform; // mirrored about its own centre (like the trail's side copies)
            nr.pivot = new Vector2(0.5f, 1f);
            UiFactory.Place(nr, width - m - arrow / 2f, ay, arrow, arrow);
            // The mockup's panel: a tag on its top edge, a line about the level, a big ▶ PLAY in the middle.
            float tagW = Mathf.Min(dw * 0.7f, 640f), tagH = 84f;
            UiFactory.Place(_nameTag.rectTransform, (dw - tagW) / 2f, -tagH * 0.45f, tagW, tagH);
            float playW = Mathf.Min(dw * 0.5f, 440f), playH = Mathf.Min(110f, dh * 0.42f);
            UiFactory.Place(_twist.rectTransform, 60f, tagH * 0.6f, dw - 120f, dh * 0.22f);
            _twist.alignment = TextAnchor.MiddleCenter;
            UiFactory.Place((RectTransform)PlayButton.transform, (dw - playW) / 2f, dh - 46f - playH, playW, playH);
            ResultPanel.GroupPill(_playLabel, _playIcon, 38, 0.56f);

            // M31: the coins always sit on their spots of the path art. The art covers the screen (cover-fit, top-aligned) when the
            // stretch of path from coin 5 to coin 1 fits between the title and the panel; on wide screens it is scaled down to fit
            // that stretch, with mirrored copies on the sides and sky above.
            // lo: coin 1's centre, low enough that its stars clear the panel's name tag (M47 review: they were cut on iPad).
            float hi = m + ph + 60f, lo = height - m - dh - 190f, span = Spots[0].y - Spots[Spots.Length - 1].y;
            if (lo + (1f - Spots[0].y) * bh < full.yMax) // coin 1 sits at lo: the art below it must still reach the edge
            {
                bh = (full.yMax - lo) / (1f - Spots[0].y);
                bw = bh * aspect;
                bx = full.center.x - bw / 2f;
            }
            float by = Mathf.Min(full.y, lo - Spots[0].y * bh);
            if (by + Spots[Spots.Length - 1].y * bh < hi)
            {
                bh = Mathf.Max(1f, (lo - hi) / span);
                bw = bh * aspect;
                bx = full.center.x - bw / 2f;
                by = hi - Spots[Spots.Length - 1].y * bh;
            }
            UiFactory.Place(_bg.rectTransform, bx, by, bw, bh);
            for (int i = 0; i < 2; i++)
            {
                UiFactory.Place(_sides[i].rectTransform, i == 0 ? bx - bw : bx + bw, by, bw, bh);
                _sides[i].rectTransform.pivot = new Vector2(0.5f, 1f);
                _sides[i].rectTransform.anchoredPosition += new Vector2(bw / 2f, 0f);
                _sides[i].rectTransform.localScale = new Vector3(-1f, 1f, 1f);
                _sides[i].gameObject.SetActive(bw < full.width);
            }
            UiFactory.Place(_sky.rectTransform, full.x, full.y, full.width, Mathf.Max(0f, by - full.y + 4f));
            UiFactory.Place(_ground.rectTransform, full.x, by + bh - 4f, full.width, Mathf.Max(0f, full.yMax - by - bh + 4f));
            _artTop = by; _artH = bh; _artLeft = bx; _artW = bw;
            float gap = float.MaxValue;
            for (int i = 1; i < Spots.Length; i++) gap = Mathf.Min(gap, (Spots[i - 1].y - Spots[i].y) * bh);
            float node = Mathf.Min(210f, width * 0.19f, gap / 1.1f), nh = node * 171f / 220f; // a coin and its stars fit each step
            for (int i = 0; i < _nodes.Count; i++)
            {
                var n = _nodes[i];
                // The trail picture is top-aligned and may overflow sideways: place on it, then clamp to the screen.
                float cy = by + Spots[i].y * bh;
                float cx = Mathf.Clamp(bx + PathAt(Spots[i].y) * bw, node / 2f + m, width - node / 2f - m); // on the dirt
                UiFactory.Place((RectTransform)n.Button.transform, cx - node / 2f, cy - nh / 2f, node, nh);
                var hr = n.Halo.rectTransform; // centred pivot: the halo breathes about the node (review M23)
                hr.pivot = new Vector2(0.5f, 0.5f);
                // A glow on the ground around the coin's foot (user: it floated above the coin): lower and flatter.
                hr.anchoredPosition = new Vector2(cx, -(cy + nh * 0.18f));
                hr.sizeDelta = new Vector2(node * 1.6f, nh * 1.05f);
                UiFactory.Place(n.Number.rectTransform, 0f, -nh * 0.06f, node, nh * 0.8f);
                _numberSize = Mathf.Min(64f, nh * 0.55f); // follows the coin's size
                SizeNumber(n, LevelAt(i));
                UiFactory.Place(n.Lock.rectTransform, node * 0.8f, nh * 0.44f + node * 0.21f, node * 0.36f, node * 0.42f); // centre-pivoted
                UiFactory.Place(n.CurrentTag.rectTransform, node * 0.08f, nh * 0.84f, node * 0.84f, node * 0.3f);
                n.CurrentTag.GetComponentInChildren<Text>().fontSize = Mathf.RoundToInt(node * 0.12f);
                float st = node * 0.28f;
                for (int s = 0; s < 3; s++)
                    UiFactory.Place(n.Stars[s].rectTransform, node / 2f - 1.5f * st + s * st, nh - st * 0.15f + (s == 1 ? st * 0.12f : 0f), st, st);
            }
            PlaceShiba();
        }

        static float Area(Rect a, Rect b)
        {
            float ix = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin), iy = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
            return ix > 0f && iy > 0f ? ix * iy : 0f;
        }

        // M38 (user): the Shiba sits on the selected level; tapping another open level makes it hop over.
        public const float HopTime = 0.42f, LandTime = 0.14f;
        struct Seat { public float X, Y, W, H; }
        int _seat = -1;
        Seat _from, _to;
        float _hopT = -1f;
        public bool ShibaHopping => _hopT >= 0f;

        /// <summary>Tests: where the Shiba sits on <paramref name="level"/>, in world space.</summary>
        public Rect ShibaSeatWorld(int level)
        {
            NodeOf(level); // its page
            var s = SeatFor(level - 1 - _page * PerPage);
            var p = (RectTransform)_shiba.transform.parent;
            var r = p.rect;
            var a = p.TransformPoint(new Vector3(r.xMin + s.X, r.yMax - s.Y - s.H));
            var b = p.TransformPoint(new Vector3(r.xMin + s.X + s.W, r.yMax - s.Y));
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }

        /// <summary>Puts the Shiba on its seat now (layout, opening the map).</summary>
        void PlaceShiba()
        {
            _hopT = -1f;
            _shiba.gameObject.SetActive(_seat >= 0 && _shiba.sprite != null);
            if (_seat < 0) return;
            Apply(SeatFor(_seat));
        }

        /// <summary>The Shiba hops from where it is to <paramref name="index"/>'s coin (Reduce Motion: it is just there).</summary>
        void HopTo(int index)
        {
            if (index == _seat && !ShibaHopping) return;
            bool from = _seat >= 0 && _shiba.gameObject.activeSelf;
            _seat = index;
            if (!from || Juice.ReduceMotion || _nodes.Count == 0) { PlaceShiba(); return; }
            var rt = _shiba.rectTransform;
            _from = new Seat { X = rt.anchoredPosition.x, Y = -rt.anchoredPosition.y, W = rt.sizeDelta.x, H = rt.sizeDelta.y };
            _to = SeatFor(index);
            _hopT = 0f;
        }

        void Apply(Seat s)
        {
            _shiba.rectTransform.pivot = new Vector2(0f, 1f);
            _shiba.rectTransform.localScale = Vector3.one;
            UiFactory.Place(_shiba.rectTransform, s.X, s.Y, s.W, s.H);
            _shiba.transform.SetAsLastSibling();
            _detail.SetAsLastSibling();
        }

        void StepHop(float dt)
        {
            _hopT += dt;
            if (_hopT < HopTime)
            {
                float u = Ease.InOutSine(_hopT / HopTime);
                float dist = Vector2.Distance(new Vector2(_from.X, _from.Y), new Vector2(_to.X, _to.Y));
                float arc = (_to.H * 0.45f + dist * 0.25f) * 4f * u * (1f - u); // up and over
                Apply(new Seat
                {
                    X = Mathf.Lerp(_from.X, _to.X, u), Y = Mathf.Lerp(_from.Y, _to.Y, u) - arc,
                    W = Mathf.Lerp(_from.W, _to.W, u), H = Mathf.Lerp(_from.H, _to.H, u),
                });
                return;
            }
            float k = (_hopT - HopTime) / LandTime;
            if (k >= 1f) { _hopT = -1f; Apply(_to); return; }
            if (k - dt / LandTime <= 0f) AudioPlayer.Play(Sfx.Drop, 1.3f); // the paws touch down
            // Landing: a little squash, feet staying on the coin.
            float q = Mathf.Sin(Mathf.PI * k) * 0.1f;
            float w = _to.W * (1f + q), h = _to.H * (1f - q);
            Apply(new Seat { X = _to.X - (w - _to.W) / 2f, Y = _to.Y + (_to.H - h), W = w, H = h });
        }

        Seat SeatFor(int cur)
        {
            var b = (RectTransform)_nodes[cur].Button.transform;
            // User: the Shiba sits ON its coin (the mockup). If it would cover another coin or its stars, it slides toward the
            // free side, then shrinks a little — never off its coin.
            float node = b.sizeDelta.x, nhh = b.sizeDelta.y;
            float cx = b.anchoredPosition.x + node / 2f, top = -b.anchoredPosition.y; // coin's top edge (y down)
            // Other coins: never cover their face (number); their stars only as little as possible. A coin higher up is farther
            // away, so a sliver of its stars behind the Shiba reads naturally.
            var faces = new System.Collections.Generic.List<Rect>();
            var stars = new System.Collections.Generic.List<Rect>();
            for (int i = 0; i < _nodes.Count; i++)
            {
                if (i == cur) continue;
                var o = (RectTransform)_nodes[i].Button.transform;
                float ox = o.anchoredPosition.x, oy = -o.anchoredPosition.y, ow = o.sizeDelta.x, oh = o.sizeDelta.y;
                faces.Add(new Rect(ox, oy, ow, oh));
                stars.Add(new Rect(ox, oy + oh, ow, ow * 0.3f));
            }
            float Cost(Rect r)
            {
                float c = 0f;
                foreach (var f in faces) c += 10f * Area(f, r);
                foreach (var st in stars) c += Area(st, r);
                return c;
            }
            float sw = 0f, sh = 0f, x = 0f, y = 0f, least = float.MaxValue;
            foreach (float size in new[] { 0.6f, 0.52f })
                foreach (float shift in new[] { 0f, 0.15f, -0.15f, 0.3f, -0.3f })
                {
                    float w = node * size, h = w * 430f / 337f;
                    float tx = cx - w / 2f + shift * node, ty = top + nhh * 0.14f - h; // M32: feet on the coin's top rim, its number shows
                    float c = Cost(new Rect(tx, ty, w, h * 0.92f));
                    if (c < least - 1f) { least = c; sw = w; sh = h; x = tx; y = ty; }
                }
            return new Seat { X = x, Y = y, W = sw, H = sh };
        }

        public void Show()
        {
            var boot = _boot();
            int current = CurrentLevel(boot);
            Selected = current <= boot.Settings.UnlockedLevel ? current : 1;
            ShowPage(PageOf(Selected)); // M47: open on the current level's page
            Select(Selected);
            _seat = Selected - 1 - _page * PerPage; // opening the map: the Shiba is already sitting there
            if (_lw > 0f) Layout(_lw, _lh);
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            ScreenFade.In(gameObject); // M35
            StartUnlock(boot.JustUnlocked);
        }

        // ---------- M55 (user's pick "Ổ khóa rung rồi rơi"): the level a win just opened shows its lock one last time ----------
        public const float UnlockDelay = 0.35f, UnlockShake = 0.5f, UnlockFall = 0.45f;
        int _unlockSeen, _unlockLevel;
        float _unlockAge = -1f;
        Vector2 _lockRest;
        ParticleBurst _unlockDust;

        /// <summary>True while the new level's lock is still shaking or falling.</summary>
        public bool Unlocking => _unlockAge >= 0f;

        /// <summary>The lock's tilt (deg), drop (px per node size, down) and alpha, <paramref name="t"/> s into the unlock.</summary>
        public static float LockPose(float t, out float drop, out float alpha)
        {
            drop = 0f; alpha = 1f;
            if (t < 0f) return 0f;
            if (t < UnlockShake) return 12f * Mathf.Sin(t / UnlockShake * Mathf.PI * 8f);
            float u = Mathf.Clamp01((t - UnlockShake) / UnlockFall);
            drop = 0.6f * u * u - 0.12f * Mathf.Sin(u * Mathf.PI); // a little hop off the node, then down
            alpha = 1f - u;
            return 90f * u;
        }

        void StartUnlock(int level)
        {
            if (level <= 0 || level == _unlockSeen) return;
            _unlockSeen = level; // once per unlock, even if the map is opened again
            if (Juice.ReduceMotion || PageOf(level) != _page) return;
            _unlockLevel = level;
            _unlockAge = 0f;
            _lockRest = NodeOf(level).Lock.rectTransform.anchoredPosition;
            StepUnlock(0f);
        }

        void StepUnlock(float dt)
        {
            var n = NodeOf(_unlockLevel);
            if (PageOf(_unlockLevel) != _page || n.Lock.sprite == null) { EndUnlock(n); return; }
            bool wasShaking = _unlockAge - UnlockDelay < UnlockShake;
            _unlockAge += dt;
            float t = _unlockAge - UnlockDelay;
            if (t >= UnlockShake + UnlockFall) { EndUnlock(n); return; }
            bool falling = t >= UnlockShake;
            var art = KitArt.Popup(falling ? "map-node" : "map-node-locked");
            if (art != null) n.Button.image.sprite = art;
            if (falling && wasShaking)
            {
                if (_unlockDust == null) _unlockDust = ParticleBurst.Create(_root, 24);
                _unlockDust.transform.SetAsLastSibling();
                var r = n.Button.image.rectTransform;
                Vector3 local = _root.InverseTransformPoint(r.TransformPoint(r.rect.center));
                _unlockDust.Burst(new Vector2(local.x - _root.rect.xMin, _root.rect.yMax - local.y), new Color32(0xFF, 0xE0, 0x6A, 0xFF), 12, 320f);
                AudioPlayer.Play(Sfx.Coin, 1.3f);
            }
            float rot = LockPose(t, out float drop, out float alpha);
            var lr = n.Lock.rectTransform;
            n.Lock.gameObject.SetActive(true);
            lr.localRotation = Quaternion.Euler(0f, 0f, rot);
            lr.anchoredPosition = _lockRest - new Vector2(0f, drop * n.Button.image.rectTransform.rect.width);
            var c = n.Lock.color; c.a = alpha; n.Lock.color = c;
        }

        void EndUnlock(Node n)
        {
            _unlockAge = -1f;
            var lr = n.Lock.rectTransform;
            lr.localRotation = Quaternion.identity;
            lr.anchoredPosition = _lockRest;
            var c = n.Lock.color; c.a = 1f; n.Lock.color = c;
            Render(); // the node as it really is now: open
        }

        public void Hide() => gameObject.SetActive(false);

        /// <summary>The level the Shiba stands on: the run being played, or after a finished run the one that comes next.</summary>
        int CurrentLevel(Bootstrap boot)
        {
            _continuing = boot.Flow != null && boot.Flow.Phase != RunPhase.Victory && boot.Flow.Phase != RunPhase.Defeat;
            return _continuing ? boot.Level : boot.Settings.Level;
        }

        void Render()
        {
            var boot = _boot();
            var s = boot.Settings;
            int total = 0;
            for (int l = 1; l <= Levels.Count; l++) total += s.BestStars(l);
            _starsText.text = $"{total}/{3 * Levels.Count}";
            for (int slot = 0; slot < _nodes.Count; slot++)
            {
                int level = LevelAt(slot);
                var n = _nodes[slot];
                n.Number.text = level.ToString();
                SizeNumber(n, level);
                n.Locked = level > s.UnlockedLevel;
                n.Current = !n.Locked && level == CurrentLevel(boot);
                n.Lit = n.Locked ? 0 : s.BestStars(level);
                var sprite = KitArt.Popup(n.Locked ? "map-node-locked" : "map-node");
                if (sprite != null) { n.Button.image.sprite = sprite; n.Button.image.color = Color.white; }
                else n.Button.image.color = n.Locked ? new Color32(0x9A, 0x92, 0x88, 0xFF) : new Color32(0xF2, 0xB8, 0x2E, 0xFF);
                n.Number.color = n.Locked ? new Color32(0xE8, 0xE4, 0xDE, 0xFF) : Color.white;
                n.Lock.gameObject.SetActive(n.Locked && n.Lock.sprite != null);
                n.Halo.gameObject.SetActive(n.Current && n.Halo.sprite != null);
                n.CurrentTag.gameObject.SetActive(false); // user: the Shiba + glow mark the current level; its stars stay visible
                for (int i = 0; i < 3; i++)
                {
                    n.Stars[i].sprite = KitArt.Popup(i < n.Lit ? "map-star" : "map-star-empty");
                    n.Stars[i].gameObject.SetActive(!n.Locked && n.Stars[i].sprite != null);
                }
            }
        }

        void Select(int level)
        {
            Selected = level;
            _tagText.text = $"LEVEL {level}: {Levels.Name(level).ToUpperInvariant()}";
            _twist.text = Levels.Twist(level);
            _playLabel.text = IsCurrentLevel(level) && _continuing ? "CONTINUE" : "PLAY";
            ResultPanel.GroupPill(_playLabel, _playIcon, 38, 0.56f);
        }

        bool IsCurrentLevel(int level) => level <= _boot().Settings.UnlockedLevel && level == CurrentLevel(_boot());

        void Choose(int level)
        {
            var node = NodeOf(level);
            if (node.Locked)
            {
                AudioPlayer.Play(Sfx.Invalid);
                var tweens = GetComponentInParent<Tweener>();
                if (tweens != null && !Juice.ReduceMotion) // a little "no" bump
                    tweens.Scale((RectTransform)node.Button.transform, 0.9f, 1f, 0.22f, Ease.OutBack, centered: true);
                return;
            }
            AudioPlayer.Play(Sfx.Pick);
            Select(level);
            HopTo(level - 1 - _page * PerPage); // M38 (user): the Shiba hops onto the tapped level
        }

        void Play()
        {
            AudioPlayer.Play(Sfx.Drop);
            Hide();
            if (IsCurrentLevel(Selected) && _continuing) CurrentChosen?.Invoke();
            else LevelChosen?.Invoke(Selected);
        }

        void Update()
        {
            if (ShibaHopping) StepHop(Time.unscaledDeltaTime);
            if (_unlockAge >= 0f) StepUnlock(Time.unscaledDeltaTime);
            if (Juice.ReduceMotion) return;
            _t += Time.unscaledDeltaTime;
            float s = 1f + 0.06f * Mathf.Sin(_t * 3f); // the current level's halo breathes
            for (int i = 0; i < _nodes.Count; i++)
                if (_nodes[i].Current) _nodes[i].Halo.rectTransform.localScale = new Vector3(s, s, 1f);
        }
    }
}
