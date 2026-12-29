using System.Linq;
using System.Text;
using DoggoToss.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// Drives a RunFlow on screen: Battle button + next-wave preview in Prepare, the fixed-step battle loop with
    /// pause/speed, and the result overlay. Inventory editing stays with PrepareScreen (locked outside Prepare).
    /// </summary>
    [RequireComponent(typeof(PrepareScreen))]
    public sealed class RunScreen : MonoBehaviour
    {
        const int MaxStepsPerFrame = 8;

        PrepareScreen _screen;
        RunFlow _flow;
        double _accumulator;
        bool _paused;
        float _hitStopLeft, _hitStopCooldown;
        /// <summary>Real seconds after a hit-stop before another may start: crits can come every few ticks.</summary>
        const float HitStopCooldown = 0.4f;

        /// <summary>Seconds of hit-stop still pending (0 when none).</summary>
        public float HitStopRemaining => _hitStopLeft;
        float _slowMoLeft;
        /// <summary>M7 A4: real seconds of boss-kill slow motion left (the battle runs at SlowMoRate).</summary>
        public float SlowMoRemaining => _slowMoLeft;
        const float SlowMoTime = 0.4f, SlowMoRate = 0.3f;

        /// <summary>Brief sim freeze for crits / boss kills (prompt §10). Never stacks; off with Reduce Motion.</summary>
        public void RequestHitStop(float seconds)
        {
            if (Juice.ReduceMotion || _hitStopLeft > 0f || _hitStopCooldown > 0f) return;
            _hitStopLeft = seconds;
            _hitStopCooldown = seconds + HitStopCooldown;
        }

        public Button BattleButton { get; private set; }
        /// <summary>M7c: the bag's damage / speed / crit / anti-air over the backpack.</summary>
        public BagStatsBar StatsBar { get; private set; }
        public RunFlow Flow => _flow;
        public Image BattleGlow { get; private set; }

        /// <summary>M55 (user's pick "Thở"): the ready BATTLE button swells and shrinks by 4 % about its middle.</summary>
        public static float BreathAt(float time) => 1f + 0.04f * Mathf.Sin(time * Mathf.PI * 2f / BreathPeriod);
        public const float BreathPeriod = 1.2f;
        PressFeel _battlePress;

        void Breathe()
        {
            if (_flow == null) return;
            if (_battlePress == null) _battlePress = BattleButton.GetComponent<PressFeel>();
            if (_battlePress != null && _battlePress.Active) return; // the press owns the button until it springs back
            float k = !BattleButton.interactable || Juice.ReduceMotion ? 1f : BreathAt(Time.unscaledTime);
            var l = _screen.Layout;
            var rt = (RectTransform)BattleButton.transform;
            rt.localScale = new Vector3(k, k, 1f);
            rt.anchoredPosition = new Vector2(l.BattleX + l.BattleW * (1f - k) / 2f, -l.BattleY - l.BattleH * (1f - k) / 2f);
        }
        /// <summary>M10: the Flow "Option 2B" wave preview (plaque, enemy slots, NEW! silhouettes).</summary>
        public WavePreviewPanel WavePanel { get; private set; }
        /// <summary>The "WAVE n" title on the preview plaque.</summary>
        public Text PreviewText => WavePanel.TitleText;
        public ShopView Shop { get; private set; }
        public Text SummaryText { get; private set; }
        public Text ThreatText { get; private set; }
        /// <summary>M32 (review): the cream card holding the WAVE badge, the wave summary and the "New: …" line.</summary>
        public Image InfoCard { get; private set; }
        /// <summary>M49 (user): "No anti-air toy!" is a red line in the WAVE card (was a tag under BATTLE).</summary>
        public Text AntiAirWarning { get; private set; }
        bool _warnOn;
        /// <summary>Full "Next: Blue Slime ×5, …" list (the screen shows "Wave N" + enemy icons, like the demo).</summary>
        public string PreviewSummary { get; private set; } = "";
        public int PreviewIconCount => WavePanel.SlotCount;
        public RectTransform PreviewIconRect(int i) => WavePanel.IconRect(i);
        public RectTransform PreviewCountRect(int i) => WavePanel.ChipRect(i);

        static Text Outlined(Text t, Color color)
        {
            t.color = color;
            t.fontStyle = FontStyle.Bold;
            var o = t.gameObject.AddComponent<Outline>();
            o.effectColor = new Color32(0x3A, 0x24, 0x12, 0xFF);
            o.effectDistance = new Vector2(2f, -2f);
            return t;
        }
        Text _battleLabel;
        public string BattleLabel => _battleLabel.text;
        public BattleView Battle { get; private set; }
        public ResultPanel Result { get; private set; }
        public SettingsPanel Settings { get; private set; }
        /// <summary>M14: the five level cards (HUD level chip while preparing).</summary>
        public LevelMapPanel LevelMap { get; private set; }
        /// <summary>M22: the screen the app opens on (an overlay above everything of the run).</summary>
        public HomeScreen Home { get; private set; }
        /// <summary>M24: the enemy collection (from Home).</summary>
        public CollectionScreen Collection { get; private set; }
        /// <summary>M29: "QUIT GAME?" for Android back on Home.</summary>
        public QuitPopup QuitPopup { get; private set; }
        /// <summary>M64: the birth-year question of the first launch, over Home.</summary>
        public AgePopup AgePopup { get; private set; }
        /// <summary>M44: the start-kit choice of levels 2–5.</summary>
        public KitPopup KitPopup { get; private set; }
        /// <summary>M14: "LEVEL n · name" when a run starts.</summary>
        public BannerView LevelBanner { get; private set; }
        public TutorialOverlay Tutorial { get; private set; }
        float _resultDelay;
        string _resultTitle;
        /// <summary>Name of the last enemy that leaked this battle (the Defeat cause), or null.</summary>
        string _lastLeaker;
        /// <summary>GD 9.1: the death dust finishes before the result opens.</summary>
        public const float ResultDelay = 0.6f;
        /// <summary>M37: the rewarded-ad stand-in.</summary>
        public FakeAds Ads { get; private set; }
        /// <summary>Tests: re-renders the shop and Prepare texts after changing coins directly.</summary>
        public void RefreshPrepareForTests() { RefreshPrepare(); Shop.Bind(_flow); }
        /// <summary>The fixed painted meadow behind everything (demo: the arena never moves between phases).</summary>
        public ArenaBackground Arena { get; private set; }
        public HudView Hud => _screen.Hud;
        /// <summary>M47 (user): battles run at 2x by default; the dev button cycles 2x → 4x → 1x.</summary>
        public float Speed { get; private set; } = 2f;

        public bool Paused
        {
            get => _paused;
            set
            {
                _paused = value;
                RefreshHud();
                SyncPauseSettings();
                _screen.Hud.Heartbeat = _flow != null && _flow.Phase == RunPhase.Battle && !_paused; // no lub-dub under Pause/Settings
            }
        }

        public void Bind(RunFlow flow)
        {
            if (_screen == null) Build();
            if (_flow != null)
            {
                _flow.PhaseChanged -= OnPhaseChanged;
                _flow.Inventory.Changed -= RefreshPrepare;
                _flow.Shop.Changed -= RefreshPrepare;
            }
            _flow = flow;
            _settings = Boot != null ? Boot.Settings : null;
            _lastPhase = null;
            _clearHoldLeft = 0f; // a hold from the last run never resumes into this one
            _previewWait = -1f;
            _flow.PhaseChanged += OnPhaseChanged;
            _flow.Inventory.Changed += RefreshPrepare;
            _flow.Shop.Changed += RefreshPrepare;
            Shop.Bind(flow);
            _paused = false;
            _accumulator = 0;
            _resultDelay = 0f;
            if (Settings != null && Settings.gameObject.activeSelf) Settings.HideSilently();
            if (LevelMap != null) LevelMap.Hide();
            if (Home != null) Home.Hide(); // a new run plays at once (the launch shows Home after binding)
            if (Collection != null) Collection.Hide();
            Relayout();
            OnPhaseChanged();
            StartTutorialIfNeeded();
            ShowLevelBanner();
            ShowKitPopupIfPending();
            // While big, the wave preview draws over the tutorial bubble; once it folds into its badge the bubble shows.
            if (WavePanel.Expanded) WavePanel.transform.SetAsLastSibling();
        }

        Bootstrap Boot => GetComponentInParent<Bootstrap>();

        /// <summary>M22: Home over the run. A battle stays paused behind it; CONTINUE returns to it.</summary>
        public void ShowHome()
        {
            var boot = Boot;
            if (_flow == null || boot == null) return;
            FinishClearHold(); // M35 review: the field's beat ends before Home covers it
            bool finished = _flow.Phase == RunPhase.Victory || _flow.Phase == RunPhase.Defeat;
            bool battle = _flow.Phase == RunPhase.Battle;
            if (battle && !_paused) Paused = true;
            if (Settings.gameObject.activeSelf) Settings.HideSilently();
            LevelMap.Hide();
            bool continuing = !finished && (battle || _flow.Wave > 1);
            int stars = 0;
            for (int l = 1; l <= Levels.Count; l++) stars += boot.Settings.BestStars(l);
            Home.Show(finished ? boot.Settings.Level : boot.Level, continuing, _flow.Wave, stars, 3 * Levels.Count);
        }

        /// <summary>
        /// M29: Android back (Escape). Closes the top layer first — quit question, collection, map, settings/pause (resumes),
        /// the wave popup — then: Home asks to quit, a finished run or preparing goes Home, a battle pauses.
        /// </summary>
        public void Back()
        {
            if (_flow == null) return;
            if (Ads != null && Ads.Showing) { Ads.CloseButton.onClick.Invoke(); return; } // back closes the ad: no reward
            FinishClearHold();
            if (QuitPopup.IsShown) { QuitPopup.Hide(); return; }
            if (Collection.IsShown) { Collection.Hide(); return; }
            if (LevelMap.gameObject.activeSelf) { LevelMap.Hide(); return; }
            if (Settings.gameObject.activeSelf) { Settings.Hide(); return; } // in battle its closed callback resumes
            if (Home.IsShown) { QuitPopup.Show(); return; }
            if (WavePanel.Expanded) { WavePanel.CloseTap(); return; }
            if (_flow.Phase == RunPhase.Battle) { Paused = true; return; }
            ShowHome();
        }

        /// <summary>M64: no ads before the player's age group is known; asked once.</summary>
        public void AskAgeIfUnknown()
        {
            var boot = Boot;
            if (boot == null || boot.Settings.Age != AgeGroup.Unknown) return;
            AgePopup.Show(group => { boot.Settings.Age = group; boot.SaveSettings(); });
        }

        void PlayFromHome()
        {
            Home.Hide();
            var boot = Boot;
            if (_flow == null || boot == null) return;
            if (_flow.Phase == RunPhase.Victory || _flow.Phase == RunPhase.Defeat) { boot.PlayAgain(); return; }
            SyncPauseSettings(); // a paused battle gets its pause popup back
        }
        GameSettings _settings; // cached for battle frames (no lookups per event)

        /// <summary>M14: a new run names its level ("LEVEL 3" over "Shell Shock") for a moment.</summary>
        void ShowLevelBanner()
        {
            var boot = Boot;
            int level = boot != null ? boot.Level : 1;
            ClearBanner.Hide();
            if (Tutorial.IsShown) { LevelBanner.Hide(); _bannerText = null; return; } // the first-run tutorial talks first (review M14)
            _bannerText = LevelBannerText(level);
            LevelBanner.Hide();
            if (!WavePanel.Open && !_flow.KitPending) ShowPendingBanner(); // else it follows the wave popup (review M18)
        }

        string _bannerText;

        /// <summary>"LEVEL 3" over "SHELL SHOCK" over the level's twist, as the level banner shows it.</summary>
        public static string LevelBannerText(int level) =>
            $"<size=34>LEVEL {level}</size>\n<size=54>{Levels.Name(level).ToUpperInvariant()}</size>\n<size=26>{Levels.Twist(level)}</size>";

        /// <summary>
        /// M44: a run on levels 2–5 opens on its kit choice; once chosen, the wave preview opens as for any new wave and
        /// the level's banner follows it. Home (at launch) covers the popup until PLAY.
        /// </summary>
        void ShowKitPopupIfPending()
        {
            if (_flow == null || !_flow.KitPending) { KitPopup.Hide(); return; }
            var flow = _flow;
            int level = Boot != null ? Boot.Level : 1;
            KitPopup.Show($"Level {level} · {Levels.Name(level)}", flow.Balance, index =>
            {
                if (flow != _flow || !flow.ChooseKit(index)) return;
                AudioPlayer.Play(Sfx.Buy);
                WavePanel.Expand();
                WavePanel.transform.SetAsLastSibling();
                StartTutorialIfNeeded(); // a first run on levels 2-5 (or a replayed tutorial) starts once the bag is filled
            });
        }

        void ShowPendingBanner()
        {
            if (_bannerText == null) return;
            LevelBanner.transform.SetAsLastSibling(); // above the bag (it takes no taps)
            LevelBanner.Show(_bannerText, 2.6f);
            _bannerText = null;
        }

        /// <summary>First run only (or after "Replay tutorial"), and only while preparing.</summary>
        void StartTutorialIfNeeded()
        {
            var boot = Boot;
            Tutorial.Stop();
            if (boot == null || boot.Settings == null || boot.Settings.TutorialDone || _flow.Phase != RunPhase.Prepare || _flow.KitPending) return;
            Tutorial.Begin(() => _flow.Phase);
            Settings.transform.SetAsLastSibling();
        }

        void Build()
        {
            _screen = GetComponent<PrepareScreen>();
            var stage = _screen.Stage;
            // M28 (user): the same Flow pill as Home's ▶ PLAY — green, white ▶ before the word (was the old kit button, ▶ after).
            BattleButton = ResultPanel.PillButton(stage, "BattleButton", "BATTLE", "button-green", StartBattle, out _battleLabel);
            ResultPanel.PillFont(_battleLabel, 64);
            var play = UiFactory.Image("PlayIcon", BattleButton.transform, Color.white);
            play.sprite = KitArt.Popup("icon-play") ?? KitArt.Gui(KitGui.Play);
            play.preserveAspect = true;
            play.raycastTarget = false;
            play.enabled = play.sprite != null;
            // M7 E4: a soft glow breathes on BATTLE when the bag is ready to fight (under the label and icon).
            BattleGlow = UiFactory.Image("Glow", BattleButton.transform, new Color(1f, 1f, 0.85f, 0f));
            BattleGlow.sprite = BattleButton.image.sprite;
            BattleGlow.type = BattleButton.image.type;
            BattleGlow.raycastTarget = false;
            UiFactory.Stretch((RectTransform)BattleGlow.transform);
            BattleGlow.transform.SetSiblingIndex(0);
            _battleLabel.supportRichText = true;
            InfoCard = UiFactory.Image("InfoCard", stage, new Color32(0xF6, 0xE7, 0xC8, 0xF0));
            var card = KitArt.Popup("cream-pill");
            if (card != null) UiSkin.Sliced(InfoCard, card, 30f);
            InfoCard.raycastTarget = false;
            WavePanel = WavePreviewPanel.Create(stage);
            SummaryText = UiFactory.Text("WaveSummary", stage, "", 28, TextAnchor.MiddleLeft, new Color32(0x2E, 0x7D, 0x32, 0xFF));
            SummaryText.fontStyle = FontStyle.Bold;
            SummaryText.resizeTextForBestFit = true;
            SummaryText.verticalOverflow = VerticalWrapMode.Truncate;
            SummaryText.resizeTextMinSize = 16;
            SummaryText.resizeTextMaxSize = 28;
            ThreatText = UiFactory.Text("Threats", stage, "", 24, TextAnchor.MiddleLeft, new Color32(0x7A, 0x3A, 0x10, 0xFF));
            ThreatText.fontStyle = FontStyle.Bold;
            ThreatText.horizontalOverflow = HorizontalWrapMode.Wrap;
            ThreatText.resizeTextForBestFit = true;
            ThreatText.verticalOverflow = VerticalWrapMode.Truncate; // M49: with Overflow, best fit never shrank it: two lines spilled over the warning
            ThreatText.resizeTextMinSize = 14;
            ThreatText.resizeTextMaxSize = 26;
            AntiAirWarning = UiFactory.Text("AntiAir", stage, AntiAirLine, 26, TextAnchor.MiddleLeft, new Color32(0xB0, 0x2A, 0x1A, 0xFF));
            AntiAirWarning.fontStyle = FontStyle.Bold;
            AntiAirWarning.resizeTextForBestFit = true; // never past the card's edge
            AntiAirWarning.verticalOverflow = VerticalWrapMode.Truncate; // best fit only shrinks text that may not overflow
            AntiAirWarning.resizeTextMinSize = 14;
            AntiAirWarning.resizeTextMaxSize = 26;
            AntiAirWarning.gameObject.SetActive(false);
            Shop = ShopView.Create(stage, _screen);
            _screen.Supplies.PlaceOverlayAbove(Shop.transform);
            Battle = BattleView.Create(stage);
            // Behind everything and outside the safe-area stage, so notch and home-indicator bands show meadow too.
            Arena = ArenaBackground.Create(stage.GetComponentInParent<Canvas>().rootCanvas.transform, KitArt.BattleField ?? KitArt.Meadow);
            Battle.transform.SetSiblingIndex(1); // under the backpack/items, above the HUD background
            Result = ResultPanel.Create(stage, () => GetComponentInParent<Bootstrap>().PlayAgain());
            StatsBar = BagStatsBar.Create(_screen.Backpack.transform);
            _screen.LaidOut += Relayout;
            Coins = CoinFly.Create(stage);
            ClearBanner = BannerView.Create(stage, "WaveCleared");
            LevelBanner = BannerView.Create(stage, "LevelBanner");
            WavePanel.Folded += ShowPendingBanner;
            WavePanel.Folded += NoticePreviewKinds;
            WavePanel.Folded += () => ClearBanner.Hide(); // M32: "Wave cleared!" belongs to the popup's moment, not over the card
            Settings = SettingsPanel.Create(stage, () => GetComponentInParent<Bootstrap>());
            _screen.Hud.SettingsClicked = OpenSettings;
            LevelMap = LevelMapPanel.Create(stage, () => GetComponentInParent<Bootstrap>());
            LevelMap.LevelChosen += level => GetComponentInParent<Bootstrap>().PlayLevel(level);
            _screen.Hud.LevelClicked = () => { if (_flow != null && _flow.Phase == RunPhase.Prepare) LevelMap.Show(); };
            Settings.LevelsRequested += () => { if (_flow != null && _flow.Phase == RunPhase.Prepare) LevelMap.Show(); };
            Settings.HomeRequested += ShowHome;
            Result.HomeButton.onClick.AddListener(ShowHome);
            LevelMap.CurrentChosen += () => { if (Home.IsShown) PlayFromHome(); }; // carry on with the run, popup and all
            KitPopup = KitPopup.Create(stage); // under Home, settings and the quit question (they come to the front when shown)
            QuitPopup = QuitPopup.Create(stage);
            AgePopup = AgePopup.Create(stage);
            Ads = FakeAds.Create(stage); // M37: the stand-in ad — the Editor and tests
            AdService.Current = AdsConfig.UseAdMob ? AdMobAds.Instance : (IAdService)Ads; // M61: real AdMob on phones
            AdMobAds.CanInterrupt = () => this == null || _flow == null || _flow.Phase != RunPhase.Battle || _paused;
            Result.ReviveRequested += () =>
            {
                if (_flow == null || !_flow.CanRevive) return;
                AdService.Current.ShowRewarded("revive", watched =>
                {
                    if (!watched || _flow == null || !_flow.CanRevive) return; // closed early: the Defeat stays, so does the offer
                    Result.Hide();
                    _flow.Revive();
                });
            };
            Collection = CollectionScreen.Create(stage, () => GetComponentInParent<Bootstrap>(), () => { });
            Home = HomeScreen.Create(stage, PlayFromHome, () => LevelMap.Show(), () => Collection.Show(),
                () => Settings.Show(null, canReplayTutorial: false, overHome: true));
            Settings.RestartRequested += () => GetComponentInParent<Bootstrap>().NewRun();
            Tutorial = TutorialOverlay.Create(stage, _screen, this);
            Tutorial.Finished += () => { var b = Boot; if (b == null) return; b.Settings.TutorialDone = true; b.SaveSettings(); };
            Settings.ReplayTutorialRequested += () =>
            {
                var b = Boot;
                if (b != null) { b.Settings.TutorialDone = false; b.SaveSettings(); }
                StartTutorialIfNeeded();
            };
            _screen.Hud.PauseClicked = () => Paused = true; // the pause screen is the Settings popup
            _screen.Hud.SpeedClicked = () => { Speed = Speed >= 4f ? 1f : Speed * 2f; RefreshHud(); };
        }

        void StartBattle() => _flow?.StartBattle();

        /// <summary>
        /// The HUD square. Preparing: Settings with CLOSE. In battle: pausing — the Settings popup is the pause screen
        /// (RESUME / RESTART), and closing it in any way resumes.
        /// </summary>
        void OpenSettings()
        {
            if (Settings.gameObject.activeSelf) return;
            FinishClearHold();
            if (_flow != null && _flow.Phase == RunPhase.Battle) { Paused = true; return; }
            Settings.Show(null, canReplayTutorial: _flow != null && _flow.Phase == RunPhase.Prepare);
        }

        /// <summary>Paused in battle ⇔ the Settings popup is open in battle mode.</summary>
        void SyncPauseSettings()
        {
            if (Settings == null) return;
            if (Home != null && Home.IsShown) return; // review M22: no RESUME popup above Home — CONTINUE brings it back
            bool battle = _flow != null && _flow.Phase == RunPhase.Battle;
            if (_paused && battle && !Settings.gameObject.activeSelf)
                Settings.Show(() => { if (_flow != null && _flow.Phase == RunPhase.Battle) Paused = false; }, canReplayTutorial: false, battle: true);
            else if ((!_paused || !battle) && Settings.gameObject.activeSelf && Settings.BattleMode)
                Settings.HideSilently();
        }

        /// <summary>M51: the field's grass edge sits this far under the top of the bag's stats row (the row stands on the soil
        /// like the reference's stat strip; the enemies walk on the grass above it).</summary>
        public const float GroundBelowStatsTop = 24f;

        void Relayout()
        {
            if (_flow == null) return;
            var l = _screen.Layout;
            var size = _screen.Stage.rect.size;
            float m = LayoutMath.Margin;
            UiFactory.Place((RectTransform)BattleButton.transform, l.BattleX, l.BattleY, l.BattleW, l.BattleH);
            StatsBar.Layout(LayoutMath.GridSize(4, l.Cell, LayoutMath.Spacing), l.BagY - l.StatsY);
            // "▶ BATTLE" as one group centred on the pill's face (its lip is at the bottom), like Home's PLAY.
            ResultPanel.PillFont(_battleLabel, Mathf.RoundToInt(Mathf.Min(64f, l.BattleH * 0.42f)));
            _battleLabel.alignment = TextAnchor.MiddleLeft;
            float iconS = l.BattleH * 0.46f, gapI = l.BattleH * 0.14f;
            while (_battleLabel.fontSize > 20 && iconS + gapI + _battleLabel.preferredWidth > l.BattleW * 0.8f)
            {
                ResultPanel.PillFont(_battleLabel, _battleLabel.fontSize - 2); // M59: clear of the pill's ends on tablets
                iconS *= 0.97f; gapI *= 0.97f;
            }
            float textW = _battleLabel.preferredWidth;
            float start = (l.BattleW - (iconS + gapI + textW)) / 2f, face = l.BattleH * 0.06f;
            UiFactory.Place((RectTransform)BattleButton.transform.Find("PlayIcon"), start, (l.BattleH - iconS) / 2f - face, iconS, iconS);
            var bl = (RectTransform)_battleLabel.transform;
            bl.offsetMin = new Vector2(start + iconS + gapI, l.BattleH * 0.12f);
            bl.offsetMax = Vector2.zero;
            WavePanel.Layout(m, l.PreviewY, size.x - 2 * m, LayoutMath.PreviewHeight, size.x, size.y);
            if (_flow.Phase == RunPhase.Prepare) ShowPreviewIcons(); // a new width can fit a different number of slots
            float pad = 22f, badge = 196f + 14f;
            UiFactory.Place(InfoCard.rectTransform, m - 6f, l.PreviewY - 6f, size.x - 2 * m + 12f, l.ThreatY + LayoutMath.ThreatHeight + 8f - (l.PreviewY - 6f));
            PlaceThreatRow(l, size.x);
            UiFactory.Place((RectTransform)SummaryText.transform, m + badge, l.SummaryY, size.x - 2 * m - badge - pad, LayoutMath.SummaryHeight);
            Shop.Layout(l.ShopX, l.ShopY, l.ShopW, l.ShopCardSize);
            Battle.Layout(0f, 0f, size.x, l.ArenaHeight);
            ClearBanner.Place(size.x / 2f, BattleView.BannerCenterY, Mathf.Min(size.x * 0.8f, 640f), 110f);
            var canvasRt = (RectTransform)Arena.transform.parent;
            var corners = new Vector3[4];
            _screen.Stage.GetWorldCorners(corners);
            float topInset = canvasRt.rect.yMax - canvasRt.InverseTransformPoint(corners[1]).y;
            Arena.Layout(canvasRt.rect.width, canvasRt.rect.height, topInset + l.BattleStatsY + GroundBelowStatsTop); // M51: grass edge behind the stats row
            // View bag: Play again sits above the bag's stats row (and the BACKPACK label under it).
            Result.Layout(size.x, size.y, l.BattleStatsY - 96f - 12f);
            Settings.Layout(size.x, size.y);
            LevelMap.Layout(size.x, size.y);
            Home.Layout(size.x, size.y);
            Collection.Layout(size.x, size.y);
            QuitPopup.Layout(size.x, size.y);
            AgePopup.Layout(size.x, size.y);
            KitPopup.Layout(size.x, size.y);
            Ads.Layout(size.x, size.y);
            LevelBanner.Place(size.x / 2f, size.y * 0.42f, Mathf.Min(size.x - 2 * LayoutMath.Margin, 760f), 190f);
            LevelBanner.SetFontSize(26); // three sized lines: spacing follows the base size // over the bag: the field is hidden while preparing
        }

        RunPhase? _lastPhase;
        int _coinsBeforeTick;
        /// <summary>Reward coins flying into the wallet after a wave (M7 A5).</summary>
        public CoinFly Coins { get; private set; }
        /// <summary>"Wave cleared!" over the field as the dock rises (M7 A7).</summary>
        public BannerView ClearBanner { get; private set; }
        /// <summary>Run totals for the Victory summary (M7 A10).</summary>
        /// <summary>
        /// M9 Victory stars by HP left [Claude: not in the GD — the Flow design shows three]: ≥70% → 3, ≥35% → 2,
        /// alive → 1; 0 when Doggo fell.
        /// </summary>
        public static int StarsFor(int hp, int maxHp) =>
            hp <= 0 || maxHp <= 0 ? 0 : hp >= maxHp * 0.7f ? 3 : hp >= maxHp * 0.35f ? 2 : 1;

        /// <summary>M17: counted by the run (RunFlow), so a resumed run's result covers every wave.</summary>
        public int RunKills => _flow?.Kills ?? 0;
        public int RunLeaks => _flow?.Leaks ?? 0;
        public string VictorySummary => $"{RunKills} defeated · {RunLeaks} got through · {_flow.Run.Coins} {(_flow.Run.Coins == 1 ? "coin" : "coins")}";

        /// <summary>
        /// M35 (step 5, battle rhythm): after a wave's last blow the field stays up for a beat — the finale burst, "Wave
        /// cleared!" and the coins flying home — before the dock slides in. Reduce Motion: no beat.
        /// </summary>
        public const float ClearHold = 0.7f;
        /// <summary>M62: one long frame (a hitch on a slow phone) must not swallow a whole beat.</summary>
        static float BeatDelta => Mathf.Min(Time.unscaledDeltaTime, 0.1f);

        float _clearHoldLeft;
        bool _afterHold;
        public bool ClearHolding => _clearHoldLeft > 0f;
        /// <summary>M36 (user): the next wave's preview waits for the coins to land, then a short gap.</summary>
        public const float PreviewGap = 0.15f;
        float _previewWait = -1f;
        public bool PreviewWaiting => _previewWait >= 0f;
        void OpenWaitingPreview() { if (_previewWait < 0f) return; _previewWait = -1f; if (_flow.Phase == RunPhase.Prepare) WavePanel.Expand(); }
        /// <summary>Tests: battles set up by OnPhaseChanged.</summary>
        public int BattleBegins { get; private set; }

        /// <summary>Ends the beat now (tests, captures, a tap on the field).</summary>
        public void FinishClearHold()
        {
            if (_clearHoldLeft > 0f) EndHold();
            if (!PreviewWaiting) return;
            Coins.Finish(); // rushed (tests, Home, Back): the coins land and the preview opens now
            OpenWaitingPreview();
        }

        void EndHold()
        {
            _clearHoldLeft = 0f;
            _afterHold = true;
            try { OnPhaseChanged(); } finally { _afterHold = false; }
        }

        void OnPhaseChanged()
        {
            var phase = _flow.Phase;
            bool hold = _lastPhase == RunPhase.Battle && phase == RunPhase.Prepare && !_afterHold && !Juice.ReduceMotion;
            if (!hold) _clearHoldLeft = 0f;
            if (!_afterHold) _previewWait = -1f; // a new phase drops a preview still waiting // any other phase change (a battle started in the beat) ends the beat
            if (hold)
            {
                _clearHoldLeft = ClearHold;
                PlayPhaseAudio(RunPhase.Battle, phase);
                _paused = false;
                _screen.HideCooldowns();
                _screen.Hud.Heartbeat = false;
                SyncPauseSettings();
                ShowWaveReward();
                return;
            }
            bool slide = _lastPhase != null && _lastPhase != phase;
            if (slide) _screen.SnapshotPositions();
            var from = _lastPhase;
            if (!_afterHold) PlayPhaseAudio(_lastPhase, phase);
            _lastPhase = phase;
            bool prepare = phase == RunPhase.Prepare;
            // Locking must also end a drag already in progress, or a second finger tapping Battle would let the
            // drop sell/move an item that the battle snapshot still uses (coins for free).
            if (!prepare) GetComponent<DragController>()?.Cancel();
            _screen.Locked = !prepare;
            _screen.SetChromeVisible(prepare);
            BattleButton.gameObject.SetActive(prepare);
            WavePanel.gameObject.SetActive(prepare);
            ThreatText.gameObject.SetActive(prepare);
            SummaryText.gameObject.SetActive(prepare);
            InfoCard.gameObject.SetActive(prepare);
            if (!prepare) { _warnOn = false; AntiAirWarning.gameObject.SetActive(false); } // it stayed up into the battle
            Shop.gameObject.SetActive(prepare);

            _resultDelay = 0f;
            if (phase == RunPhase.Battle)
            {
                _accumulator = 0;
                _paused = false;
                _lastLeaker = null;
                SyncPauseSettings();
                _hitStopLeft = _hitStopCooldown = 0f; // a boss kill on the last tick must not freeze the next battle
                _slowMoLeft = 0f;
                Battle.Begin(_flow.Battle);
                BattleBegins++;
                _screen.ShowCooldowns(_flow.Battle); // bars exist before the first battle frame (no mid-battle creation)
            }
            else if (phase == RunPhase.Prepare)
            {
                Battle.End();
                // A new wave: the preview opens big, then folds into its corner badge — once the wave's coins have landed (M36).
                if (_flow.KitPending) WavePanel.Shut(); // M44: the wave preview opens once the kit is chosen
                else if (Coins.Flying) _previewWait = PreviewGap; else WavePanel.Expand();
            }
            if (phase != RunPhase.Battle)
            {
                _paused = false; // a battle that ends while paused (test stepping, last tick) leaves no stale pause
                _screen.HideCooldowns();
                SyncPauseSettings();
            }

            // The field stays up after the last blow so its dust can settle; the result opens a moment later.
            Result.Hide();
            if (phase == RunPhase.Victory) { _resultTitle = "Victory!"; _resultDelay = ResultDelay; Battle.Cheer(); }
            else if (phase == RunPhase.Defeat)
            {
                // GD 2: Defeat shows the wave reached and the last cause. The cause is added when the result opens:
                // this runs inside the ending Tick, before StepTicks has read that tick's Leak event.
                _resultTitle = $"Defeat — reached wave {_flow.Wave}";
                _resultDelay = ResultDelay;
            }

            RefreshPrepare();
            RefreshHud();
            _screen.Hud.Heartbeat = phase == RunPhase.Battle && !_paused;
            if (phase == RunPhase.Battle) Coins.Finish();
            // M7 A5: the wave reward flies from the field into the wallet.
            if (from == RunPhase.Battle && prepare)
            {
                if (_afterHold) ClearBanner.transform.SetAsLastSibling(); // still over the new wave's popup for its moment
                else ShowWaveReward();
            }
            if (slide) Slide(phase);
        }

        void ShowWaveReward()
        {
            ClearBanner.Show("Wave cleared!", 1.3f);
            ClearBanner.transform.SetAsLastSibling(); // over the new wave's popup for its moment (takes no taps)
            int gained = _flow.Run.Coins - _coinsBeforeTick;
            var size = _screen.Stage.rect.size;
            Coins.Fly(new Vector2(size.x * 0.5f, _screen.Layout.ArenaHeight * 0.55f), _flow.Run.Coins - gained, gained, _screen.Hud);
        }

        const float SlideSeconds = 0.25f;

        /// <summary>
        /// Demo: the arena never moves; the dock does. The bag glides between its battle and prepare spots, and the
        /// shop and Battle button rise from below with the stash and Supplies.
        /// </summary>
        void Slide(RunPhase phase)
        {
            float rise = _screen.Stage.rect.height * 0.35f;
            _screen.SlideFromSnapshot(SlideSeconds, rise);
            if (phase != RunPhase.Prepare) return;
            var below = new Vector2(0f, -rise);
            _screen.SlideFrom((RectTransform)BattleButton.transform, ((RectTransform)BattleButton.transform).anchoredPosition + below, SlideSeconds);
            _screen.SlideFrom((RectTransform)Shop.transform, ((RectTransform)Shop.transform).anchoredPosition + below, SlideSeconds);
        }

        static void PlayPhaseAudio(RunPhase? from, RunPhase to)
        {
            switch (to)
            {
                case RunPhase.Battle: AudioPlayer.Play(Sfx.WaveStart); AudioPlayer.PlayMusic(true); break;
                case RunPhase.Prepare:
                    if (from == RunPhase.Battle) AudioPlayer.Play(Sfx.WaveClear);
                    AudioPlayer.PlayMusic(false);
                    break;
                case RunPhase.Victory: AudioPlayer.Play(Sfx.Victory); break;
                case RunPhase.Defeat: AudioPlayer.Play(Sfx.Defeat); break;
            }
        }

        public const string AntiAirLine = "No anti-air toy! Flyers are coming.";

        /// <summary>
        /// The card's lower row: the "New: …" line, with the red anti-air line above it when the bag cannot hit flyers
        /// (both shrink to fit: best fit, never past the card).
        /// </summary>
        void PlaceThreatRow(PrepareLayout l, float width)
        {
            float m = LayoutMath.Margin, pad = 22f, w = width - 2 * m - 2 * pad, h = LayoutMath.ThreatHeight - 10f; // M62: two full lines sat on the card's border
            if (_warnOn && ThreatText.text.Length > 0)
            {
                float top = h * 0.4f;
                UiFactory.Place(AntiAirWarning.rectTransform, m + pad, l.ThreatY, w, top);
                UiFactory.Place((RectTransform)ThreatText.transform, m + pad, l.ThreatY + top, w, h - top);
            }
            else
            {
                UiFactory.Place(AntiAirWarning.rectTransform, m + pad, l.ThreatY, w, h);
                UiFactory.Place((RectTransform)ThreatText.transform, m + pad, l.ThreatY, w, h);
            }
        }

        void RefreshPrepare()
        {
            if (_flow == null) return;
            BattleButton.interactable = _flow.CanStartBattle;
            _screen.Hud.Render(_flow.Run); // rerolls change coins without touching the inventory
            StatsBar.Render(BagStats.Of(_flow.Run.Bag, _flow.Balance)); // bag edits only happen while preparing
            if (_flow.Phase != RunPhase.Prepare) return;
            PreviewSummary = Preview(_flow);
            ShowPreviewIcons();
            ThreatText.text = EnemyHints.ThreatLine(_flow.NewThreats);
            SummaryText.text = EnemyHints.SummaryLine(_flow.LastSummary);
            if (SummaryText.text.Length == 0) SummaryText.text = "Buy toys, place them in the bag, then BATTLE!"; // wave 1 (review: blank card)
            // GD 5.2: warn in place, never block Battle.
            _battleLabel.text = "BATTLE";
            bool warn = _flow.NeedsAntiAirWarning && _flow.Phase == RunPhase.Prepare;
            _warnOn = warn;
            PlaceThreatRow(_screen.Layout, _screen.Stage.rect.width);
            if (AntiAirWarning.gameObject.activeSelf != (warn && !WavePanel.Open)) AntiAirWarning.gameObject.SetActive(warn && !WavePanel.Open);
            Shop.Refresh();
        }

        void RefreshHud()
        {
            if (_flow == null) return;
            var hud = _screen.Hud;
            hud.SetWave(_flow.Wave, _flow.WaveCount);
            var lb = Boot;
            hud.SetLevel(lb != null ? lb.Level : 1, _flow.Phase == RunPhase.Prepare);
            hud.SetBattleControls(_flow.Phase == RunPhase.Battle, _paused, Speed);
            hud.Render(_flow.Run);
        }

        /// <summary>"Next: Blue Slime ×5, Red Slime ×3" in first-appearance order (GD 9.1 wave preview).</summary>
        /// <summary>Demo "Wave N" row: one icon per enemy kind of the coming wave, with its count.</summary>
        /// <summary>
        /// The coming wave's slots, trimmed to <paramref name="fit"/>: the boss and every kind new to this run always get
        /// a slot (their NEW! silhouette is the point); seen kinds fill the rest, the remainder becomes "+k".
        /// </summary>
        public static WavePreview.Row PreviewRow(RunFlow flow, int fit)
        {
            var fresh = new System.Collections.Generic.HashSet<char>();
            foreach (var e in flow.NewThreats) fresh.Add(e.Code);
            return WavePreview.Kinds(flow.CurrentWave.SpawnCodes, fit,
                c => (flow.Balance.Enemy(c).Skills & EnemySkill.Boss) != 0 || fresh.Contains(c));
        }

        /// <summary>M50 (user): once the player has looked at the preview (and tapped it away), its kinds lose NEW!.</summary>
        void NoticePreviewKinds()
        {
            var boot = Boot;
            if (boot == null) return;
            bool changed = false;
            for (int i = 0; i < WavePanel.SlotCount; i++) changed |= boot.Settings.MarkNoticed(WavePanel.CodeAt(i));
            if (changed) boot.SaveSettings();
        }

        void ShowPreviewIcons()
        {
            // M18: every kind of the wave; the ones the player never met in a battle (saved) are silhouettes with NEW!.
            var row = PreviewRow(_flow, WavePreviewPanel.MaxSlots);
            var boot = Boot;
            WavePanel.Show(_flow.Wave, row.Codes, row.Counts, row.Hidden,
                c => boot != null && !boot.Settings.HasSeen(c), c => _flow.Balance.Enemy(c).Name,
                c => boot != null && !boot.Settings.HasNoticed(c));
        }

        public static string Preview(RunFlow flow)
        {
            var sb = new StringBuilder("Next: ");
            var groups = flow.CurrentWave.SpawnCodes.GroupBy(c => c);
            sb.Append(string.Join(", ", groups.Select(g => $"{flow.Balance.Enemy(g.Key).Name} ×{g.Count()}")));
            return sb.ToString();
        }

        /// <summary>Advances the battle by n fixed ticks right now (tests, captures).</summary>
        public void StepTicks(int n)
        {
            for (int i = 0; i < n && _flow.Phase == RunPhase.Battle; i++)
            {
                _coinsBeforeTick = _flow.Run.Coins;
                _flow.Tick();
                Battle.Consume(_flow.Battle);
                for (int k = 0; k < _flow.Battle.EventCount; k++)
                {
                    ref readonly var e = ref _flow.Battle.Event(k);
                    if (e.Type == CombatEventType.Spawn && _settings != null && !_flow.Balance.Enemy(e.Code).IsSummon)
                        _settings.MarkSeen(e.Code); // M18: met (saved after the battle); split children / called monkeys are not kinds
                    if ((e.Type == CombatEventType.Hit && e.Crit) || (e.Type == CombatEventType.Kill && e.Code == 'K'))
                        RequestHitStop(0.04f);
                    if (e.Type == CombatEventType.Hit && e.Crit) Haptics.Pulse(HapticKind.Light); // M35
                    if (e.Type == CombatEventType.Kill && e.Code == 'K') Haptics.Pulse(HapticKind.Heavy);
                    if (e.Type == CombatEventType.Leak) Haptics.Pulse(HapticKind.Medium);
                    if (e.Type == CombatEventType.Kill && e.Code == 'K' && !Juice.ReduceMotion) _slowMoLeft = SlowMoTime; // A4: the King falls slowly
                    if (e.Type == CombatEventType.Leak) { _lastLeaker = _flow.Balance.Enemy(e.Code).Name; _screen.Hud.Hurt(); }
                    if (e.Type == CombatEventType.Throw) _screen.ViewOf(e.ItemUid)?.Kick(); // the bag piece that threw
                }
            }
            if (_flow.Phase == RunPhase.Battle)
            {
                Battle.Sync(_flow.Battle);
                _screen.ShowCooldowns(_flow.Battle);
            }
            else if (_flow.Phase == RunPhase.Victory || _flow.Phase == RunPhase.Defeat)
            {
                Battle.Sync(_flow.Battle); // the final blow: release the fallen/leaked actor so it doesn't stand behind the result
                AudioPlayer.SetBossDrums(false); // a King still standing at Defeat must not drum under the result
                Battle.ClearProjectiles(); // and no toy hangs frozen mid-air
            }
            _screen.Hud.Render(_flow.Run);
        }

        /// <summary>
        /// Android's back button arrives as Escape. M62: from any keyboard, not Keyboard.current: Android lists a dozen of them
        /// and Back comes from "Virtual", which is only current after its first key, so the first Back after a launch was lost.
        /// Reading them all each frame also catches a tap that goes down and up within one frame.
        /// </summary>
        static bool BackPressed()
        {
            bool pressed = false;
            var devices = UnityEngine.InputSystem.InputSystem.devices;
            for (int i = 0; i < devices.Count; i++)
                if (devices[i] is UnityEngine.InputSystem.Keyboard kb) pressed |= kb.escapeKey.wasPressedThisFrame;
            return pressed;
        }

        void Update()
        {
            if (BackPressed()) Back();
            if (_flow != null && _flow.Phase == RunPhase.Prepare && !ClearHolding) // M35: the field's beat shows no shop chrome
            {
                // The big preview is an overlay; the threat line under it would peek out at the left edge (M12b).
                bool threat = !WavePanel.Open; // shows once the popup has folded, not while it flies
                if (ThreatText.gameObject.activeSelf != threat) ThreatText.gameObject.SetActive(threat);
                bool warn = threat && _warnOn; // the red anti-air line folds away with the threat line
                if (AntiAirWarning.gameObject.activeSelf != warn) AntiAirWarning.gameObject.SetActive(warn);
            }
            if (BattleGlow != null && BattleButton.gameObject.activeInHierarchy)
            {
                float a = !BattleButton.interactable ? 0f : Juice.ReduceMotion ? 0.15f : 0.15f + 0.15f * Mathf.Sin(Time.unscaledTime * 3.2f);
                var g = BattleGlow.color;
                if (!Mathf.Approximately(g.a, a)) { g.a = a; BattleGlow.color = g; }
                Breathe();
            }
            if (_previewWait >= 0f && !Coins.Flying)
            {
                _previewWait -= Time.unscaledDeltaTime;
                if (_previewWait < 0f) { _previewWait = 0f; OpenWaitingPreview(); }
            }
            if (_clearHoldLeft > 0f)
            {
                _clearHoldLeft -= BeatDelta;
                if (_clearHoldLeft <= 0f) EndHold(); // the beat ends on its own: coins keep flying, the preview waits for them
            }
            if (_resultDelay > 0f)
            {
                _resultDelay -= BeatDelta;
                if (_resultDelay <= 0f)
                {
                    bool defeat = _flow != null && _flow.Phase == RunPhase.Defeat;
                    var boot = Boot;
                    int level = boot != null ? boot.Level : 1;
                    int stars = defeat || _flow == null ? 0 : StarsFor(_flow.Run.Hp, _flow.Run.MaxHp);
                    bool next = !defeat && level < Levels.Count;
                    Result.Show(new ResultInfo
                    {
                        Won = !defeat,
                        Title = _resultTitle,
                        Wave = _flow?.Wave ?? 1,
                        WaveCount = _flow?.WaveCount ?? 5,
                        Stars = stars,
                        NextLevel = next,
                        Unlocked = boot != null ? boot.JustUnlocked : 0,
                        CanRevive = defeat && _flow.CanRevive && AdService.Ready, // M37
                        Coins = _flow?.Run.Coins ?? 0,
                        Kills = RunKills,
                        Leaks = RunLeaks,
                        Cause = defeat && _lastLeaker != null ? $"{_lastLeaker} got through" : null,
                    });
                    // Settings the player opened during the delay stays usable, above the result.
                    if (Settings.gameObject.activeSelf) Settings.transform.SetAsLastSibling();
                }
            }
            if (_flow != null && _flow.Phase == RunPhase.Defeat && Result.ReviveButton.gameObject.activeInHierarchy && !AdService.Showing)
            {
                _adPoll -= Time.unscaledDeltaTime;
                if (_adPoll <= 0f) { _adPoll = ShopView.AdPollSeconds; Result.SetAdReady(AdService.Ready); }
            }
            if (_flow == null || _flow.Phase != RunPhase.Battle) return;
            _hitStopCooldown = Mathf.Max(0f, _hitStopCooldown - Time.unscaledDeltaTime);
            if (_hitStopLeft > 0f)
            {
                _hitStopLeft = Mathf.Max(0f, _hitStopLeft - Time.unscaledDeltaTime);
                Battle.Sync(_flow.Battle);
                return; // frozen: the accumulator does not grow, nothing is fast-forwarded afterwards
            }
            float rate = _slowMoLeft > 0f ? SlowMoRate : 1f;
            if (!_paused) _slowMoLeft = Mathf.Max(0f, _slowMoLeft - Time.unscaledDeltaTime);
            int steps = _paused ? 0 : FixedStepper.Steps(ref _accumulator, Time.unscaledDeltaTime, Speed * rate, CombatSim.Dt, MaxStepsPerFrame);
            StepTicks(steps);
        }

        float _adPoll;

        void OnApplicationPause(bool paused) { if (paused && _flow?.Phase == RunPhase.Battle) Paused = true; }
        void OnApplicationFocus(bool focus)
        {
            // M49 (user): in the Unity Editor every click outside the Game view (Inspector, a tool window) takes focus away
            // and popped the pause/Settings panel. On devices focus loss still pauses; the editor pauses on Esc / its button.
            if (Application.isEditor && !Application.isBatchMode) return;
            if (!focus && _flow?.Phase == RunPhase.Battle) Paused = true;
        }
    }
}
