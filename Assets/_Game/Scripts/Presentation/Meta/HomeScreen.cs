using System;
using DoggoToss.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// M22 (step 4, Flow mockup "Home option A"): the screen the app opens on — the DOGGO TOSS logo, the Shiba with its
    /// tennis ball, a big PLAY (CONTINUE when a run is under way) with the level on a ribbon, round LEVELS · COLLECTION ·
    /// SETTINGS buttons and the stars earned. An overlay above the run: PLAY lifts it.
    /// </summary>
    public sealed class HomeScreen : MonoBehaviour
    {
        static readonly Color Ink = new Color32(0x5A, 0x34, 0x18, 0xFF);

        Image _bg, _logo, _shiba, _ribbon, _starsChip, _star, _frame, _bar, _playIcon;
        readonly Image[] _tags = new Image[3];
        Text _tagline, _play, _level, _stars;
        RectTransform _shibaRt;
        readonly Text[] _captions = new Text[3];
        float _t;
        int _levelSize = 34;

        public Button PlayButton { get; private set; }
        public Button LevelsButton { get; private set; }
        public Button CollectionButton { get; private set; }
        public Button SettingsButton { get; private set; }
        public bool IsShown => gameObject.activeSelf;
        public string PlayLabel => _play.text;
        public string LevelLabel => _level.text;
        public string StarsLabel => _stars.text;
        public RectTransform RibbonRect => _ribbon.rectTransform;
        public RectTransform TaglineRect => _tagline.rectTransform;

        public static HomeScreen Create(Transform parent, Action play, Action levels, Action collection, Action settings)
        {
            var root = UiFactory.Rect("Home", parent);
            var h = root.gameObject.AddComponent<HomeScreen>();
            h._bg = UiFactory.Image("Meadow", root, Color.white, raycast: true) /* white: a tint would dye the art (M25: the sky came out green) */; // blocks taps to the run
            h._bg.sprite = KitArt.Popup("home-bg") ?? KitArt.Meadow; // M25: the mockup's meadow (fences, daisies, bones)
            h._logo = Art(root, "Logo", "home-logo");
            h._tagline = Label(h._logo.transform, "Tagline", 26, Ink);
            h._tagline.text = "TOY-TOSSING ADVENTURE!"; // M32: back, now measured onto the ribbon's band (it sat below it)
            h._shiba = Art(root, "Shiba", "home-shiba");
            h._shibaRt = h._shiba.rectTransform;
            h._shibaRt.pivot = new Vector2(0.5f, 0f);

            h.PlayButton = ResultPanel.PillButton(root, "Play", "PLAY", "button-green", () => play(), out h._play);
            ResultPanel.PillFont(h._play, 72);
            h._playIcon = Art(h.PlayButton.transform, "Icon", "icon-play"); // ▶ PLAY, as in the mockup
            h._ribbon = Art(root, "Ribbon", "ribbon");
            if (h._ribbon.sprite == null) { h._ribbon.sprite = KitArt.Popup("wave-plaque"); h._ribbon.enabled = h._ribbon.sprite != null; }
            h._level = Label(h._ribbon.transform, "Level", 34, Color.white);
            var o = h._level.gameObject.AddComponent<Outline>();
            o.effectColor = new Color32(0x9A, 0x4A, 0x10, 0xFF);
            o.effectDistance = new Vector2(2f, -2f);

            h._bar = UiFactory.Image("Bar", root, new Color32(0xF6, 0xE7, 0xC8, 0xFF)); // the wooden bottom bar under the round buttons
            var bars = KitArt.Popup("home-bar");
            if (bars != null) UiSkin.Sliced(h._bar, bars, 60f);
            h.LevelsButton = Round(root, "Levels", "btn-levels", () => levels());
            h.CollectionButton = Round(root, "Collection", "btn-collection", () => collection());
            h.SettingsButton = Round(root, "Settings", "btn-settings", () => settings());
            string[] caps = { "LEVELS", "COLLECTION", "SETTINGS" };
            var buttons = new[] { h.LevelsButton, h.CollectionButton, h.SettingsButton };
            for (int i = 0; i < 3; i++)
            {
                h._tags[i] = Art(buttons[i].transform, "Tag", "wood-tag"); // each caption on its little wooden tag
                h._tags[i].preserveAspect = false;
                h._captions[i] = Label(h._tags[i].transform, "Caption", 30, Color.white);
                h._captions[i].text = caps[i];
                var co = h._captions[i].gameObject.AddComponent<Outline>();
                co.effectColor = Ink;
                co.effectDistance = new Vector2(2f, -2f);
            }

            h._starsChip = UiFactory.Image("Stars", root, new Color32(0xE9, 0xB9, 0x7A, 0xFF));
            UiSkin.Sliced(h._starsChip, KitArt.Gui(KitGui.Plaque), 22f);
            h._star = Art(h._starsChip.transform, "Star", "map-star");
            h._stars = Label(h._starsChip.transform, "Count", 34, Color.white);
            var so = h._stars.gameObject.AddComponent<Outline>();
            so.effectColor = Ink;
            so.effectDistance = new Vector2(2f, -2f);
            h._frame = UiFactory.Image("Frame", root, Color.white); // the mockup's wooden border with bone corners, over everything
            h._frame.sprite = KitArt.Popup("home-frame");
            h._frame.enabled = false; // user: no outer frame
            h._frame.gameObject.SetActive(false);
            if (h._frame.sprite != null) UiSkin.Sliced(h._frame, h._frame.sprite, 50f);
            h._frame.raycastTarget = false;
            root.gameObject.SetActive(false);
            return h;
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

        static Text Label(Transform parent, string name, int size, Color color)
        {
            var t = UiFactory.Text(name, parent, "", size, TextAnchor.MiddleCenter, color);
            t.fontStyle = FontStyle.Bold;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            return t;
        }

        static Button Round(Transform parent, string name, string sprite, UnityEngine.Events.UnityAction onClick)
        {
            var b = UiFactory.Button(name, parent, "", Color.white, onClick, out var l);
            l.text = "";
            var s = KitArt.Popup(sprite);
            if (s != null) { b.image.sprite = s; b.image.preserveAspect = true; }
            else b.image.color = new Color32(0xB0, 0x70, 0x38, 0xFF);
            return b;
        }

        public void Layout(float width, float height)
        {
            var rt = (RectTransform)transform;
            UiFactory.Place(rt, 0f, 0f, width, height);
            // The meadow covers the screen whatever its shape (it keeps its aspect and overflows the short side).
            var ms = _bg.sprite;
            float aspect = ms != null ? ms.rect.width / ms.rect.height : 0.5625f;
            float bw = Mathf.Max(width, height * aspect), bh = bw / aspect;
            UiFactory.Place(_bg.rectTransform, (width - bw) / 2f, 0f, bw, bh); // top-aligned: the sky shows behind the logo

            float m = LayoutMath.Margin;

            float lw = Mathf.Min(width * 0.84f, 820f), lh = lw * 332f / 633f;
            UiFactory.Place(_logo.rectTransform, (width - lw) / 2f, height * 0.07f, lw, lh);
            // home-logo.png (633x332): the ribbon's flat band runs ~73 %–85 % of the height between ~24 % and 76 % of the width.
            UiFactory.Place(_tagline.rectTransform, lw * 0.24f, lh * 0.735f, lw * 0.52f, lh * 0.11f);
            _tagline.fontSize = Mathf.RoundToInt(lh * 0.068f);
            while (_tagline.fontSize > 10 && _tagline.preferredWidth > lw * 0.5f) _tagline.fontSize -= 1;

            float bigH = Mathf.Min(140f, height * 0.08f), bigW = Mathf.Min(width * 0.62f, 620f);
            float playY = height * 0.66f;
            float sh = Mathf.Max(120f, playY - (height * 0.07f + lh) - 40f), sw = sh * 337f / 430f;
            UiFactory.Place(_shibaRt, (width - sw) / 2f, playY - 24f - sh, sw, sh);
            _shibaRt.anchoredPosition = new Vector2(width / 2f, -(playY - 24f)); // pivot at the feet (bob)
            UiFactory.Place((RectTransform)PlayButton.transform, (width - bigW) / 2f, playY, bigW, bigH);
            UiFactory.Place(_playIcon.rectTransform, bigW * 0.12f, bigH * 0.2f, bigH * 0.6f, bigH * 0.6f);
            ((RectTransform)_play.transform).offsetMin = new Vector2(bigH * 0.5f, ((RectTransform)_play.transform).offsetMin.y);
            float rw = bigW * 0.66f, rh = rw * 131f / 443f;
            UiFactory.Place(_ribbon.rectTransform, (width - rw) / 2f, playY + bigH + 18f, rw, rh); // user: a little below PLAY, not glued to it
            UiFactory.Stretch(_level.rectTransform);
            _level.rectTransform.offsetMax = new Vector2(-rw * 0.18f, -rh * 0.16f); // the ribbon's middle band (tails left and right)
            _level.rectTransform.offsetMin = new Vector2(rw * 0.18f, rh * 0.3f);
            _level.fontSize = _levelSize = Mathf.RoundToInt(rh * 0.36f);
            FitLabels();

            float round = Mathf.Min(200f, width * 0.19f), gap = Mathf.Min(80f, width * 0.07f);
            float rowW = 3 * round + 2 * gap, ry = height - m - round - 40f;
            UiFactory.Place(_bar.rectTransform, m - 10f, ry - 26f, width - 2 * m + 20f, round + 60f);
            var buttons = new[] { LevelsButton, CollectionButton, SettingsButton };
            for (int i = 0; i < 3; i++)
            {
                UiFactory.Place((RectTransform)buttons[i].transform, (width - rowW) / 2f + i * (round + gap), ry - 14f, round, round);
                float tw = round * 1.18f, th = round * 0.3f;
                UiFactory.Place(_tags[i].rectTransform, (round - tw) / 2f, round - th * 0.55f, tw, th);
                UiFactory.Stretch(_captions[i].rectTransform);
                _captions[i].fontSize = Mathf.RoundToInt(th * 0.5f);
            }

            float cw = 210f, ch = 74f;
            UiFactory.Place(_starsChip.rectTransform, width - m - cw, m - 6f, cw, ch);
            UiFactory.Place(_star.rectTransform, -16f, -8f, ch + 12f, ch + 12f);
            UiFactory.Place(_stars.rectTransform, ch * 0.9f, 0f, cw - ch * 0.9f - 12f, ch);
        }

        /// <summary>Shows Home with the state of the game behind it.</summary>
        /// <param name="continuing">A run is under way (CONTINUE): its wave is shown with the level.</param>
        public void Show(int level, bool continuing, int wave, int stars, int maxStars)
        {
            _play.text = continuing ? "CONTINUE" : "PLAY";
            _level.text = continuing ? $"LEVEL {level} · WAVE {wave}" : $"LEVEL {level}";
            FitLabels();
            _stars.text = $"{stars}/{maxStars}";
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            ScreenFade.In(gameObject); // M35
        }

        public void Hide() => gameObject.SetActive(false);

        /// <summary>CONTINUE and "LEVEL n · WAVE w" are longer than PLAY / LEVEL n: they shrink to stay off the ▶ and on the ribbon.</summary>
        void FitLabels()
        {
            foreach (var t in new[] { _play, _level })
            {
                var r = t.rectTransform.rect;
                if (r.width <= 0f) continue;
                t.fontSize = t == _play ? 72 : _levelSize; // start from full size each time (a shrunk WAVE label must not stick)
                while (t.fontSize > 14 && t.preferredWidth > r.width) t.fontSize -= 2;
            }
        }

        void Update()
        {
            if (Juice.ReduceMotion || _shibaRt == null) return;
            _t += Time.unscaledDeltaTime;
            float s = 1f + 0.025f * Mathf.Sin(_t * 2.4f); // a happy little bounce
            _shibaRt.localScale = new Vector3(1f / Mathf.Sqrt(s), s, 1f);
        }
    }
}
