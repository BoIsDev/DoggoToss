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
    /// </summary>
    public sealed class LevelMapPanel : MonoBehaviour
    {
        static readonly Color Ink = new Color32(0x5A, 0x34, 0x18, 0xFF);
        /// <summary>Where each level sits on the trail art (fractions of the 756x1344 picture, from its top-left).</summary>
        /// Measured on the dirt (its centre at each height), above the bottom panel and spaced so stars never touch the next coin (user: the coins sat off the path).
        static readonly Vector2[] Spots = { new Vector2(0.73f, 0.65f), new Vector2(0.52f, 0.545f), new Vector2(0.25f, 0.455f), new Vector2(0.46f, 0.355f), new Vector2(0.64f, 0.255f) };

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
        public Button Card(int level) => _nodes[level - 1].Button;
        public bool IsLocked(int level) => _nodes[level - 1].Locked;
        public bool IsCurrent(int level) => _nodes[level - 1].Current;
        public int StarsLit(int level) => _nodes[level - 1].Lit;
        public int Selected { get; private set; } = 1;
        /// <summary>The level named on the panel's tag ("LEVEL 2: NIGHT FLYERS").</summary>
        public string DetailName => _tagText.text;
        public string PlayLabel => _playLabel.text;
        public RectTransform ShibaRect => _shiba.rectTransform;
        public bool StarsShown(int level) => _nodes[level - 1].Stars[0].gameObject.activeSelf;
        public bool CurrentTagShown { get { foreach (var n in _nodes) if (n.CurrentTag.gameObject.activeSelf) return true; return false; } }
        /// <summary>The area of a coin's three stars (tests).</summary>
        public RectTransform StarsRect(int level) => _nodes[level - 1].Stars[1].rectTransform;
        float _artTop, _artH, _artLeft, _artW;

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
            var b = (RectTransform)_nodes[level - 1].Button.transform;
            float cx = b.anchoredPosition.x + b.sizeDelta.x / 2f, cy = -b.anchoredPosition.y + b.sizeDelta.y / 2f;
            if (_artH <= 0f) return 1f;
            return Mathf.Abs((cx - _artLeft) / _artW - PathAt((cy - _artTop) / _artH));
        }
        /// <summary>The run behind the map is still going (CONTINUE); after a win or loss the next run starts fresh.</summary>
        bool _continuing;

        /// <summary>The texts the selected level shows (its number on the node, its name and twist in the panel).</summary>
        public Text[] Texts(int level) => level == Selected
            ? new[] { _nodes[level - 1].Number, _tagText, _twist, _playLabel }
            : new[] { _nodes[level - 1].Number };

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
            var halos = new Image[Levels.Count]; // every halo under every node (a glow never covers a neighbour)
            for (int i = 0; i < halos.Length; i++) halos[i] = Art(root, "Halo" + (i + 1), "map-halo");
            for (int level = 1; level <= Levels.Count; level++) p._nodes.Add(p.MakeNode(level, halos[level - 1]));
            p._shiba = Art(root, "Shiba", "home-shiba");

            p._plaque = Art(root, "Plaque", "map-plaque");
            p._title = Bold(p._plaque.transform, "Title", 58, Color.white);
            p._title.text = "LEVEL SELECT"; // the mockup's two lines: DOGGO TOSS over LEVEL SELECT
            Outlined(p._title, 3f);
            p._subtitle = Bold(p._plaque.transform, "Subtitle", 26, new Color32(0xFF, 0xF2, 0xD8, 0xFF));
            p._subtitle.text = "DOGGO TOSS";
            Outlined(p._subtitle, 2f);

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

        Node MakeNode(int level, Image halo)
        {
            var n = new Node();
            n.Halo = halo;
            n.Button = UiFactory.Button("Level" + level, _root, "", Color.white, () => Choose(level), out var l);
            l.text = "";
            n.Button.image.preserveAspect = true;
            n.Number = Bold(n.Button.transform, "Number", 64, Color.white);
            n.Number.text = level.ToString();
            Outlined(n.Number, 3f);
            n.Lock = Art(n.Button.transform, "Lock", "map-lock");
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
            float bw = Mathf.Max(width, height * aspect), bh = bw / aspect, bx = (width - bw) / 2f;
            float by = 0f; // set below: on wide screens the art slides up so the coins can sit on its path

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
            // The mockup's panel: a tag on its top edge, a line about the level, a big ▶ PLAY in the middle.
            float tagW = Mathf.Min(dw * 0.7f, 640f), tagH = 84f;
            UiFactory.Place(_nameTag.rectTransform, (dw - tagW) / 2f, -tagH * 0.45f, tagW, tagH);
            float playW = Mathf.Min(dw * 0.5f, 440f), playH = Mathf.Min(110f, dh * 0.42f);
            UiFactory.Place(_twist.rectTransform, 60f, tagH * 0.6f, dw - 120f, dh * 0.22f);
            _twist.alignment = TextAnchor.MiddleCenter;
            UiFactory.Place((RectTransform)PlayButton.transform, (dw - playW) / 2f, dh - 46f - playH, playW, playH);
            UiFactory.Place(_playIcon.rectTransform, playW * 0.14f, playH * 0.2f, playH * 0.6f, playH * 0.6f);
            ((RectTransform)_playLabel.transform).offsetMin = new Vector2(playH * 0.45f, ((RectTransform)_playLabel.transform).offsetMin.y);

            float node = Mathf.Min(210f, width * 0.19f, height * 0.16f), nh = node * 171f / 220f;
            // M29 (iPad / open fold): the art is taller than the screen there. Slide it up so the path between the first and
            // last coin falls between the title and the panel; then every coin sits on the dirt, not just in order.
            {
                float lo = height - m - dh - nh * 0.5f - node * 0.32f, hi = m + ph + nh * 0.5f;
                float shift = Mathf.Min(0f, lo - Spots[0].y * bh);
                if (Spots[4].y * bh + shift >= hi) by = shift;
            }
            UiFactory.Place(_bg.rectTransform, bx, by, bw, bh);
            _artTop = by; _artH = bh; _artLeft = bx; _artW = bw;
            // On the path where the screen is tall enough; on short screens squeezed (in order) between the title and the panel.
            float topY = Mathf.Max(m + ph + nh * 0.5f, by + Spots[4].y * bh), bottomY = Mathf.Min(height - m - dh - nh * 0.5f - node * 0.32f, by + Spots[0].y * bh);
            // Wide or short screens (review M23): keep the five nodes apart — widen the band upwards, then shrink them.
            float need = 4f * (nh + node * 0.3f);
            if (bottomY - topY < need) topY = Mathf.Max(m + ph + nh * 0.5f, bottomY - need);
            if (bottomY - topY < need)
            {
                float k = Mathf.Max(0.35f, (bottomY - topY) / need);
                node *= k; nh *= k;
            }
            for (int i = 0; i < _nodes.Count; i++)
            {
                var n = _nodes[i];
                // The trail picture is top-aligned and may overflow sideways: place on it, then clamp to the screen.
                float cy = Mathf.Lerp(bottomY, topY, (Spots[0].y - Spots[i].y) / (Spots[0].y - Spots[4].y));
                float cx = Mathf.Clamp(bx + PathAt((cy - by) / bh) * bw, node / 2f + m, width - node / 2f - m); // on the dirt at this height
                UiFactory.Place((RectTransform)n.Button.transform, cx - node / 2f, cy - nh / 2f, node, nh);
                var hr = n.Halo.rectTransform; // centred pivot: the halo breathes about the node (review M23)
                hr.pivot = new Vector2(0.5f, 0.5f);
                hr.anchoredPosition = new Vector2(cx, -cy);
                hr.sizeDelta = new Vector2(node * 1.5f, nh * 1.4f);
                UiFactory.Place(n.Number.rectTransform, 0f, -nh * 0.06f, node, nh * 0.8f);
                UiFactory.Place(n.Lock.rectTransform, node * 0.62f, nh * 0.44f, node * 0.36f, node * 0.42f);
                UiFactory.Place(n.CurrentTag.rectTransform, node * 0.08f, nh * 0.84f, node * 0.84f, node * 0.3f);
                n.CurrentTag.GetComponentInChildren<Text>().fontSize = Mathf.RoundToInt(node * 0.12f);
                float st = node * 0.28f;
                for (int s = 0; s < 3; s++)
                    UiFactory.Place(n.Stars[s].rectTransform, node / 2f - 1.5f * st + s * st, nh - st * 0.15f + (s == 1 ? st * 0.12f : 0f), st, st);
            }
            PlaceShiba();
        }

        void PlaceShiba()
        {
            int cur = -1;
            for (int i = 0; i < _nodes.Count; i++) if (_nodes[i].Current) cur = i;
            _shiba.gameObject.SetActive(cur >= 0 && _shiba.sprite != null);
            if (cur < 0) return;
            var b = (RectTransform)_nodes[cur].Button.transform;
            // User: the Shiba sat on the coin and covered the next one. It now sits beside the coin, on the side with room,
            // its feet level with the coin's middle.
            float node = b.sizeDelta.x, sw = node * 0.6f, sh = sw * 430f / 337f;
            float cx = b.anchoredPosition.x + node / 2f, cy = -b.anchoredPosition.y + b.sizeDelta.y / 2f;
            bool left = cx > _lw / 2f;
            float x = left ? cx - node * 0.5f - sw * 0.85f : cx + node * 0.5f - sw * 0.15f;
            x = Mathf.Clamp(x, 4f, _lw - sw - 4f);
            UiFactory.Place(_shiba.rectTransform, x, cy - sh * 0.8f, sw, sh);
            _shiba.rectTransform.localScale = new Vector3(left ? 1f : -1f, 1f, 1f); // faces its coin
            _shiba.rectTransform.pivot = new Vector2(0.5f, 1f);
            _shiba.rectTransform.anchoredPosition += new Vector2(sw / 2f, 0f);
            _shiba.transform.SetAsLastSibling();
            _detail.SetAsLastSibling();
        }

        public void Show()
        {
            Render();
            var boot = _boot();
            int current = CurrentLevel(boot);
            Select(current <= boot.Settings.UnlockedLevel ? current : 1);
            if (_lw > 0f) Layout(_lw, _lh);
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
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
            for (int level = 1; level <= _nodes.Count; level++)
            {
                var n = _nodes[level - 1];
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
            var n = _nodes[level - 1];
            _tagText.text = $"LEVEL {level}: {Levels.Name(level).ToUpperInvariant()}";
            _twist.text = Levels.Twist(level);
            _playLabel.text = n.Current && _continuing ? "CONTINUE" : "PLAY";
        }

        void Choose(int level)
        {
            if (_nodes[level - 1].Locked)
            {
                AudioPlayer.Play(Sfx.Invalid);
                var tweens = GetComponentInParent<Tweener>();
                if (tweens != null && !Juice.ReduceMotion) // a little "no" bump
                    tweens.Scale((RectTransform)_nodes[level - 1].Button.transform, 0.9f, 1f, 0.22f, Ease.OutBack, centered: true);
                return;
            }
            AudioPlayer.Play(Sfx.Pick);
            Select(level);
        }

        void Play()
        {
            AudioPlayer.Play(Sfx.Drop);
            Hide();
            if (_nodes[Selected - 1].Current && _continuing) CurrentChosen?.Invoke();
            else LevelChosen?.Invoke(Selected);
        }

        void Update()
        {
            if (Juice.ReduceMotion) return;
            _t += Time.unscaledDeltaTime;
            float s = 1f + 0.06f * Mathf.Sin(_t * 3f); // the current level's halo breathes
            for (int i = 0; i < _nodes.Count; i++)
                if (_nodes[i].Current) _nodes[i].Halo.rectTransform.localScale = new Vector3(s, s, 1f);
        }
    }
}
