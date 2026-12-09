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
        public Text PreviewText { get; private set; }
        public ShopView Shop { get; private set; }
        public Text SummaryText { get; private set; }
        public Text ThreatText { get; private set; }
        /// <summary>Full "Next: Blue Slime ×5, …" list (the screen shows "Wave N" + enemy icons, like the demo).</summary>
        public string PreviewSummary { get; private set; } = "";
        public int PreviewIconCount { get; private set; }
        const int MaxPreviewIcons = 8;
        const float PreviewLabelW = 200f;
        Text _previewMore;
        readonly Image[] _previewIcons = new Image[MaxPreviewIcons];
        readonly RectTransform[] _previewSlots = new RectTransform[MaxPreviewIcons];
        readonly Text[] _previewCounts = new Text[MaxPreviewIcons];

        public RectTransform PreviewIconRect(int i) => _previewIcons[i].rectTransform;
        public RectTransform PreviewCountRect(int i) => (RectTransform)_previewCounts[i].transform;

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
        public TutorialOverlay Tutorial { get; private set; }
        public PauseModal PauseMenu { get; private set; }
        float _resultDelay;
        string _resultTitle;
        /// <summary>Name of the last enemy that leaked this battle (the Defeat cause), or null.</summary>
        string _lastLeaker;
        /// <summary>GD 9.1: the death dust finishes before the result opens.</summary>
        const float ResultDelay = 0.6f;
        /// <summary>The fixed painted meadow behind everything (demo: the arena never moves between phases).</summary>
        public ArenaBackground Arena { get; private set; }
        public HudView Hud => _screen.Hud;
        bool _pausedBeforeSettings;
        public float Speed { get; private set; } = 1f;

        public bool Paused
        {
            get => _paused;
            set
            {
                _paused = value;
                RefreshHud();
                UpdatePauseMenu();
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
            _lastPhase = null;
            _flow.PhaseChanged += OnPhaseChanged;
            _flow.Inventory.Changed += RefreshPrepare;
            _flow.Shop.Changed += RefreshPrepare;
            Shop.Bind(flow);
            _paused = false;
            _accumulator = 0;
            _resultDelay = 0f;
            PauseMenu?.Hide();
            Relayout();
            OnPhaseChanged();
            StartTutorialIfNeeded();
        }

        Bootstrap Boot => GetComponentInParent<Bootstrap>();

        /// <summary>First run only (or after "Replay tutorial"), and only while preparing.</summary>
        void StartTutorialIfNeeded()
        {
            var boot = Boot;
            Tutorial.Stop();
            if (boot == null || boot.Settings == null || boot.Settings.TutorialDone || _flow.Phase != RunPhase.Prepare) return;
            Tutorial.Begin(() => _flow.Phase);
            Settings.transform.SetAsLastSibling();
        }

        void Build()
        {
            _screen = GetComponent<PrepareScreen>();
            var stage = _screen.Stage;
            BattleButton = UiFactory.Button("BattleButton", stage, "BATTLE", ItemPalette.Valid, StartBattle, out _battleLabel);
            _battleLabel.fontSize = 64;
            var play = UiFactory.Image("PlayIcon", BattleButton.transform, Color.white);
            play.sprite = KitArt.Gui(KitGui.Play);
            play.preserveAspect = true;
            play.enabled = play.sprite != null;
            UiSkin.Primary(BattleButton);
            // M7 E4: a soft glow breathes on BATTLE when the bag is ready to fight (under the label and icon).
            BattleGlow = UiFactory.Image("Glow", BattleButton.transform, new Color(1f, 1f, 0.85f, 0f));
            BattleGlow.sprite = BattleButton.image.sprite;
            BattleGlow.type = BattleButton.image.type;
            BattleGlow.raycastTarget = false;
            UiFactory.Stretch((RectTransform)BattleGlow.transform);
            BattleGlow.transform.SetSiblingIndex(0);
            _battleLabel.supportRichText = true;
            PreviewText = UiFactory.Text("WavePreview", stage, "", 28, TextAnchor.MiddleLeft, ItemPalette.Ink);
            SummaryText = UiFactory.Text("WaveSummary", stage, "", 28, TextAnchor.MiddleLeft, new Color32(0x2E, 0x7D, 0x32, 0xFF));
            ThreatText = UiFactory.Text("Threats", stage, "", 24, TextAnchor.MiddleLeft, new Color32(0x8A, 0x40, 0x10, 0xFF));
            // Late waves list up to ten enemy kinds: shrink to fit instead of spilling onto the threat line.
            PreviewText.horizontalOverflow = HorizontalWrapMode.Wrap;
            PreviewText.verticalOverflow = VerticalWrapMode.Truncate;
            PreviewText.resizeTextForBestFit = true;
            PreviewText.resizeTextMinSize = 16;
            PreviewText.resizeTextMaxSize = 28;
            ThreatText.horizontalOverflow = HorizontalWrapMode.Wrap;
            ThreatText.resizeTextForBestFit = true;
            ThreatText.resizeTextMinSize = 14;
            ThreatText.resizeTextMaxSize = 26;
            // Over the sky: light bold text with a dark outline (demo labels).
            Outlined(PreviewText, Color.white);
            Outlined(SummaryText, new Color32(0xD8, 0xFF, 0xA8, 0xFF));
            Outlined(ThreatText, new Color32(0xFF, 0xF0, 0xC8, 0xFF));
            PreviewText.resizeTextMaxSize = 34;
            for (int i = 0; i < MaxPreviewIcons; i++)
            {
                // Slot holds the place; the icon inside is mirrored around its centre (facing Doggo, like the field).
                _previewSlots[i] = UiFactory.Rect($"PreviewIcon{i}", stage);
                _previewIcons[i] = UiFactory.Image("Icon", _previewSlots[i], Color.white);
                _previewIcons[i].preserveAspect = true;
                UiFactory.Stretch(_previewIcons[i].rectTransform);

                _previewCounts[i] = Outlined(UiFactory.Text($"PreviewCount{i}", stage, "", 26, TextAnchor.MiddleLeft, Color.white), Color.white);
            }
            _previewMore = Outlined(UiFactory.Text("PreviewMore", stage, "", 28, TextAnchor.MiddleLeft, Color.white), Color.white);
            Shop = ShopView.Create(stage, _screen);
            _screen.Supplies.PlaceOverlayAbove(Shop.transform);
            Battle = BattleView.Create(stage);
            // Behind everything and outside the safe-area stage, so notch and home-indicator bands show meadow too.
            Arena = ArenaBackground.Create(stage.GetComponentInParent<Canvas>().rootCanvas.transform, KitArt.Meadow);
            Battle.transform.SetSiblingIndex(1); // under the backpack/items, above the HUD background
            Result = ResultPanel.Create(stage, () => GetComponentInParent<Bootstrap>().NewRun());
            StatsBar = BagStatsBar.Create(_screen.Backpack.transform);
            _screen.LaidOut += Relayout;
            Coins = CoinFly.Create(stage);
            ClearBanner = BannerView.Create(stage, "WaveCleared");
            Settings = SettingsPanel.Create(stage, () => GetComponentInParent<Bootstrap>());
            _screen.Hud.SettingsClicked = OpenSettings;
            PauseMenu = PauseModal.Create(stage, () => Paused = false, OpenSettings, () =>
            {
                PauseMenu.Hide();
                GetComponentInParent<Bootstrap>().NewRun();
            });
            Tutorial = TutorialOverlay.Create(stage, _screen, this);
            Tutorial.Finished += () => { var b = Boot; if (b == null) return; b.Settings.TutorialDone = true; b.SaveSettings(); };
            Settings.ReplayTutorialRequested += () =>
            {
                var b = Boot;
                if (b != null) { b.Settings.TutorialDone = false; b.SaveSettings(); }
                StartTutorialIfNeeded();
            };
            _screen.Hud.PauseClicked = () => Paused = !Paused;
            _screen.Hud.SpeedClicked = () => { Speed = Speed >= 4f ? 1f : Speed * 2f; RefreshHud(); };
        }

        void StartBattle() => _flow?.StartBattle();

        /// <summary>
        /// Settings over a running battle pause it; closing restores whatever pause state it had. The pause modal
        /// steps aside while settings are open (one dim at a time) and comes back on close.
        /// </summary>
        void OpenSettings()
        {
            if (Settings.gameObject.activeSelf) return;
            bool battle = _flow != null && _flow.Phase == RunPhase.Battle;
            _pausedBeforeSettings = Paused;
            Settings.Show(() => { if (_flow != null && _flow.Phase == RunPhase.Battle) Paused = _pausedBeforeSettings; },
                canReplayTutorial: _flow != null && _flow.Phase == RunPhase.Prepare);
            if (battle) Paused = true;
            else UpdatePauseMenu();
        }

        void Relayout()
        {
            if (_flow == null) return;
            var l = _screen.Layout;
            var size = _screen.Stage.rect.size;
            float m = LayoutMath.Margin;
            UiFactory.Place((RectTransform)BattleButton.transform, l.BattleX, l.BattleY, l.BattleW, l.BattleH);
            StatsBar.Layout(LayoutMath.GridSize(4, l.Cell, LayoutMath.Spacing), l.BagY - l.StatsY);
            // Label left of centre, ▶ icon to its right (demo "BATTLE ▶").
            var bl = (RectTransform)_battleLabel.transform;
            bl.offsetMin = new Vector2(0f, 0f);
            bl.offsetMax = new Vector2(-l.BattleH * 0.7f, 0f);
            _battleLabel.fontSize = Mathf.RoundToInt(l.BattleH * 0.4f);
            float ps = l.BattleH * 0.46f;
            UiFactory.Place((RectTransform)BattleButton.transform.Find("PlayIcon"), l.BattleW / 2f + l.BattleH * 0.55f, (l.BattleH - ps) / 2f - 4f, ps, ps);
            UiFactory.Place((RectTransform)PreviewText.transform, m, l.PreviewY, PreviewLabelW, LayoutMath.PreviewHeight);
            float ix = m + PreviewLabelW, ih = LayoutMath.PreviewHeight - 8f;
            UiFactory.Place((RectTransform)_previewMore.transform, ix, l.PreviewY, 70f, LayoutMath.PreviewHeight);
            for (int i = 0; i < MaxPreviewIcons; i++)
            {
                UiFactory.Place(_previewSlots[i], ix, l.PreviewY + 4f, ih, ih);
                UiFactory.Place((RectTransform)_previewCounts[i].transform, ix + ih + 2f, l.PreviewY, 50f, LayoutMath.PreviewHeight);
                ix += ih + 56f;
            }
            UiFactory.Place((RectTransform)ThreatText.transform, m, l.ThreatY, size.x - 2 * m, LayoutMath.ThreatHeight);
            UiFactory.Place((RectTransform)SummaryText.transform, m, l.SummaryY, size.x - 2 * m, LayoutMath.SummaryHeight);
            Shop.Layout(l.ShopX, l.ShopY, l.ShopW, l.ShopCardSize);
            Battle.Layout(0f, 0f, size.x, l.ArenaHeight);
            ClearBanner.Place(size.x / 2f, BattleView.BannerCenterY, Mathf.Min(size.x * 0.8f, 640f), 110f);
            var canvasRt = (RectTransform)Arena.transform.parent;
            var corners = new Vector3[4];
            _screen.Stage.GetWorldCorners(corners);
            float topInset = canvasRt.rect.yMax - canvasRt.InverseTransformPoint(corners[1]).y;
            Arena.Layout(canvasRt.rect.width, canvasRt.rect.height, topInset + l.ArenaHeight);
            // View bag: Play again sits above the bag's stats row (and the BACKPACK label under it).
            Result.Layout(size.x, size.y, l.BattleStatsY - 96f - 12f);
            Settings.Layout(size.x, size.y);
            PauseMenu.Layout(size.x, size.y);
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

        public int RunKills { get; private set; }
        public int RunLeaks { get; private set; }
        public string VictorySummary => $"{RunKills} defeated · {RunLeaks} got through · {_flow.Run.Coins} {(_flow.Run.Coins == 1 ? "coin" : "coins")}";

        void OnPhaseChanged()
        {
            var phase = _flow.Phase;
            bool slide = _lastPhase != null && _lastPhase != phase;
            if (slide) _screen.SnapshotPositions();
            var from = _lastPhase;
            PlayPhaseAudio(_lastPhase, phase);
            _lastPhase = phase;
            bool prepare = phase == RunPhase.Prepare;
            // Locking must also end a drag already in progress, or a second finger tapping Battle would let the
            // drop sell/move an item that the battle snapshot still uses (coins for free).
            if (!prepare) GetComponent<DragController>()?.Cancel();
            _screen.Locked = !prepare;
            _screen.SetChromeVisible(prepare);
            BattleButton.gameObject.SetActive(prepare);
            PreviewText.gameObject.SetActive(prepare);
            _previewMore.gameObject.SetActive(prepare);
            for (int i = 0; i < MaxPreviewIcons; i++)
            {
                _previewSlots[i].gameObject.SetActive(prepare && i < PreviewIconCount);
                _previewCounts[i].gameObject.SetActive(prepare && i < PreviewIconCount);
            }
            ThreatText.gameObject.SetActive(prepare);
            SummaryText.gameObject.SetActive(prepare);
            Shop.gameObject.SetActive(prepare);

            _resultDelay = 0f;
            if (phase == RunPhase.Battle)
            {
                _accumulator = 0;
                _paused = false;
                _lastLeaker = null;
                if (_flow.Wave == 1) RunKills = RunLeaks = 0; // a new run
                UpdatePauseMenu();
                _hitStopLeft = _hitStopCooldown = 0f; // a boss kill on the last tick must not freeze the next battle
                _slowMoLeft = 0f;
                Battle.Begin(_flow.Battle);
                _screen.ShowCooldowns(_flow.Battle); // bars exist before the first battle frame (no mid-battle creation)
            }
            else if (phase == RunPhase.Prepare)
            {
                Battle.End();
            }
            if (phase != RunPhase.Battle)
            {
                _paused = false; // a battle that ends while paused (test stepping, last tick) leaves no stale pause
                _screen.HideCooldowns();
                UpdatePauseMenu();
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
                ClearBanner.Show("Wave cleared!", 1.3f);
                int gained = _flow.Run.Coins - _coinsBeforeTick;
                var size = _screen.Stage.rect.size;
                Coins.Fly(new Vector2(size.x * 0.5f, _screen.Layout.ArenaHeight * 0.55f), _flow.Run.Coins - gained, gained, _screen.Hud);
            }
            if (slide) Slide(phase);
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

        void RefreshPrepare()
        {
            if (_flow == null) return;
            BattleButton.interactable = _flow.CanStartBattle;
            _screen.Hud.Render(_flow.Run); // rerolls change coins without touching the inventory
            StatsBar.Render(BagStats.Of(_flow.Run.Bag, _flow.Balance)); // bag edits only happen while preparing
            if (_flow.Phase != RunPhase.Prepare) return;
            PreviewSummary = Preview(_flow);
            PreviewText.text = $"Wave {_flow.Wave}";
            ShowPreviewIcons();
            ThreatText.text = EnemyHints.ThreatLine(_flow.NewThreats);
            SummaryText.text = EnemyHints.SummaryLine(_flow.LastSummary);
            // GD 5.2: warn in place, never block Battle.
            _battleLabel.text = _flow.NeedsAntiAirWarning ? "BATTLE\n<size=28><color=#FFE08A>No anti-air!</color></size>" : "BATTLE";
            Shop.Refresh();
        }

        void RefreshHud()
        {
            if (_flow == null) return;
            var hud = _screen.Hud;
            hud.SetWave(_flow.Wave, _flow.WaveCount);
            hud.SetBattleControls(_flow.Phase == RunPhase.Battle, _paused, Speed);
            hud.Render(_flow.Run);
        }

        /// <summary>"Next: Blue Slime ×5, Red Slime ×3" in first-appearance order (GD 9.1 wave preview).</summary>
        /// <summary>Demo "Wave N" row: one icon per enemy kind of the coming wave, with its count.</summary>
        void ShowPreviewIcons()
        {
            int fit = Mathf.Min(MaxPreviewIcons, WavePreview.MaxIcons(_screen.Stage.rect.width, PreviewLabelW, LayoutMath.PreviewHeight - 8f, 56f));
            var row = WavePreview.Kinds(_flow.CurrentWave.SpawnCodes, fit,
                c => (_flow.Balance.Enemy(c).Skills & EnemySkill.Boss) != 0);
            int n = row.Codes.Length;
            for (int i = 0; i < n; i++)
            {
                _previewIcons[i].sprite = GameArt.Enemy(row.Codes[i]);
                _previewIcons[i].rectTransform.localScale = new Vector3(EnemyLook.Mirror(row.Codes[i]) ? -1f : 1f, 1f, 1f);
                _previewCounts[i].text = "×" + row.Counts[i];
            }
            PreviewIconCount = n;
            _previewMore.text = row.Hidden > 0 ? "+" + row.Hidden : "";
            if (n < MaxPreviewIcons)
            {
                var r = (RectTransform)_previewMore.transform;
                var at = _previewSlots[n].anchoredPosition;
                r.anchoredPosition = new Vector2(at.x, r.anchoredPosition.y);
            }
            bool show = _flow.Phase == RunPhase.Prepare;
            for (int i = 0; i < MaxPreviewIcons; i++)
            {
                _previewSlots[i].gameObject.SetActive(show && i < n);
                _previewCounts[i].gameObject.SetActive(show && i < n);
            }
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
                    if ((e.Type == CombatEventType.Hit && e.Crit) || (e.Type == CombatEventType.Kill && e.Code == 'K'))
                        RequestHitStop(0.04f);
                    if (e.Type == CombatEventType.Kill && e.Code == 'K' && !Juice.ReduceMotion) _slowMoLeft = SlowMoTime; // A4: the King falls slowly
                    if (e.Type == CombatEventType.Leak) { _lastLeaker = _flow.Balance.Enemy(e.Code).Name; _screen.Hud.Hurt(); RunLeaks++; }
                    if (e.Type == CombatEventType.Kill) RunKills++;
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

        void UpdatePauseMenu()
        {
            if (PauseMenu == null) return;
            bool show = _paused && _flow != null && _flow.Phase == RunPhase.Battle && !Settings.gameObject.activeSelf;
            if (show && !PauseMenu.gameObject.activeSelf) PauseMenu.Show();
            else if (!show && PauseMenu.gameObject.activeSelf) PauseMenu.Hide();
        }

        void Update()
        {
            if (BattleGlow != null && BattleButton.gameObject.activeInHierarchy)
            {
                float a = !BattleButton.interactable ? 0f : Juice.ReduceMotion ? 0.15f : 0.15f + 0.15f * Mathf.Sin(Time.unscaledTime * 3.2f);
                var g = BattleGlow.color;
                if (!Mathf.Approximately(g.a, a)) { g.a = a; BattleGlow.color = g; }
            }
            if (_resultDelay > 0f)
            {
                _resultDelay -= Time.unscaledDeltaTime;
                if (_resultDelay <= 0f)
                {
                    bool defeat = _flow != null && _flow.Phase == RunPhase.Defeat;
                    Result.Show(new ResultInfo
                    {
                        Won = !defeat,
                        Title = _resultTitle,
                        Wave = _flow?.Wave ?? 1,
                        WaveCount = _flow?.WaveCount ?? 5,
                        Stars = defeat || _flow == null ? 0 : StarsFor(_flow.Run.Hp, _flow.Run.MaxHp),
                        Coins = _flow?.Run.Coins ?? 0,
                        Kills = RunKills,
                        Leaks = RunLeaks,
                        Cause = defeat && _lastLeaker != null ? $"{_lastLeaker} got through" : null,
                    });
                    // Settings the player opened during the delay stays usable, above the result.
                    if (Settings.gameObject.activeSelf) Settings.transform.SetAsLastSibling();
                }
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

        void OnApplicationPause(bool paused) { if (paused && _flow?.Phase == RunPhase.Battle) Paused = true; }
        void OnApplicationFocus(bool focus) { if (!focus && _flow?.Phase == RunPhase.Battle) Paused = true; }
    }
}
