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

        Image _bg, _logo, _shiba, _ribbon, _starsChip, _star;
        Text _tagline, _play, _level, _stars;
        RectTransform _shibaRt;
        readonly Text[] _captions = new Text[3];
        float _w, _h, _t;

        public Button PlayButton { get; private set; }
        public Button LevelsButton { get; private set; }
        public Button CollectionButton { get; private set; }
        public Button SettingsButton { get; private set; }
        public bool IsShown => gameObject.activeSelf;
        public string PlayLabel => _play.text;
        public string LevelLabel => _level.text;
        public string StarsLabel => _stars.text;

        public static HomeScreen Create(Transform parent, Action play, Action levels, Action collection, Action settings)
        {
            var root = UiFactory.Rect("Home", parent);
            var h = root.gameObject.AddComponent<HomeScreen>();
            h._bg = UiFactory.Image("Meadow", root, new Color32(0x9C, 0xD8, 0x6A, 0xFF), raycast: true); // blocks taps to the run
            h._bg.sprite = KitArt.Meadow;
            h._logo = Art(root, "Logo", "home-logo");
            h._tagline = Label(h._logo.transform, "Tagline", 26, Ink);
            h._tagline.text = "TOSS TOYS · STOP THE MONSTERS";
            h._shiba = Art(root, "Shiba", "home-shiba");
            h._shibaRt = h._shiba.rectTransform;
            h._shibaRt.pivot = new Vector2(0.5f, 0f);

            h.PlayButton = ResultPanel.PillButton(root, "Play", "PLAY", "button-green", () => play(), out h._play);
            h._play.fontSize = 72;
            h._ribbon = Art(root, "Ribbon", "wave-plaque");
            h._level = Label(h._ribbon.transform, "Level", 34, Color.white);
            var o = h._level.gameObject.AddComponent<Outline>();
            o.effectColor = new Color32(0x9A, 0x4A, 0x10, 0xFF);
            o.effectDistance = new Vector2(2f, -2f);

            h.LevelsButton = Round(root, "Levels", "btn-levels", () => levels());
            h.CollectionButton = Round(root, "Collection", "btn-collection", () => collection());
            h.SettingsButton = Round(root, "Settings", "btn-settings", () => settings());
            string[] caps = { "LEVELS", "COLLECTION", "SETTINGS" };
            var buttons = new[] { h.LevelsButton, h.CollectionButton, h.SettingsButton };
            for (int i = 0; i < 3; i++)
            {
                h._captions[i] = Label(buttons[i].transform, "Caption", 26, Color.white);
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
            _w = width; _h = height;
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
            UiFactory.Place(_tagline.rectTransform, lw * 0.2f, lh * 0.8f, lw * 0.6f, lh * 0.14f); // on the logo's ribbon
            _tagline.fontSize = Mathf.RoundToInt(lh * 0.065f);

            float bigH = Mathf.Min(140f, height * 0.08f), bigW = Mathf.Min(width * 0.62f, 620f);
            float playY = height * 0.66f;
            float sh = Mathf.Max(120f, playY - (height * 0.07f + lh) - 40f), sw = sh * 339f / 417f;
            UiFactory.Place(_shibaRt, (width - sw) / 2f, playY - 24f - sh, sw, sh);
            _shibaRt.anchoredPosition = new Vector2(width / 2f, -(playY - 24f)); // pivot at the feet (bob)
            UiFactory.Place((RectTransform)PlayButton.transform, (width - bigW) / 2f, playY, bigW, bigH);
            float rw = bigW * 0.62f, rh = rw * 153f / 398f;
            UiFactory.Place(_ribbon.rectTransform, (width - rw) / 2f, playY + bigH - rh * 0.18f, rw, rh);
            WavePreviewPanel.OnPlank(_level.rectTransform, rh);

            float round = Mathf.Min(200f, width * 0.19f), gap = Mathf.Min(80f, width * 0.07f);
            float rowW = 3 * round + 2 * gap, ry = Mathf.Min(height - m - round - 46f, playY + bigH + rh + 60f);
            var buttons = new[] { LevelsButton, CollectionButton, SettingsButton };
            for (int i = 0; i < 3; i++)
            {
                UiFactory.Place((RectTransform)buttons[i].transform, (width - rowW) / 2f + i * (round + gap), ry, round, round);
                UiFactory.Place(_captions[i].rectTransform, -gap / 2f, round + 2f, round + gap, 40f);
                _captions[i].fontSize = 30;
            }

            float cw = 210f, ch = 74f;
            UiFactory.Place(_starsChip.rectTransform, width - m - cw, m, cw, ch);
            UiFactory.Place(_star.rectTransform, -16f, -8f, ch + 12f, ch + 12f);
            UiFactory.Place(_stars.rectTransform, ch * 0.9f, 0f, cw - ch * 0.9f - 12f, ch);
        }

        /// <summary>Shows Home with the state of the game behind it.</summary>
        /// <param name="continuing">A run is under way (CONTINUE): its wave is shown with the level.</param>
        public void Show(int level, bool continuing, int wave, int stars, int maxStars)
        {
            _play.text = continuing ? "CONTINUE" : "PLAY";
            _level.text = continuing ? $"LEVEL {level} · WAVE {wave}" : $"LEVEL {level}";
            _stars.text = $"{stars}/{maxStars}";
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
        }

        public void Hide() => gameObject.SetActive(false);

        void Update()
        {
            if (Juice.ReduceMotion || _shibaRt == null) return;
            _t += Time.unscaledDeltaTime;
            float s = 1f + 0.025f * Mathf.Sin(_t * 2.4f); // a happy little bounce
            _shibaRt.localScale = new Vector3(1f / Mathf.Sqrt(s), s, 1f);
        }
    }
}
