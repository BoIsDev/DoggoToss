using System;
using DoggoToss.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// Settings popup from the team's Google Flow design (M9): dog + gears + "SETTINGS" plaque header, a red ✕, and
    /// rows with an icon, a label and a switch — Music, Sound FX, Vibration, Reduce Motion — plus Language (English
    /// only for now), Replay tutorial and Close. Every change saves at once. Music / Sound switch between off and the
    /// default volume.
    /// </summary>
    public sealed class SettingsPanel : MonoBehaviour
    {
        static readonly Color Ink = new Color32(0x5A, 0x34, 0x18, 0xFF);
        const float ToggleW = 112f, ToggleH = 54f;
        const float BoxW = 720f, RowH = 96f, ButtonH = PopupFrame.ButtonH, Edge = PopupFrame.Top;
        public const float RowHeight = RowH, EdgeBand = Edge;

        RectTransform _panel, _content;
        Image _header, _body;
        Text _language;
        Func<Bootstrap> _boot;
        Action _closed;
        readonly System.Collections.Generic.List<(RectTransform icon, Text label, Button toggle, Image line)> _rows =
            new System.Collections.Generic.List<(RectTransform, Text, Button, Image)>();
        RectTransform _languageRow, _languageChip, _privacyRow;
        Image _privacyLine;
        /// <summary>M63: "AD PRIVACY" — the way back to the ad choices, only where the law asks for it.</summary>
        public Button PrivacyButton { get; private set; }

        public Button MusicToggle { get; private set; }
        public Button SoundToggle { get; private set; }
        public Button VibrationToggle { get; private set; }
        public Button ReduceMotionToggle { get; private set; }
        /// <summary>Kept for older callers: the Reduce Motion switch.</summary>
        public Button ReduceMotionButton => ReduceMotionToggle;
        public Button ReplayTutorial { get; private set; }
        /// <summary>M17: opens the level map (while preparing; next to Replay tutorial).</summary>
        public Button LevelsButton { get; private set; }
        public event Action LevelsRequested;
        public Button CloseButton { get; private set; }
        public Button CloseX { get; private set; }
        /// <summary>In battle the popup is the pause screen: RESUME + RESTART instead of CLOSE.</summary>
        public Button ResumeButton { get; private set; }
        public Button RestartButton { get; private set; }
        /// <summary>M22: back to Home (a battle stays paused behind it).</summary>
        public Button HomeButton { get; private set; }
        public event Action HomeRequested;
        public bool BattleMode { get; private set; }
        /// <summary>RESTART starts the run over at once (no confirm step — user's call).</summary>
        public event Action RestartRequested;
        public RectTransform Panel => _panel;
        public Sprite HeaderSprite => _header.sprite;
        public string LanguageText => _language.text;
        public bool HeaderShown => _header.gameObject.activeSelf;
        public string FallbackTitle => _fallback.gameObject.activeSelf ? _fallback.text : "";
        Text _fallback;
        public event Action ReplayTutorialRequested;

        public bool IsOn(Button toggle) => toggle.image.sprite == KitArt.Popup("toggle-on") && KitArt.Popup("toggle-on") != null
                                           || toggle.image.sprite == null && toggle.image.color == ItemPalette.Valid;

        public static SettingsPanel Create(Transform parent, Func<Bootstrap> boot)
        {
            var dim = UiFactory.Image("Settings", parent, new Color(0f, 0f, 0f, 0.55f), raycast: true);
            DimBleed.Add(dim); // M27: dark over the notch / home-indicator bands too
            UiFactory.Stretch((RectTransform)dim.transform);
            var p = dim.gameObject.AddComponent<SettingsPanel>();
            p._boot = boot;
            p._panel = UiFactory.Rect("Panel", dim.transform);
            p._body = UiFactory.Image("Body", p._panel, ItemPalette.Background, raycast: true);
            PopupFrame.Skin(p._body);
            p._content = UiFactory.Rect("Content", p._panel);

            p.MusicToggle = p.Row("icon-music", "MUSIC", () => p.Change(s => s.ToggleMusic())); // back to its last level
            p.SoundToggle = p.Row("sound", "SOUND FX", () => p.Change(s => s.ToggleSfx()));
            p.VibrationToggle = p.Row("icon-vibration", "VIBRATION", () => p.Change(s => s.Vibration = !s.Vibration));
            p.ReduceMotionToggle = p.Row("star", "REDUCE MOTION", () => p.Change(s => s.ReduceMotion = !s.ReduceMotion));
            var rmIcon = p.ReduceMotionToggle.transform.parent.Find("Icon").GetComponent<Image>();
            rmIcon.sprite = ProceduralArt.MotionIcon; // a ball with speed lines (no Flow art for this row)

            // Language: English only for now (no translations yet).
            p._languageRow = UiFactory.Rect("Language", p._content);
            var li = UiFactory.Image("Icon", p._languageRow, Color.white);
            li.sprite = KitArt.Popup("icon-language");
            li.preserveAspect = true;
            var ll = Label(p._languageRow, "Label", "LANGUAGE");
            ll.alignment = TextAnchor.MiddleLeft;
            var chip = UiFactory.Image("Chip", p._languageRow, new Color32(0xF7, 0xEC, 0xD6, 0xFF));
            p._languageChip = chip.rectTransform;
            p._language = Label(chip.transform, "Value", "ENGLISH");
            UiFactory.Stretch((RectTransform)p._language.transform);

            p._privacyRow = UiFactory.Rect("Privacy", p._content);
            p._privacyLine = UiFactory.Image("Line", p._privacyRow, new Color(0.55f, 0.38f, 0.22f, 0.25f));
            p._privacyLine.raycastTarget = false;
            var pi = UiFactory.Image("Icon", p._privacyRow, Color.white);
            pi.sprite = KitArt.Popup("gear");
            pi.preserveAspect = true;
            pi.raycastTarget = false;
            var pl = Label(p._privacyRow, "Label", "AD PRIVACY");
            pl.alignment = TextAnchor.MiddleLeft;
            p.PrivacyButton = ResultPanel.PillButton(p._privacyRow, "Change", "CHANGE", "button-orange", () => AdService.Current.ShowPrivacyOptions(), out _);

            p.ReplayTutorial = ResultPanel.PillButton(p._content, "ReplayTutorial", "TUTORIAL", "button-orange", p.Replay, out _);
            p.LevelsButton = ResultPanel.PillButton(p._content, "Levels", "LEVELS", "button-green", p.OpenLevels, out _);
            p.CloseButton = ResultPanel.PillButton(p._panel, "Close", "CLOSE", "button-green", p.Hide, out _);
            p.ResumeButton = ResultPanel.PillButton(p._panel, "Resume", "RESUME", "button-green", p.Hide, out _);
            p.RestartButton = ResultPanel.PillButton(p._panel, "Restart", "RESTART", "button-orange", p.Restart, out _);
            p.HomeButton = UiFactory.Button("Home", p._panel, "", Color.white, p.GoHome, out var hl);
            hl.text = "";
            var hs = KitArt.Popup("btn-home");
            if (hs != null) { p.HomeButton.image.sprite = hs; p.HomeButton.image.preserveAspect = true; }
            else hl.text = "HOME";

            p._header = UiFactory.Image("Header", p._panel, Color.white);
            p._header.sprite = KitArt.Popup("header-settings");
            p._header.preserveAspect = true;
            p._header.raycastTarget = false;
            p._fallback = FallbackText(p._panel);
            p._fallback.text = "SETTINGS";
            p.CloseX = UiFactory.Button("CloseX", p._panel, "", Color.white, p.Hide, out var xl);
            xl.text = "";
            var xs = KitArt.Popup("close");
            if (xs != null) { p.CloseX.image.sprite = xs; p.CloseX.image.preserveAspect = true; }
            else xl.text = "✕";
            dim.gameObject.SetActive(false);
            return p;
        }

        /// <summary>A plain headline used only when the popup art is missing (no white slab, the title still shows).</summary>
        static Text FallbackText(Transform parent)
        {
            var t = UiFactory.Text("FallbackTitle", parent, "", 72, TextAnchor.MiddleCenter, Color.white);
            t.fontStyle = FontStyle.Bold;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            var o = t.gameObject.AddComponent<Outline>();
            o.effectColor = new Color32(0x5A, 0x34, 0x18, 0xFF);
            o.effectDistance = new Vector2(4f, -4f);
            t.gameObject.SetActive(false);
            return t;
        }

        static Text Label(Transform parent, string name, string text)
        {
            var t = UiFactory.Text(name, parent, text, 36, TextAnchor.MiddleCenter, Ink);
            t.fontStyle = FontStyle.Bold;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            return t;
        }

        Button Row(string icon, string text, UnityEngine.Events.UnityAction onToggle)
        {
            var row = UiFactory.Rect(text, _content);
            var i = UiFactory.Image("Icon", row, Color.white);
            i.sprite = KitArt.Popup(icon);
            i.preserveAspect = true;
            i.raycastTarget = false;
            var l = Label(row, "Label", text);
            l.alignment = TextAnchor.MiddleLeft;
            var t = UiFactory.Button("Toggle", row, "", ItemPalette.Valid, onToggle, out var tl);
            tl.text = "";
            t.image.preserveAspect = true;
            var line = UiFactory.Image("Line", row, new Color(0.55f, 0.38f, 0.22f, 0.25f));
            line.raycastTarget = false;
            _rows.Add((row, l, t, line));
            return t;
        }

        float _lw, _lh;
        bool _overHome; // no LEVELS | TUTORIAL row: the body closes up (M59)
        bool PrivacyShown => _privacyRow.gameObject.activeSelf;
        /// <summary>Body height: shorter on the pause screen, where Replay tutorial is hidden.</summary>
        /// <summary>Body height hugging its rows: 5 rows (+ Replay tutorial while preparing) inside the wooden bands (M12c).</summary>
        public float BodyHeight => PopupFrame.BodyHeight(20f + (PrivacyShown ? 6 : 5) * RowH + (BattleMode || _overHome ? 0f : 14f + ButtonH * 0.9f) + 8f);

        public void Layout(float width, float height)
        {
            _lw = width; _lh = height;
            float BodyH = BodyHeight;
            float w = Mathf.Min(width - 2 * LayoutMath.Margin, BoxW);
            var hs = _header.sprite;
            float hw = w * 0.78f, hh = hs != null ? hw * hs.rect.height / hs.rect.width : 180f;
            float lift = hh * 0.80f, total = lift + BodyH;
            float scale = Mathf.Min(1f, (height - 2 * LayoutMath.Margin) / total);
            _panel.localScale = new Vector3(scale, scale, 1f);
            UiFactory.Place(_panel, (width - w * scale) / 2f, Mathf.Max(LayoutMath.Margin, (height - total * scale) / 2f), w, total);
            UiFactory.Place(_header.rectTransform, (w - hw) / 2f, 0f, hw, hh);
            UiFactory.Place(_fallback.rectTransform, 0f, lift - 100f, w, 100f);
            UiFactory.Place(_body.rectTransform, 0f, lift, w, BodyH);
            UiFactory.Place((RectTransform)CloseX.transform, w - 96f, lift - 40f, 104f, 104f);

            float cw = w - 96f, y = 0f;
            UiFactory.Place(_content, 48f, lift + Edge + 10f, cw, BodyH - PopupFrame.Top - PopupFrame.Bottom - 20f);
            foreach (var (row, label, toggle, line) in _rows)
            {
                UiFactory.Place(row, 0f, y, cw, RowH);
                UiFactory.Place((RectTransform)row.Find("Icon"), 8f, 20f, 56f, 56f);
                UiFactory.Place((RectTransform)label.transform, 84f, 0f, cw - 84f - 170f, RowH);
                // M59: the switch is centred on its row and lines up with the others; the finger still gets the row's height.
                UiFactory.Place((RectTransform)toggle.transform, cw - 8f - ToggleW, (RowH - ToggleH) / 2f, ToggleW, ToggleH);
                toggle.image.raycastPadding = new Vector4(-28f, -12f, -8f, -12f);
                UiFactory.Place(line.rectTransform, 8f, RowH - 2f, cw - 16f, 2f);
                y += RowH;
            }
            UiFactory.Place(_languageRow, 0f, y, cw, RowH);
            UiFactory.Place((RectTransform)_languageRow.Find("Icon"), 8f, 20f, 56f, 56f);
            UiFactory.Place((RectTransform)_languageRow.Find("Label"), 84f, 0f, cw - 300f, RowH);
            UiFactory.Place(_languageChip, cw - 210f, 16f, 202f, RowH - 32f);
            y += RowH;
            if (PrivacyShown)
            {
                UiFactory.Place(_privacyRow, 0f, y, cw, RowH);
                UiFactory.Place(_privacyLine.rectTransform, 8f, 0f, cw - 16f, 2f);
                UiFactory.Place((RectTransform)_privacyRow.Find("Icon"), 8f, 20f, 56f, 56f);
                UiFactory.Place((RectTransform)_privacyRow.Find("Label"), 84f, 0f, cw - 300f, RowH);
                UiFactory.Place((RectTransform)PrivacyButton.transform, cw - 210f, 10f, 202f, RowH - 20f);
                y += RowH;
            }
            y += 14f;
            float bw = (cw - 24f) / 2f; // LEVELS | TUTORIAL side by side
            UiFactory.Place((RectTransform)LevelsButton.transform, 0f, y, bw, ButtonH * 0.9f);
            UiFactory.Place((RectTransform)ReplayTutorial.transform, bw + 24f, y, bw, ButtonH * 0.9f);
            float by = PopupFrame.ButtonY(lift, BodyH); // M34: on the bottom wood, equal margins
            float side = PopupFrame.SideInset, hb = ButtonH; // the round HOME button sits at the left of the bottom row, same height
            UiFactory.Place((RectTransform)HomeButton.transform, side, by, hb, hb);
            float cx0 = side + hb + 16f;
            float cw2 = Mathf.Min(w * 0.5f, w - 2f * cx0); // centred on the popup, clear of HOME
            UiFactory.Place((RectTransform)CloseButton.transform, (w - cw2) / 2f, by, cw2, ButtonH);
            float x0 = cx0, half = (w - x0 - side - 16f) / 2f; // battle: HOME · RESUME | RESTART
            UiFactory.Place((RectTransform)ResumeButton.transform, x0, by, half, ButtonH);
            UiFactory.Place((RectTransform)RestartButton.transform, x0 + half + 16f, by, half, ButtonH);
        }

        /// <param name="canReplayTutorial">Only while preparing: the hints point at Prepare-screen things.</param>
        /// <param name="battle">Opened over a running battle: it is the pause screen (RESUME / RESTART).</param>
        /// <param name="overHome">Opened from Home (M22): no tutorial, LEVELS or HOME (they point at things Home covers).</param>
        public void Show(Action closed, bool canReplayTutorial = true, bool battle = false, bool overHome = false)
        {
            ReplayTutorial.interactable = canReplayTutorial;
            _closed = closed;
            BattleMode = battle;
            _overHome = overHome;
            CloseButton.gameObject.SetActive(!battle);
            ReplayTutorial.gameObject.SetActive(!battle); // the hints point at the Prepare screen: not on the pause screen
            LevelsButton.gameObject.SetActive(!battle && !overHome); // switching level mid-battle would throw the battle away
            HomeButton.gameObject.SetActive(!overHome);
            if (overHome) ReplayTutorial.gameObject.SetActive(false);
            ResumeButton.gameObject.SetActive(battle);
            RestartButton.gameObject.SetActive(battle);
            _privacyRow.gameObject.SetActive(AdService.PrivacyOptionsRequired);
            if (_lw > 0f) Layout(_lw, _lh); // the body follows its rows (pause: no Replay tutorial)
            _header.sprite = KitArt.Popup("header-settings");
            _header.gameObject.SetActive(_header.sprite != null);
            _fallback.gameObject.SetActive(_header.sprite == null);
            Render();
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            PopIn.Play(_panel, GetComponent<Image>(), 0.55f); // M35: springs in
        }

        public void Hide()
        {
            if (!gameObject.activeSelf) return;
            PopOut.Play((RectTransform)transform, _panel, 0.55f); // M56: shrinks away (a copy; the popup is closed at once)
            gameObject.SetActive(false);
            var c = _closed;
            _closed = null;
            c?.Invoke();
        }

        /// <summary>Closes without the closed callback (a new run replaced the one it belonged to).</summary>
        public void HideSilently()
        {
            _closed = null;
            gameObject.SetActive(false);
        }

        void GoHome()
        {
            HideSilently(); // a paused battle stays paused: Home's CONTINUE brings this popup back
            HomeRequested?.Invoke();
        }

        void Restart()
        {
            HideSilently();
            RestartRequested?.Invoke();
        }

        void Change(Action<GameSettings> edit)
        {
            var boot = _boot();
            edit(boot.Settings);
            boot.SaveSettings();
            AudioPlayer.Play(Sfx.Drop);
            Render();
        }

        void OpenLevels()
        {
            Hide();
            LevelsRequested?.Invoke();
        }

        void Replay()
        {
            Hide();
            ReplayTutorialRequested?.Invoke();
        }

        void Render()
        {
            var s = _boot().Settings;
            SetToggle(MusicToggle, s.MusicVolume > 0f);
            SetToggle(SoundToggle, s.SfxVolume > 0f);
            SetToggle(VibrationToggle, s.Vibration);
            SetToggle(ReduceMotionToggle, s.ReduceMotion);
        }

        static void SetToggle(Button b, bool on)
        {
            var sprite = KitArt.Popup(on ? "toggle-on" : "toggle-off");
            if (sprite != null) { b.image.sprite = sprite; b.image.color = Color.white; }
            else b.image.color = on ? ItemPalette.Valid : ItemPalette.Invalid;
        }
    }
}
