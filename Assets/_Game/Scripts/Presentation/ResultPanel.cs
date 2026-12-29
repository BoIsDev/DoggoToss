using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Presentation
{
    /// <summary>What a finished run shows (M9: the Google Flow Victory / Defeat popups).</summary>
    public struct ResultInfo
    {
        public bool Won;
        /// <summary>Plain summary kept for logs/tests ("Victory!", "Defeat — reached wave 3").</summary>
        public string Title;
        public int Wave, WaveCount, Stars, Coins, Kills, Leaks;
        /// <summary>GD 2: on a Defeat, what got through last ("Slime got through").</summary>
        public string Cause;
        /// <summary>M14: a win with a level after this one — the main button plays it.</summary>
        public bool NextLevel;
        /// <summary>M14: the level this win just opened (0 = none).</summary>
        public int Unlocked;
        /// <summary>M37: a defeat that may be revived for a rewarded ad (once per run, an ad ready).</summary>
        public bool CanRevive;
    }

    /// <summary>
    /// Victory / Defeat popup built from the team's Google Flow kit (Resources/Kit/Popup): a header with the dog, the
    /// ribbon title and the bone label, a wooden body with a cream inset for the run's numbers, and two pill buttons.
    /// Victory: stars by HP left, "WAVE 5/5 CLEAR!", rewards (coins, foes defeated, a trophy). Defeat: the wave reached,
    /// what got through (GD 2), the coins kept. Play again stays on the root so "View bag" can hide the popup (GD 9.2).
    /// </summary>
    public sealed class ResultPanel : MonoBehaviour
    {
        static readonly Color Ink = new Color32(0x5A, 0x34, 0x18, 0xFF);
        const float BodyEdge = 150f;

        RectTransform _panel, _content, _rewardBox;
        Image _dim, _header, _body, _divider;
        readonly Image[] _stars = new Image[3];
        readonly Image[] _rewardIcons = new Image[3];
        readonly Text[] _rewardValues = new Text[3];
        readonly Text[] _rewardCaptions = new Text[3];
        /// <summary>What each reward is (M12b: "60" next to a bone did not say "defeated").</summary>
        public string[] RewardCaptions { get; private set; } = new string[0];
        public float BodyHeight => _bodyH;
        float _bodyH = 830f;
        Text _wave, _cause, _rewardLabel, _footer, _playLabel, _bagLabel;
        Color _footerInk;
        Confetti _confetti;
        ResultInfo _info;
        string _title = "";
        float _w, _h, _bagViewY = -1f;

        public Button PlayAgain { get; private set; }
        public Button ViewBag { get; private set; }
        /// <summary>M22: back to Home (its PLAY then starts the next run).</summary>
        public Button HomeButton { get; private set; }
        public RectTransform Panel => _panel;
        public string Title => _title;
        public FontStyle TitleStyle => _wave.fontStyle;
        public Sprite HeaderSprite => _header.sprite;
        public string WaveText => _wave.text;
        /// <summary>M32: the line on the defeat header's bone, by the wave reached ("SO CLOSE!" only near the end).</summary>
        public string HeaderLine => _headerLine.gameObject.activeSelf ? _headerLine.text : "";
        Text _headerLine;

        public static string DefeatLine(int wave, int waveCount) =>
            wave >= waveCount - 1 ? "SO CLOSE!" : wave >= 3 ? "GOOD EFFORT!" : wave == 2 ? "NICE TRY!" : "KEEP GOING!";
        public string CauseText => _cause.text;
        public int StarsLit { get; private set; }

        // M35 (step 5): the reveal — stars pop in turn with a rising chime, reward numbers count up.
        float _revealAge;
        int _chimed;
        int[] _rewardTargets = new int[0];
        public bool Revealing { get; private set; }
        public float StarScaleOf(int i) => _stars[i].rectTransform.localScale.x;
        /// <summary>Star i shows gold (its turn has come); before that its empty slot shows.</summary>
        public bool StarLit(int i) => i < StarsLit && _stars[i].sprite == KitArt.Popup("star");
        public string ShownReward(int i) => _rewardValues[i].text;
        public string[] RewardTexts { get; private set; } = new string[0];
        /// <summary>GD 2: "Play again" after Victory, "Try again" after Defeat.</summary>
        public string PlayAgainLabel => _playLabel.text;
        public string FooterText => _footer.text;
        /// <summary>M37: "WATCH AD · REVIVE" in the cream of a Defeat, in place of its last line.</summary>
        public Button ReviveButton { get; private set; }
        public event System.Action ReviveRequested;
        /// <summary>M63: greyed while no ad can play (hiding it would move the other buttons under the finger).</summary>
        public void SetAdReady(bool ready) { if (ReviveButton.interactable != ready) ReviveButton.interactable = ready; }
        bool ReviveShown => !_info.Won && _info.CanRevive;
        public bool BoxShown => _panel.gameObject.activeSelf;
        public bool Celebrating => _confetti.Playing;
        public bool HeaderShown => _header.gameObject.activeSelf;
        public string FallbackTitle => _fallback.gameObject.activeSelf ? _fallback.text : "";
        Text _fallback;

        public static ResultPanel Create(Transform parent, UnityEngine.Events.UnityAction onPlayAgain)
        {
            var dim = UiFactory.Image("Result", parent, new Color(0f, 0f, 0f, 0.55f), raycast: true);
            DimBleed.Add(dim); // M27: dark over the notch / home-indicator bands too
            UiFactory.Stretch((RectTransform)dim.transform);
            var p = dim.gameObject.AddComponent<ResultPanel>();
            p._dim = dim;
            p._panel = UiFactory.Rect("Panel", dim.transform);

            p._body = UiFactory.Image("Body", p._panel, ItemPalette.Background);
            PopupFrame.Skin(p._body);
            p._body.raycastTarget = true;
            p._content = UiFactory.Rect("Content", p._panel);
            for (int i = 0; i < 3; i++)
            {
                p._stars[i] = UiFactory.Image("Star" + i, p._content, Color.white);
                p._stars[i].preserveAspect = true;
                p._stars[i].rectTransform.pivot = new Vector2(0.5f, 0.5f); // M55: the slam scales about the star's middle
            }
            p._wave = Label(p._content, "Wave", 44);
            p._cause = Label(p._content, "Cause", 32);
            p._cause.fontStyle = FontStyle.Normal;
            p._divider = UiFactory.Image("Divider", p._content, new Color(0.55f, 0.38f, 0.22f, 0.35f));
            p._rewardLabel = Label(p._content, "RewardLabel", 32);
            p._rewardBox = (RectTransform)UiFactory.Image("Rewards", p._content, new Color32(0xEE, 0xDF, 0xC4, 0xFF)).transform;
            for (int i = 0; i < 3; i++)
            {
                p._rewardIcons[i] = UiFactory.Image("RewardIcon" + i, p._rewardBox, Color.white);
                p._rewardIcons[i].preserveAspect = true;
                p._rewardValues[i] = Label(p._rewardBox, "RewardValue" + i, 34);
                p._rewardValues[i].rectTransform.pivot = new Vector2(0.5f, 0.5f); // M55: the punch scales about the middle
                p._rewardCaptions[i] = Label(p._rewardBox, "RewardCaption" + i, 22);
            }
            p._footer = Label(p._content, "Footer", 34);
            p._footerInk = p._footer.color;
            p.ReviveButton = PillButton(p._content, "Revive", "WATCH AD · REVIVE (50% HP)", "button-orange", () => p.ReviveRequested?.Invoke(), out _);

            // The header goes over the body's top band: dog, ribbon title, bone label.
            p._header = UiFactory.Image("Header", p._panel, Color.white);
            p._headerLine = UiFactory.Text("HeaderLine", p._header.transform, "", 34, TextAnchor.MiddleCenter, new Color32(0x5A, 0x34, 0x18, 0xFF));
            p._headerLine.fontStyle = FontStyle.Bold;
            p._headerLine.raycastTarget = false;
            p._headerLine.horizontalOverflow = HorizontalWrapMode.Overflow;
            p._header.preserveAspect = true;
            p._header.raycastTarget = false;
            p._fallback = FallbackText(p._panel);

            p.ViewBag = PillButton(p._panel, "ViewBag", "VIEW BAG", "button-orange", p.ShowBag, out p._bagLabel);
            p.HomeButton = UiFactory.Button("Home", p._panel, "", Color.white, () => { }, out var hl);
            hl.text = "";
            var hs = KitArt.Popup("btn-home");
            if (hs != null) { p.HomeButton.image.sprite = hs; p.HomeButton.image.preserveAspect = true; }
            else hl.text = "HOME";
            // Play again lives on the root so it stays when "View bag" hides the popup (GD 9.2).
            p.PlayAgain = PillButton(dim.transform, "PlayAgain", "PLAY AGAIN", "button-green", onPlayAgain, out p._playLabel);

            p._confetti = Confetti.Create(dim.transform); // a celebration over the popup (M7 A10)...
            var crt = (RectTransform)p._confetti.transform;
            crt.offsetMax = new Vector2(0f, -LayoutMath.HudHeight); // ...but under the HUD band
            p._confetti.gameObject.AddComponent<RectMask2D>();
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

        static Text Label(Transform parent, string name, int size)
        {
            var t = UiFactory.Text(name, parent, "", size, TextAnchor.MiddleCenter, Ink);
            t.fontStyle = FontStyle.Bold;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            return t;
        }

        /// <summary>A Flow pill button (green / orange / red) with a bold white label.</summary>
        public static Button PillButton(Transform parent, string name, string text, string sprite,
            UnityEngine.Events.UnityAction onClick, out Text label)
        {
            var b = UiFactory.Button(name, parent, text, ItemPalette.Valid, onClick, out label);
            var s = KitArt.Popup(sprite);
            if (s != null) UiSkin.Sliced(b.image, s, 48f);
            label.color = Color.white;
            label.fontStyle = FontStyle.Bold;
            label.fontSize = 38;
            // M34: a long word shrinks rather than touching the pill's rounded ends.
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 24;
            label.resizeTextMaxSize = 38;
            label.verticalOverflow = VerticalWrapMode.Truncate; // M49: best fit never shrinks text allowed to overflow
            // The pill has a darker lip at the bottom: centre the word on the face, not the whole sprite.
            var lr = label.rectTransform;
            lr.offsetMin = new Vector2(lr.offsetMin.x + 22f, lr.offsetMin.y + 16f);
            lr.offsetMax = new Vector2(lr.offsetMax.x - 22f, lr.offsetMax.y);
            var o = label.gameObject.AddComponent<Outline>();
            o.effectColor = sprite == "button-green" ? new Color32(0x2E, 0x6B, 0x12, 0xFF)
                : sprite == "button-red" ? new Color32(0x8A, 0x1A, 0x14, 0xFF) : new Color32(0x9A, 0x4A, 0x10, 0xFF);
            o.effectDistance = new Vector2(2.5f, -2.5f);
            return b;
        }

        /// <summary>
        /// M59: a pill's icon and word as one group in the middle of its face (▶ PLAY), the word shrinking to keep off the
        /// ends. Call it again when the word changes. <paramref name="mirrored"/>: the icon is flipped about its left edge (◀).
        /// </summary>
        public static void GroupPill(Text label, Image icon, int size, float iconPart, bool mirrored = false)
        {
            var pill = ((RectTransform)label.transform.parent).sizeDelta;
            if (pill.x <= 0f || pill.y <= 0f) return;
            float side = pill.y * iconPart, gap = side * 0.3f;
            PillFont(label, size);
            while (label.fontSize > 14 && side + gap + label.preferredWidth > pill.x * 0.84f) PillFont(label, label.fontSize - 2);
            float x = (pill.x - side - gap - label.preferredWidth) / 2f;
            UiFactory.Place(icon.rectTransform, mirrored ? x + side : x, (pill.y - 16f - side) / 2f, side, side); // 16: the pill's lip
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            var lr = label.rectTransform;
            lr.offsetMin = new Vector2(x + side + gap, lr.offsetMin.y);
            lr.offsetMax = new Vector2(-x, lr.offsetMax.y);
        }

        /// <summary>
        /// Sets a pill label's size. Best fit (M34) caps the word at resizeTextMaxSize, so a big pill (Home PLAY,
        /// BATTLE) must raise the cap too, or its word renders at 38 and its preferredWidth-based centring is off.
        /// </summary>
        public static void PillFont(Text label, int size)
        {
            label.fontSize = size;
            label.resizeTextMaxSize = size;
            label.resizeTextMinSize = Mathf.Min(label.resizeTextMinSize, size);
            // The big pills are laid out around their word at this exact size (PLAY, BATTLE with its ▶): best fit still
            // shrank BATTLE to 14 (its label rect is cut to the word), so they draw at their size, as before M34.
            label.resizeTextForBestFit = false;
        }

        // ---- Layout -------------------------------------------------------------------------------------------------

        float W => Mathf.Min(_w - 2 * LayoutMath.Margin, 760f);
        const float ButtonH = PopupFrame.ButtonH, ReviveH = 88f;

        float HeaderH(float w)
        {
            var s = _header.sprite;
            float aspect = s != null ? s.rect.width / s.rect.height : 1.8f;
            return w * 1.12f / aspect;
        }

        /// <summary>Header height above the body's top edge (the ribbon overlaps the body's wooden band).</summary>
        float HeaderLift(float w) => HeaderH(w) * (_info.Won ? 0.70f : 0.72f);

        public void Layout(float width, float height, float bagViewY = -1f)
        {
            _w = width; _h = height; _bagViewY = bagViewY;
            if (W <= 0f) return; // not laid out yet: the first Relayout places it
            // The body is as tall as what it holds (M12b: Defeat had a hole under its last line).
            float contentH = _info.Won ? 4f + 112f + 22f + 62f + 46f + 162f + 44f + 8f : 14f + 70f + 52f + 16f + 46f + 162f + 44f + 8f;
            if (ReviveShown) contentH += ReviveH - 44f;
            _bodyH = PopupFrame.BodyHeight(contentH + 12f);
            float BodyH = _bodyH;
            float w = W, lift = HeaderLift(w), total = lift + BodyH;
            float scale = Mathf.Min(1f, (height - LayoutMath.HudHeight - 2 * LayoutMath.Margin) / total); // short screens
            _panel.localScale = new Vector3(scale, scale, 1f);
            float px = (width - w * scale) / 2f, py = Mathf.Max(LayoutMath.HudHeight, (height - total * scale) / 2f);
            UiFactory.Place(_panel, px, py, w, total);

            float hw = w * 1.12f, hh = HeaderH(w);
            UiFactory.Place(_header.rectTransform, (w - hw) / 2f, 0f, hw, hh);
            // On the bone of header-defeat-blank (720x364): centre (50 %, 84.5 %), the label band ~27 % x 11 %.
            UiFactory.Place(_headerLine.rectTransform, hw * 0.34f, hh * 0.775f, hw * 0.32f, hh * 0.135f);
            _headerLine.fontSize = Mathf.RoundToInt(hh * 0.095f);
            while (_headerLine.fontSize > 10 && _headerLine.preferredWidth > hw * 0.32f) _headerLine.fontSize -= 1;
            UiFactory.Place(_fallback.rectTransform, 0f, lift - 110f, w, 100f);
            UiFactory.Place(_body.rectTransform, 0f, lift, w, BodyH);

            // Cream inset: inside the body's top/bottom wooden bands.
            float top = lift + PopupFrame.Top + 6f, innerH = BodyH - PopupFrame.Top - PopupFrame.Bottom - 12f;
            UiFactory.Place(_content, 40f, top, w - 80f, innerH);
            float cw = w - 80f, y = 4f;
            if (_info.Won)
            {
                const float star = 92f, starGap = 32f; // M62: the art fills its square now (blank sides shifted the row left)
                for (int i = 0; i < 3; i++)
                    UiFactory.Place(_stars[i].rectTransform, cw / 2f + (i - 1) * (star + starGap), y + (i == 1 ? 0f : 14f) + star / 2f, star, star); // centre-pivoted
                y += star + 42f;
                UiFactory.Place(_wave.rectTransform, 0f, y, cw, 54f); y += 62f;
            }
            else
            {
                UiFactory.Place(_wave.rectTransform, 0f, y + 10f, cw, 54f); y += 70f;
                UiFactory.Place(_cause.rectTransform, 0f, y, cw, 42f); y += 52f;
                UiFactory.Place(_divider.rectTransform, 20f, y, cw - 40f, 3f); y += 16f;
            }
            UiFactory.Place(_rewardLabel.rectTransform, 0f, y, cw, 42f); y += 46f;
            UiFactory.Place(_rewardBox, 16f, y, cw - 32f, 150f);
            int n = RewardTexts.Length;
            float slot = (cw - 32f) / Mathf.Max(1, n);
            for (int i = 0; i < 3; i++)
            {
                UiFactory.Place(_rewardIcons[i].rectTransform, i * slot + (slot - 66f) / 2f, 6f, 66f, 66f);
                UiFactory.Place(_rewardValues[i].rectTransform, i * slot + slot / 2f, 94f, slot, 40f); // centre-pivoted
                UiFactory.Place(_rewardCaptions[i].rectTransform, i * slot, 112f, slot, 30f);
            }
            y += 162f;
            UiFactory.Place(_footer.rectTransform, 0f, y, cw, 44f);
            UiFactory.Place((RectTransform)ReviveButton.transform, cw * 0.05f, y, cw * 0.90f, ReviveH);

            // Buttons sit in the bottom wooden band.
            // Bottom row: HOME (round) · PLAY AGAIN / NEXT LEVEL · VIEW BAG.
            // M34: the shared popup frame — the row on the bottom wood with equal margins, inset like the sides.
            float side = PopupFrame.SideInset, gap = 16f, hb = PopupFrame.ButtonH;
            float by = PopupFrame.ButtonY(lift, BodyH), avail = w - 2 * side - hb - 2 * gap;
            float pw = avail * 0.55f, bw = avail - pw, x0 = side;
            UiFactory.Place((RectTransform)HomeButton.transform, x0, by, hb, hb);
            float left = x0 + hb + gap;
            UiFactory.Place((RectTransform)ViewBag.transform, left + pw + gap, by, bw, ButtonH);
            _playX = left; _playY = by; _playW = pw;
            PlacePlayAgain();
        }

        float _playX, _playY, _playW;

        void PlacePlayAgain()
        {
            var rt = (RectTransform)PlayAgain.transform;
            if (BoxShown)
            {
                // Same spot as inside the popup, in root space (Play again is not a child of the panel).
                float s = _panel.localScale.x;
                var p = _panel.anchoredPosition;
                UiFactory.Place(rt, p.x + _playX * s, -p.y + _playY * s, _playW * s, ButtonH * s);
            }
            else
            {
                float y = _bagViewY >= 0f ? _bagViewY : _h - LayoutMath.Margin - 120f; // viewing the bag: clear of it
                UiFactory.Place(rt, (_w - 420f) / 2f, y, 420f, 96f);
            }
        }

        // ---- Showing ------------------------------------------------------------------------------------------------

        /// <summary>Old entry point (tests, quick previews): a title and the outcome, no numbers.</summary>
        public void Show(string title, bool defeat = false) =>
            Show(new ResultInfo { Won = !defeat, Title = title, Wave = 5, WaveCount = 5, Stars = defeat ? 0 : 3 });

        public void Show(ResultInfo info)
        {
            _info = info;
            _title = info.Cause != null && !info.Won ? info.Title + "\n" + info.Cause : info.Title;
            var tweens = GetComponentInParent<Tweener>();
            if (tweens != null) tweens.Complete(_panel); // a pop still running would restore an old size later
            var blank = info.Won ? null : KitArt.Popup("header-defeat-blank");
            _header.sprite = info.Won ? KitArt.Popup("header-victory") : blank ?? KitArt.Popup("header-defeat");
            _headerLine.text = DefeatLine(info.Wave, info.WaveCount);
            if (_w > 0f) { float hw = _header.rectTransform.rect.width; _headerLine.fontSize = Mathf.RoundToInt(_header.rectTransform.rect.height * 0.095f);
                while (_headerLine.fontSize > 10 && hw > 0f && _headerLine.preferredWidth > hw * 0.32f) _headerLine.fontSize -= 1; }
            _headerLine.gameObject.SetActive(!info.Won && blank != null);
            _header.gameObject.SetActive(_header.sprite != null);
            _fallback.text = info.Won ? "VICTORY!" : "DEFEAT";
            _fallback.gameObject.SetActive(_header.sprite == null);
            StarsLit = info.Won ? Mathf.Clamp(info.Stars, 0, 3) : 0;
            for (int i = 0; i < 3; i++)
            {
                _stars[i].gameObject.SetActive(info.Won);
                _stars[i].sprite = KitArt.Popup(i < StarsLit ? "star" : "star-empty");
                _stars[i].enabled = _stars[i].sprite != null; // no white squares without the art
            }
            _wave.text = info.Won ? $"WAVE {info.Wave}/{info.WaveCount} CLEAR!" : $"REACHED WAVE {info.Wave}/{info.WaveCount}";
            _cause.text = info.Won ? "" : info.Cause ?? "";
            _cause.gameObject.SetActive(!info.Won);
            _divider.gameObject.SetActive(!info.Won);
            _rewardLabel.text = info.Won ? "REWARDS:" : "REWARD EARNED:";
            _footer.color = info.Won && info.Unlocked > 0 ? new Color32(0x2E, 0x8B, 0x2E, 0xFF) : _footerInk;
            _footer.text = info.Won && info.Unlocked > 0 ? $"LEVEL {info.Unlocked} UNLOCKED!" : info.Won ? (info.Leaks == 0 ? "PERFECT DEFENCE!" : $"{info.Leaks} GOT THROUGH") : "BETTER LUCK NEXT TIME!";
            RewardTexts = info.Won ? new[] { "+" + info.Coins, info.Kills.ToString(), "+1" } : new[] { "+" + info.Coins };
            RewardCaptions = info.Won ? new[] { "COINS", "DEFEATED", "WIN" } : new[] { "COINS" };
            string[] icons = { "reward-coins", null, "reward-trophy" }; // defeated: an enemy face, not a bone
            for (int i = 0; i < 3; i++)
            {
                bool on = i < RewardTexts.Length;
                _rewardIcons[i].gameObject.SetActive(on);
                _rewardValues[i].gameObject.SetActive(on);
                _rewardCaptions[i].gameObject.SetActive(on);
                if (!on) continue;
                _rewardIcons[i].sprite = icons[i] != null ? KitArt.Popup(icons[i]) : GameArt.Enemy('B');
                _rewardCaptions[i].text = RewardCaptions[i];
                _rewardIcons[i].enabled = _rewardIcons[i].sprite != null;
                _rewardValues[i].text = RewardTexts[i];
            }
            _playLabel.text = info.Won ? (info.NextLevel ? "NEXT LEVEL" : "PLAY AGAIN") : "TRY AGAIN";
            ReviveButton.gameObject.SetActive(ReviveShown);
            ReviveButton.interactable = true;
            _footer.gameObject.SetActive(!ReviveShown);

            _panel.gameObject.SetActive(true);
            ViewBag.gameObject.SetActive(true);
            _dim.color = new Color(0f, 0f, 0f, 0.55f);
            _dim.raycastTarget = true;
            Layout(_w, _h, _bagViewY);
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            if (info.Won) _confetti.Play(_w, _h - LayoutMath.HudHeight); else _confetti.Stop();
            Pop();
            if (info.Won) Haptics.Pulse(HapticKind.Heavy);
            StartReveal();
        }

        void StartReveal()
        {
            _rewardTargets = new int[RewardTexts.Length];
            for (int i = 0; i < RewardTexts.Length; i++)
                if (!int.TryParse(RewardTexts[i].TrimStart('+'), out _rewardTargets[i])) _rewardTargets[i] = -1; // shown as is
            _revealAge = 0f;
            _chimed = 0;
            _landed = 0;
            _punched = false;
            Revealing = !Juice.ReduceMotion;
            ApplyReveal();
        }

        /// <summary>Jumps to the end of the reveal (a tap on the popup, captures, Reduce Motion).</summary>
        public void FinishReveal()
        {
            if (!Revealing) return;
            _revealAge = RewardReveal.Duration(StarsLit) + 1f;
            _chimed = _landed = StarsLit;
            _punched = true;
            if (_shaking) { _content.anchoredPosition = _contentRest; _shaking = false; }
            _shakeAge = ShakeTime;
            ApplyReveal();
            Revealing = false;
        }

        void Update()
        {
            if (!Revealing) return;
            _revealAge += Time.unscaledDeltaTime;
            while (_chimed < StarsLit && _revealAge >= RewardReveal.StarStart(_chimed))
            {
                AudioPlayer.Play(Sfx.Coin, 1f + 0.15f * _chimed);
                _chimed++;
            }
            // M55: each star hits its slot with a puff of gold dust and a little shake; the totals sparkle when they punch.
            while (_landed < StarsLit && _revealAge >= RewardReveal.StarLands(_landed))
            {
                Dust().Burst(InContent(_stars[_landed].rectTransform), StarDust, 8, 300f);
                _shakeAge = 0f;
                _landed++;
            }
            if (!_punched && _revealAge >= RewardReveal.CountTo)
            {
                _punched = true;
                for (int i = 0; i < _rewardTargets.Length; i++)
                    if (_rewardTargets[i] > 0 && _rewardValues[i].gameObject.activeInHierarchy)
                        Dust().Burst(InContent(_rewardValues[i].rectTransform), StarDust, 5, 200f);
            }
            Shake(Time.unscaledDeltaTime);
            ApplyReveal();
            if (RewardReveal.Done(_revealAge, StarsLit)) Revealing = false;
        }

        void ApplyReveal()
        {
            float t = Revealing ? _revealAge : float.MaxValue;
            for (int i = 0; i < 3; i++)
            {
                if (i >= StarsLit) { _stars[i].rectTransform.localScale = Vector3.one; continue; }
                // An empty slot until this star's turn, then the gold star pops over it.
                float k = RewardReveal.StarScale(i, t);
                var lit = KitArt.Popup("star");
                _stars[i].sprite = k > 0f ? lit : KitArt.Popup("star-empty") ?? lit;
                _stars[i].rectTransform.localScale = Vector3.one * (k > 0f ? k : 1f); // M55: slams down from 3x
                var c = _stars[i].color; c.a = k > 0f ? RewardReveal.StarAlpha(i, t) : 1f; _stars[i].color = c;
                if (k > 1.01f) _stars[i].transform.SetAsLastSibling(); // the big falling star passes over its neighbours
            }
            float punch = RewardReveal.CountScale(t), gold = RewardReveal.CountGold(t);
            for (int i = 0; i < _rewardTargets.Length; i++)
            {
                if (_rewardTargets[i] < 0) { _rewardValues[i].text = RewardTexts[i]; continue; }
                int v = RewardReveal.CountUp(_rewardTargets[i], t);
                _rewardValues[i].text = RewardTexts[i].StartsWith("+") ? "+" + v : v.ToString();
                _rewardValues[i].rectTransform.localScale = new Vector3(punch, punch, 1f);
                _rewardValues[i].color = Color.Lerp(Ink, Gold, gold);
            }
        }

        static readonly Color StarDust = new Color32(0xFF, 0xE0, 0x6A, 0xFF), Gold = new Color32(0xE8, 0x9A, 0x00, 0xFF);
        const float ShakeTime = 0.25f, ShakePx = 7f;
        int _landed;
        bool _punched;
        float _shakeAge = ShakeTime;
        Vector2 _contentRest;
        bool _shaking;
        ParticleBurst _dust;

        ParticleBurst Dust()
        {
            if (_dust == null) _dust = ParticleBurst.Create(_content, 40);
            _dust.transform.SetAsLastSibling();
            return _dust;
        }

        /// <summary>A rect's centre in the content's space (x right, y down), where the dust lives.</summary>
        Vector2 InContent(RectTransform r)
        {
            Vector3 world = r.TransformPoint(r.rect.center);
            Vector3 local = _content.InverseTransformPoint(world);
            return new Vector2(local.x - _content.rect.xMin, _content.rect.yMax - local.y);
        }

        /// <summary>The content jolts for a moment when a star lands (Reduce Motion never starts a reveal).</summary>
        void Shake(float dt)
        {
            if (_shakeAge >= ShakeTime) return;
            if (!_shaking) { _contentRest = _content.anchoredPosition; _shaking = true; }
            _shakeAge += dt;
            if (_shakeAge >= ShakeTime) { _content.anchoredPosition = _contentRest; _shaking = false; return; }
            float k = 1f - _shakeAge / ShakeTime;
            _content.anchoredPosition = _contentRest + new Vector2(Mathf.Sin(_shakeAge * 90f) * ShakePx * k, Mathf.Cos(_shakeAge * 70f) * ShakePx * 0.5f * k);
        }

        /// <summary>The popup springs in (Reduce Motion: appears at once).</summary>
        void Pop()
        {
            var tweens = GetComponentInParent<Tweener>();
            if (tweens == null || Juice.ReduceMotion) return;
            float rest = _panel.localScale.x;
            tweens.Scale(_panel, rest * 0.8f, rest, 0.28f, Ease.OutBack, centered: true);
        }

        /// <summary>GD 9.2: look at the final bag — the popup goes, the field shows, Play again stays.</summary>
        void ShowBag()
        {
            FinishReveal(); // no chimes behind a hidden popup
            var tweens = GetComponentInParent<Tweener>();
            if (tweens != null) tweens.Complete(_panel);
            PopOut.Play((RectTransform)transform, _panel, _dim.color.a); // M56: the popup shrinks away, the bag shows
            _panel.gameObject.SetActive(false);
            _dim.color = Color.clear;
            _dim.raycastTarget = false;
            PlacePlayAgain();
        }

        public void Hide()
        {
            if (_confetti != null) _confetti.Stop();
            if (gameObject.activeSelf && _panel.gameObject.activeSelf)
            {
                var tweens = GetComponentInParent<Tweener>();
                if (tweens != null) tweens.Complete(_panel);
                PopOut.Play((RectTransform)transform, _panel, _dim.color.a, (RectTransform)PlayAgain.transform); // M56: shrinks away
            }
            gameObject.SetActive(false);
        }
    }
}
