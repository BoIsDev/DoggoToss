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
        static readonly Vector2[] Spots = { new Vector2(0.40f, 0.735f), new Vector2(0.74f, 0.625f), new Vector2(0.46f, 0.505f), new Vector2(0.22f, 0.39f), new Vector2(0.60f, 0.275f) };

        sealed class Node
        {
            public Button Button;
            public Text Number;
            public Image Lock, Halo;
            public Image[] Stars;
            public bool Locked, Current;
            public int Lit;
        }

        readonly List<Node> _nodes = new List<Node>();
        RectTransform _root, _detail;
        Image _bg, _plaque, _shiba, _detailBg;
        Text _title, _name, _twist, _playLabel;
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
        public string DetailName => _name.text;
        public string PlayLabel => _playLabel.text;
        /// <summary>The run behind the map is still going (CONTINUE); after a win or loss the next run starts fresh.</summary>
        bool _continuing;

        /// <summary>The texts the selected level shows (its number on the node, its name and twist in the panel).</summary>
        public Text[] Texts(int level) => level == Selected
            ? new[] { _nodes[level - 1].Number, _name, _twist, _playLabel }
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
            p._bg = UiFactory.Image("Trail", root, new Color32(0x9C, 0xD8, 0x6A, 0xFF), raycast: true);
            p._bg.sprite = KitArt.Popup("map-trail");
            var halos = new Image[Levels.Count]; // every halo under every node (a glow never covers a neighbour)
            for (int i = 0; i < halos.Length; i++) halos[i] = Art(root, "Halo" + (i + 1), "map-halo");
            for (int level = 1; level <= Levels.Count; level++) p._nodes.Add(p.MakeNode(level, halos[level - 1]));
            p._shiba = Art(root, "Shiba", "home-shiba");

            p._plaque = Art(root, "Plaque", "map-plaque");
            p._title = Bold(p._plaque.transform, "Title", 58, Color.white);
            p._title.text = "LEVELS";
            Outlined(p._title, 3f);

            p.CloseX = UiFactory.Button("Back", root, "", Color.white, p.Hide, out var bl);
            bl.text = "";
            var bs = KitArt.Popup("btn-back");
            if (bs != null) { p.CloseX.image.sprite = bs; p.CloseX.image.preserveAspect = true; }
            else bl.text = "<";

            p._detail = UiFactory.Rect("Detail", root);
            p._detailBg = UiFactory.Image("Bg", p._detail, ItemPalette.Background, raycast: true);
            var ds = KitArt.Popup("col-detail");
            if (ds != null) UiSkin.Sliced(p._detailBg, ds, 40f);
            UiFactory.Stretch(p._detailBg.rectTransform);
            p._name = Bold(p._detail, "Name", 44, Ink);
            p._name.alignment = TextAnchor.MiddleLeft;
            p._twist = Bold(p._detail, "Twist", 28, new Color32(0x7A, 0x52, 0x30, 0xFF));
            p._twist.fontStyle = FontStyle.Normal;
            p._twist.alignment = TextAnchor.UpperLeft;
            p._twist.horizontalOverflow = HorizontalWrapMode.Wrap;
            p.PlayButton = ResultPanel.PillButton(p._detail, "Play", "PLAY", "button-green", p.Play, out p._playLabel);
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
            UiFactory.Place(_bg.rectTransform, bx, 0f, bw, bh);

            float m = LayoutMath.Margin;
            float back = Mathf.Min(130f, width * 0.13f);
            UiFactory.Place((RectTransform)CloseX.transform, m, m, back, back);
            float pw = Mathf.Min(width * 0.58f, 560f), ph = pw * 233f / 534f;
            UiFactory.Place(_plaque.rectTransform, (width - pw) / 2f, m, pw, ph);
            WavePreviewPanel.OnPlank(_title.rectTransform, ph);

            float dh = Mathf.Min(300f, height * 0.17f), dw = width - 2 * m;
            UiFactory.Place(_detail, m, height - m - dh, dw, dh);
            float playW = Mathf.Min(dw * 0.34f, 320f), pad = 66f; // inside the wooden border
            UiFactory.Place((RectTransform)PlayButton.transform, dw - pad - playW, (dh - 104f) / 2f, playW, 104f);
            float tw = dw - 2 * pad - playW - 20f;
            UiFactory.Place(_name.rectTransform, pad, dh * 0.16f, tw, dh * 0.3f);
            UiFactory.Place(_twist.rectTransform, pad, dh * 0.48f, tw, dh * 0.42f);

            float node = Mathf.Min(220f, width * 0.22f, height * 0.16f), nh = node * 171f / 220f;
            // On the path where the screen is tall enough; on short screens squeezed (in order) between the title and the panel.
            float topY = Mathf.Max(m + ph + nh * 0.5f, Spots[4].y * bh), bottomY = Mathf.Min(height - m - dh - nh * 0.5f - node * 0.32f, Spots[0].y * bh);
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
                float cx = Mathf.Clamp(bx + Spots[i].x * bw, node / 2f + m, width - node / 2f - m);
                float cy = Mathf.Lerp(bottomY, topY, (Spots[0].y - Spots[i].y) / (Spots[0].y - Spots[4].y));
                UiFactory.Place((RectTransform)n.Button.transform, cx - node / 2f, cy - nh / 2f, node, nh);
                var hr = n.Halo.rectTransform; // centred pivot: the halo breathes about the node (review M23)
                hr.pivot = new Vector2(0.5f, 0.5f);
                hr.anchoredPosition = new Vector2(cx, -cy);
                hr.sizeDelta = new Vector2(node * 1.5f, nh * 1.4f);
                UiFactory.Place(n.Number.rectTransform, 0f, -nh * 0.06f, node, nh * 0.8f);
                UiFactory.Place(n.Lock.rectTransform, node * 0.62f, nh * 0.44f, node * 0.36f, node * 0.42f);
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
            float sw = b.sizeDelta.x * 0.62f, sh = sw * 417f / 321f;
            UiFactory.Place(_shiba.rectTransform, b.anchoredPosition.x + b.sizeDelta.x * 0.19f, -b.anchoredPosition.y - sh * 0.78f, sw, sh);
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
            _name.text = Levels.Name(level);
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
