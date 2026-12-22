using System.Collections.Generic;
using DoggoToss.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// Battle field: procedural sprites, stable per-enemy views (so flashes stay on the right enemy), throw
    /// animation, spinning toys with short trails, poofs, leak shake + red vignette, wave/boss banners and boss bar.
    /// Reads the sim, never writes it.
    /// </summary>
    public sealed class BattleView : MonoBehaviour
    {
        const int MaxProjectiles = 64;

        FieldMapper _map;
        CombatDef _c;
        Image _doggo, _doggoShadow, _vignette, _bossBarBg;
        RectTransform _bossBarFill;
        Text _bossName;
        BannerView _banner;
        public string BannerText => _banner.Caption;
        public RectTransform BannerBox => _banner.Box;
        RectTransform _enemyLayer;
        Image[] _projectiles, _ghostA, _ghostB, _traps;
        readonly Vector2[] _prevA = new Vector2[MaxProjectiles], _prevB = new Vector2[MaxProjectiles];
        /// <summary>Sim enemy cap (CombatSim.MaxEnemies): views, maps and lists are sized for it up front.</summary>
        const int MaxEnemyViews = 64;
        readonly Dictionary<int, EnemyView> _byId = new Dictionary<int, EnemyView>(MaxEnemyViews * 2);
        readonly Stack<EnemyView> _free = new Stack<EnemyView>();
        readonly List<int> _release = new List<int>(MaxEnemyViews);
        int _stamp;
        FloatingTextPool _texts;
        RectTransform _overheadLayer;
        Rect _rect;
        Vector2 _basePos;
        float _shakeLeft, _shakeDuration, _vignetteLeft;
        int _doggoFrame = -1;
        float _idleClock;
        // Kit Doggo frames are 192x224 with the feet at 55.6% / 4.6% (kit hero-animation pivot).
        static readonly Vector2 KitDoggoPivot = new Vector2(0.556f, 0.046f);
        const float KitDoggoAspect = 192f / 224f, KitDoggoHeight = 0.26f;

        public Sprite DoggoSprite => _doggo.sprite;
        string _raccoonText = "";
        bool _uiPrewarmed;

        /// <summary>
        /// uGUI keeps internal lists (graphics per canvas, rebuild queue) that grow the first time many elements turn on
        /// in one frame — 16 hit numbers, 4 toys with trails. Turn every pooled element on once, rebuild, turn them off:
        /// those lists reach full size before the first battle frame instead of during it.
        /// </summary>
        void PrewarmUi()
        {
            if (_uiPrewarmed) return;
            _uiPrewarmed = true;
            var pooled = new List<GameObject>();
            foreach (var g in _projectiles) pooled.Add(g.gameObject);
            foreach (var g in _ghostA) pooled.Add(g.gameObject);
            foreach (var g in _ghostB) pooled.Add(g.gameObject);
            foreach (var g in _traps) pooled.Add(g.gameObject);
            foreach (var v in _free) { pooled.Add(v.gameObject); pooled.Add(v.Overhead); }
            foreach (Transform t in _texts.transform) pooled.Add(t.gameObject);
            foreach (Transform t in Particles.transform) pooled.Add(t.gameObject);
            foreach (Transform t in Impacts.transform) pooled.Add(t.gameObject);
            foreach (var w in _laneWarn) pooled.Add(w.gameObject);
            pooled.Add(_critFlash.gameObject);
            var was = new List<bool>(pooled.Count);
            foreach (var go in pooled) { was.Add(go.activeSelf); go.SetActive(true); }
            var off = new List<Behaviour>();
            foreach (var go in pooled)
                foreach (var g in go.GetComponentsInChildren<Graphic>(true))
                    if (!g.enabled) { off.Add(g); g.enabled = true; }
            // Text meshes size their buffers to the longest string they have shown, and the dynamic font atlas adds
            // glyphs per size on demand: show the longest popup at every popup size once.
            var texts = _texts.GetComponentsInChildren<Text>(true);
            if (texts.Length > 0)
            {
                // Words too (TIED!, SQUEAK!, SLIP!, IMMUNE, the King's "!" at 64): a first chicken or summon mid-battle
                // must not grow the font atlas (M7 review).
                foreach (int size in PopupSizes)
                    texts[0].font.RequestCharactersInTexture("CRIT 0123456789+-DOGEcoinsTIEDSQUAKLPMN!", size);
            }
            // Every popup slot, at every popup size (hits 30, heals 34, crits/leaks 40), rebuilt once.
            foreach (int size in new[] { 30, 34, 36, 40, 48 })
            {
                foreach (var t in texts) { t.text = "CRIT 99999"; t.fontSize = size; }
                Canvas.ForceUpdateCanvases();
                foreach (var t in texts) { t.text = "-60 coins"; }
                Canvas.ForceUpdateCanvases();
            }
            _combo.font.RequestCharactersInTexture("x0123456789!", ComboSize, FontStyle.Bold);
            _combo.text = ComboLabels[ComboMax];
            Canvas.ForceUpdateCanvases();
            _combo.text = "";
            foreach (var t in texts) t.text = "";
            foreach (var g in off) g.enabled = false;
            for (int i = 0; i < pooled.Count; i++) pooled[i].SetActive(was[i]);
            Canvas.ForceUpdateCanvases();
        }
        public RectTransform ActorLayer => _enemyLayer;
        public RingFx Rings { get; private set; }
        public EnemyView ViewOfEnemy(int id) => _byId.TryGetValue(id, out var v) ? v : null;
        const string ImmuneText = "IMMUNE";
        static Color WaterRing => EffectColors.Current.waterRing;
        static Color ChickenRing => EffectColors.Current.chickenRing;
        static Color MudRing => EffectColors.Current.mudRing;
        static readonly Color ImmuneColor = new Color32(0x9C, 0xD2, 0xFF, 0xFF);

        /// <summary>The thrown toy's definition by its bag uid (a few items: a loop, no allocation).</summary>
        static ItemDef ItemOf(CombatSim sim, int uid)
        {
            for (int i = 0; i < sim.ItemCount; i++) if (sim.Item(i).Uid == uid) return sim.Item(i).Def;
            return null;
        }

        /// <summary>Toys whose hit slows, roots, stuns or moves — what Ice Cube shrugs off (GD 7.1). Read from the stats.</summary>
        public static bool IsControl(ItemDef d) =>
            d != null && (d.LevelStats.ContainsKey(StatKeys.SlowDuration) || d.LevelStats.ContainsKey(StatKeys.RootDuration)
                          || d.LevelStats.ContainsKey(StatKeys.PushDistance));

        /// <summary>Tick of the last IMMUNE label: one splash over many Ice Cubes says it once, not once per cube.</summary>
        int _immuneTick = -1;
        const float KillStreakWindow = 0.6f;
        float _lastKillAt = -10f;
        int _killStreak;
        /// <summary>Kills in the current quick streak (0 = a lone kill).</summary>
        public int KillStreak => _killStreak;
        // M57: the same streak, counted out loud over Doggo's head from the third quick kill on.
        public const int ComboFrom = 3;
        const int ComboMax = 99, ComboSize = 44;
        const float ComboLife = 0.9f, ComboPop = 0.18f;
        static readonly string[] ComboLabels = BuildComboLabels();
        static string[] BuildComboLabels()
        {
            var a = new string[ComboMax + 1];
            for (int i = 0; i <= ComboMax; i++) a[i] = "x" + i + "!";
            return a;
        }
        Text _combo;
        int _comboCount;
        float _comboAge = ComboLife;
        Vector2 _comboAt;
        /// <summary>The combo on screen ("" when none).</summary>
        public string ComboText => _combo.text;

        void AddCombo(bool quick)
        {
            _comboCount = quick ? Mathf.Min(_comboCount + 1, ComboMax) : 1;
            if (_comboCount < ComboFrom) return;
            _combo.text = ComboLabels[_comboCount];
            _comboAge = 0f;
            PlaceCombo();
        }

        void ClearCombo()
        {
            _comboCount = 0;
            _comboAge = ComboLife;
            _combo.text = ""; // stays active and blank, like the popups (no Graphic toggling)
        }

        void PlaceCombo()
        {
            float pop = Juice.ReduceMotion ? 1f : Mathf.LerpUnclamped(1.6f, 1f, Ease.OutBack(_comboAge / ComboPop));
            float big = 1f + 0.03f * Mathf.Min(_comboCount - ComboFrom, 10); // a longer streak reads bigger
            var rt = _combo.rectTransform;
            rt.localScale = new Vector3(pop * big, pop * big, 1f);
            rt.anchoredPosition = _comboAt;
            var c = _combo.color;
            c.a = Mathf.Clamp01((ComboLife - _comboAge) / 0.25f);
            _combo.color = c;
        }
        /// <summary>Id of the toy behind the latest hit (tests: each toy has its own look).</summary>
        public string LastHitFx { get; private set; }

        /// <summary>Toys drawn in the air right now.</summary>
        public int ActiveProjectileCount
        {
            get
            {
                int n = 0;
                foreach (var p in _projectiles) if (p.gameObject.activeSelf) n++;
                return n;
            }
        }

        /// <summary>The battle is over: toys still in the air vanish instead of hanging frozen behind the result.</summary>
        public void ClearProjectiles()
        {
            for (int i = 0; i < MaxProjectiles; i++)
            {
                if (!_projectiles[i].gameObject.activeSelf) continue;
                _projectiles[i].gameObject.SetActive(false);
                _ghostA[i].gameObject.SetActive(false);
                _ghostB[i].gameObject.SetActive(false);
            }
        }
        public RectTransform BossBarRect => (RectTransform)_bossBarBg.transform;
        public Sprite BossBarSprite => _bossBarBg.sprite;
        /// <summary>Below the HUD and its speed/DEV row (that row ends at HudHeight + 36), so the boss bar never covers a button.</summary>
        public const float BossBarTop = LayoutMath.HudHeight + 48f;
        /// <summary>Banners sit under the boss bar.</summary>
        public const float BannerCenterY = BossBarTop + 34f + 30f + 55f; // air under the boss bar (M12b)
        readonly RectTransform[] _sortT = new RectTransform[160];
        readonly float[] _sortY = new float[160];

        /// <summary>Feet y (screen, down) of an actor in <see cref="ActorLayer"/>, or null for non-actors.</summary>
        public float? FeetOf(RectTransform t)
        {
            if (t == _doggo.rectTransform) return -t.anchoredPosition.y;
            var ev = t.GetComponent<EnemyView>();
            return ev != null && ev.EnemyId >= 0 ? SortKey(ev) : (float?)null;
        }

        // ---- M7 group A: impact stars, crit flash, death pops, lane warnings ----
        const int Lanes = 3;
        /// <summary>Progress (0 spawn → 1 leak) from which an enemy flags its lane as about to get through.</summary>
        public const float WarnProgress = 0.85f;
        readonly Image[] _laneWarn = new Image[Lanes];
        readonly bool[] _warned = new bool[Lanes];
        bool _anyWarn;
        Image _critFlash;
        float _critFlashLeft, _critFlashTime = 0.1f;
        readonly List<EnemyView> _dying = new List<EnemyView>(MaxEnemyViews);
        static Color HitSpark => EffectColors.Current.hitSpark;
        static Color CritSpark => EffectColors.Current.critSpark;
        static readonly Color KillSpark = new Color32(0xFF, 0xE0, 0x60, 0xFF), SpawnDust = new Color32(0xC8, 0xB0, 0x88, 0xFF);

        public ImpactPool Impacts { get; private set; }
        Vector2 _doggoBase;
        float _hurtLeft;
        const float HurtTime = 0.35f;
        static readonly Color HurtTint = new Color(1f, 0.45f, 0.45f, 1f);
        /// <summary>Doggo is showing the hurt flinch (a leak just happened).</summary>
        public bool DoggoHurt => _hurtLeft > 0f;
        public Color DoggoTint => _doggo.color;
        bool _cheering;
        float _cheerAge;
        /// <summary>Victory: Doggo hops for joy behind the result until the next run begins (M7 A10).</summary>
        public void Cheer() { if (!Juice.ReduceMotion) { _cheering = true; _cheerAge = 0f; } }
        public bool Cheering => _cheering;
        public bool LaneWarned(int lane) => _warned[lane];
        public bool ScreenFlashing => _critFlash.gameObject.activeSelf;
        public int DyingCount => _dying.Count;

        /// <summary>White flash over the whole field (crits, boss kill). Off with Reduce Motion.</summary>
        void FlashScreen(float seconds) => FlashScreen(seconds, new Color(1f, 1f, 1f, EffectColors.Current.screenFlash));

        Color _flashColor = new Color(1f, 1f, 1f, 0.28f);
        /// <summary>Colour of the current full-field flash (white for hits, dark for the boss entrance).</summary>
        public Color ScreenFlashColor => _flashColor;

        void FlashScreen(float seconds, Color color)
        {
            if (Juice.ReduceMotion) return;
            _critFlashTime = _critFlashLeft = seconds;
            _flashColor = color;
            _critFlash.color = color;
            _critFlash.gameObject.SetActive(true);
        }

        void FlushDying()
        {
            foreach (var v in _dying) { v.Hide(); _free.Push(v); }
            _dying.Clear();
        }

        /// <summary>A lane glows red at Doggo's end while an enemy in it is close to getting through.</summary>
        void SyncLaneWarnings(CombatSim sim)
        {
            for (int lane = 0; lane < Lanes; lane++) _warned[lane] = false;
            for (int slot = 0; slot < sim.EnemyCapacity; slot++)
            {
                ref readonly var e = ref sim.Enemy(slot);
                if (e.Alive && e.P >= WarnProgress && e.Lane >= 0 && e.Lane < Lanes) _warned[e.Lane] = true;
            }
            _anyWarn = false;
            for (int lane = 0; lane < Lanes; lane++)
            {
                var w = _laneWarn[lane];
                if (w.gameObject.activeSelf != _warned[lane]) w.gameObject.SetActive(_warned[lane]);
                if (!_warned[lane]) continue;
                _anyWarn = true;
                var at = _map.ToLocal(Field.EnemyPos(_c, 1f, lane));
                float size = _map.EnemyWidth(Field.EnemyPos(_c, 1f, lane).Y, false) * 1.8f;
                var rt = w.rectTransform;
                rt.anchoredPosition = new Vector2(at.x, -(at.y - size * 0.15f));
                rt.sizeDelta = new Vector2(size, size * 0.45f);
            }
        }

        public RectTransform Rect => (RectTransform)transform;
        public int VisibleEnemyCount { get; private set; }
        public ParticleBurst Particles { get; private set; }
        public Vector2 ShakeOffset { get; private set; }

        public static BattleView Create(Transform parent)
        {
            KitArt.PrewarmEnemies(); // first gorilla at 4x must not stall on a texture load
            NumberText.Prewarm();
            var rt = UiFactory.Rect("Battle", parent);
            var v = rt.gameObject.AddComponent<BattleView>();
            v._traps = new Image[32];
            for (int i = 0; i < v._traps.Length; i++)
            {
                v._traps[i] = UiFactory.Image($"Trap{i}", rt, Color.white);
                v._traps[i].sprite = GameArt.Item("banana-peel", 1);
                v._traps[i].preserveAspect = true;
                v._traps[i].gameObject.SetActive(false);
            }
            v._enemyLayer = UiFactory.Rect("Enemies", rt);
            UiFactory.Stretch(v._enemyLayer);
            v._enemyLayer.pivot = new Vector2(0f, 1f);
            v._doggoShadow = UiFactory.Image("DoggoShadow", v._enemyLayer, Color.white);
            v._doggoShadow.sprite = ProceduralArt.Shadow;
            v._doggo = UiFactory.Image("Doggo", v._enemyLayer, Color.white); // sorted with the enemies by feet
            v._doggo.sprite = GameArt.HasKitDoggo ? KitArt.DoggoIdle(0) : ProceduralArt.Doggo(0);
            v._doggo.rectTransform.pivot = GameArt.HasKitDoggo ? KitDoggoPivot : new Vector2(0.5f, 0f);
            v._projectiles = new Image[MaxProjectiles];
            v._ghostA = new Image[MaxProjectiles];
            v._ghostB = new Image[MaxProjectiles];
            for (int i = 0; i < MaxProjectiles; i++)
            {
                v._ghostB[i] = v.ProjectileImage($"GB{i}", rt);
                v._ghostA[i] = v.ProjectileImage($"GA{i}", rt);
                v._projectiles[i] = v.ProjectileImage($"P{i}", rt);
            }
            // Prompt §11: prewarm pools for the biggest wave — no view is created mid-battle (boss summons included).
            v._overheadLayer = UiFactory.Rect("Overheads", rt); // ordered above the effects below
            UiFactory.Stretch(v._overheadLayer);
            v._overheadLayer.pivot = new Vector2(0f, 1f);
            for (int i = 0; i < MaxEnemyViews; i++) { var ev = EnemyView.Create(v._enemyLayer, v._overheadLayer); ev.Hide(); v._free.Push(ev); }
            v.Rings = RingFx.Create(rt);
            v.Rings.transform.SetSiblingIndex(v._enemyLayer.GetSiblingIndex()); // on the ground, under the actors
            // Lane warnings sit on the ground at Doggo's end of each lane, under the actors.
            for (int lane = 0; lane < Lanes; lane++)
            {
                var w = UiFactory.Image($"LaneWarn{lane}", rt, new Color(1f, 0.15f, 0.1f, 0f));
                w.sprite = ProceduralArt.Particle;
                w.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                w.gameObject.SetActive(false);
                w.transform.SetSiblingIndex(v._enemyLayer.GetSiblingIndex());
                v._laneWarn[lane] = w;
            }
            v.Particles = ParticleBurst.Create(rt);
            v.Impacts = ImpactPool.Create(rt);
            v._texts = FloatingTextPool.Create(rt);
            v._combo = UiFactory.Text("Combo", rt, "", ComboSize, TextAnchor.MiddleCenter, new Color32(0xFF, 0xD2, 0x3A, 0xFF));
            v._combo.fontStyle = FontStyle.Bold;
            v._combo.horizontalOverflow = HorizontalWrapMode.Overflow;
            v._combo.raycastTarget = false;
            v._combo.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            v._combo.rectTransform.sizeDelta = new Vector2(160f, 60f);
            var comboEdge = v._combo.gameObject.AddComponent<Outline>();
            comboEdge.effectColor = new Color32(0x2E, 0x1A, 0x0C, 0xFF);
            comboEdge.effectDistance = new Vector2(3.5f, -3.5f);
            v._vignette = UiFactory.Image("Vignette", rt, new Color(0.85f, 0.1f, 0.1f, 0f));
            UiFactory.Stretch(v._vignette.rectTransform);
            v._critFlash = UiFactory.Image("CritFlash", rt, new Color(1f, 1f, 1f, 0f));
            UiFactory.Stretch(v._critFlash.rectTransform);
            v._critFlash.gameObject.SetActive(false);
            v._bossBarBg = UiFactory.Image("BossBar", rt, new Color(0f, 0f, 0f, 0.45f));
            var bossFill = UiFactory.Image("Fill", v._bossBarBg.transform, new Color32(0xE0, 0x40, 0x40, 0xFF));
            v._bossBarFill = (RectTransform)bossFill.transform;
            // Framed like the HUD's HP pill (M12b: a bare red strip read as a glitch).
            UiSkin.Sliced(v._bossBarBg, KitArt.Gui(KitGui.HpTrack), 17f);
            UiSkin.Sliced(bossFill, KitArt.Gui(KitGui.HpFill), 15f);
            v._bossName = UiFactory.Text("BossName", v._bossBarBg.transform, "Gorilla King", 26, TextAnchor.MiddleCenter, Color.white);
            UiFactory.Stretch((RectTransform)v._bossName.transform);
            v._bossBarBg.gameObject.SetActive(false);
            v._banner = BannerView.Create(rt, "Banner");
            // Draw order (M7 review): effects and the banner, then enemy HP bars/badges, then numbers on top.
            v._banner.transform.SetSiblingIndex(v._texts.transform.GetSiblingIndex());
            v._overheadLayer.SetSiblingIndex(v._texts.transform.GetSiblingIndex());
            v._texts.transform.SetSiblingIndex(v._overheadLayer.GetSiblingIndex()); // moving up lands after: numbers back on top
            rt.gameObject.SetActive(false);
            return v;
        }

        Image ProjectileImage(string name, Transform parent)
        {
            var img = UiFactory.Image(name, parent, Color.white);
            img.preserveAspect = true;
            img.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            img.gameObject.SetActive(false);
            return img;
        }

        public void Layout(float x, float y, float w, float h)
        {
            UiFactory.Place(Rect, x, y, w, h);
            _basePos = Rect.anchoredPosition;
            _rect = new Rect(0, 0, w, h);
            if (_c != null) PlaceStatic();
        }

        public void Begin(CombatSim sim)
        {
            _c = sim.Combat;
            _bal = sim.Balance;
            _raccoonText = $"-{_c.RaccoonPenalty} coins"; // built once per battle, not on every raccoon leak
            // Sprites for every enemy kind (summons and splits included) and every toy, before the first frame.
            foreach (var def in sim.Balance.Enemies) { GameArt.Enemy(def.Code); GameArt.EnemyFlash(def.Code); }
            foreach (var item in sim.Balance.Items) GameArt.Item(item.Id, 1);
            var _ = ProceduralArt.StatusStrip; // status badges built before the first frame
            foreach (var v in _byId.Values) { v.Hide(); _free.Push(v); }
            _byId.Clear();
            _batPhase.Clear();
            _texts.Clear();
            LastSpawnFx = null;
            AudioPlayer.SetBossDrums(false);
            Particles.Clear();
            Impacts.Clear();
            FlushDying();
            _hurtLeft = 0f;
            _cheering = false;
            _killStreak = 0;
            ClearCombo();
            _lastKillAt = -10f;
            _doggo.color = Color.white;
            _critFlashLeft = 0f;
            _critFlash.gameObject.SetActive(false);
            for (int lane = 0; lane < Lanes; lane++) { _warned[lane] = false; _laneWarn[lane].gameObject.SetActive(false); }
            Rings.Clear();
            _immuneTick = -1;
            _bossBarBg.gameObject.SetActive(false);
            gameObject.SetActive(true);
            PrewarmUi();
            PlaceStatic();
            ShowBanner($"Wave {sim.Wave.Number}", 1.1f);
            Sync(sim);
        }

        void PlaceStatic()
        {
            _map = new FieldMapper(_rect.width, _rect.height);
            if (_texts != null && _c != null) // M33: words float above the top lane's heads
            {
                var top = Field.EnemyPos(_c, 0f, 0);
                _texts.WordFloor = _map.ToLocal(top).y - _map.EnemyWidth(top.Y, false) * 1.15f;
            }
            // Doggo stands with his feet on his logical point (demo: hero pivot at the feet).
            float d = _map.HeroHeight(_c.DoggoPos.Y);
            var dp = _map.ToLocal(_c.DoggoPos);
            UiFactory.Place((RectTransform)_doggoShadow.transform, dp.x - d * 0.22f, dp.y - d * 0.04f, d * 0.44f, d * 0.08f);
            _doggoBase = new Vector2(dp.x, -dp.y);
            _comboAt = new Vector2(Mathf.Max(dp.x, 90f), -(dp.y - d * 1.12f)); // over his head, whole on screen
            _doggo.rectTransform.anchoredPosition = _doggoBase;
            _doggo.rectTransform.sizeDelta = GameArt.HasKitDoggo ? new Vector2(d * KitDoggoAspect, d) : new Vector2(d, d);
            // The arena starts at the top of the screen: keep the boss bar under the HUD pills.
            UiFactory.Place((RectTransform)_bossBarBg.transform, _rect.width * 0.2f, BossBarTop, _rect.width * 0.6f, 34f);
            // High on the field, under the HUD and boss bar: clear of the dock (BACKPACK) still sliding in.
            _banner.Place(_rect.width / 2f, BannerCenterY, Mathf.Min(_rect.width * 0.8f, 640f), 110f);
        }

        public void End()
        {
            ShakeOffset = Vector2.zero;
            Rect.anchoredPosition = _basePos;
            _cheering = false;
            _doggo.rectTransform.anchoredPosition = _doggoBase;
            gameObject.SetActive(false);
        }

        /// <summary>Half the banner plate's height (BannerView.Place uses 110).</summary>
        public const float BannerHalfHeight = 55f;

        /// <summary>Banner text in the middle of the field; while it shows, new popups keep below it (M12c).</summary>
        public void ShowBanner(string text, float seconds)
        {
            _banner.Show(text, seconds);
            _texts.Ceiling = BannerCenterY + BannerHalfHeight + 8f;
        }

        /// <summary>Small screen shake (prompt §10: very light, off with Reduce Motion).</summary>
        public void Shake(float seconds)
        {
            if (Juice.ReduceMotion) return;
            _shakeLeft = _shakeDuration = seconds;
        }

        /// <summary>Turns this tick's events into feedback. Call after every sim tick.</summary>
        /// <summary>M35 (step 5): wave finales shown — the kill that clears a wave gets its own moment.</summary>
        public int FinaleCount { get; private set; }

        public void Consume(CombatSim sim)
        {
            if (!gameObject.activeSelf) return;
            bool kill = false, boss = false;
            Vector2 lastKill = default;
            for (int i = 0; i < sim.EventCount; i++)
            {
                ref readonly var e = ref sim.Event(i);
                var at = EventSpot(e.Pos, e.Code, sim.Balance);
                switch (e.Type)
                {
                    case CombatEventType.Throw:
                    {
                        var td = ItemOf(sim, e.ItemUid);
                        AudioPlayer.Play(Sfx.Throw, WeaponFx.For(td?.Id).Pitch); // each toy has its own voice (M7 B)
                        break;
                    }
                    case CombatEventType.Hit:
                    {
                        var hd = ItemOf(sim, e.ItemUid);
                        var fx = WeaponFx.For(hd?.Id);
                        LastHitFx = hd?.Id;
                        bool immune = e.Code != '\0' && (sim.Balance.Enemy(e.Code).Skills & EnemySkill.ImmuneControl) != 0;
                        AudioPlayer.Play(e.Crit ? Sfx.Crit : Sfx.Hit, fx.Pitch);
                        if (_byId.TryGetValue(e.EnemyId, out var hit)) hit.Hit();
                        {
                            float w = _map.EnemyWidth(e.Pos.Y, false);
                            var mid = at - new Vector2(0f, w * 0.5f);
                            if (e.Crit)
                            {
                                Impacts.Hit(mid, CritSpark, w * 1.3f, 0.2f);
                                // M51 (user: "chớp chớp"): a fast stream of crits strobed the whole field; off unless asked for.
                                if (EffectColors.Current.critFlashesScreen) FlashScreen(0.08f);
                            }
                            else Impacts.Hit(mid, fx.Spark, w * fx.SparkScale);
                            // The toy's own debris: tennis fuzz, water drops, mud, kibble crumbs (M7 B).
                            if (!Juice.ReduceMotion) Particles.Burst(mid, fx.Bits, fx.BitCount, fx.BitSpeed);
                            if (hd != null && hd.Id == "rope-knot" && !immune) _texts.Spawn(WeaponFx.Tied, mid - new Vector2(0f, w * 0.9f), fx.Spark, 30, flavor: true);
                        }
                        if (e.Code != '\0' && _immuneTick != sim.TickCount && (sim.Balance.Enemy(e.Code).Skills & EnemySkill.ImmuneControl) != 0
                            && IsControl(hd))
                        {
                            _immuneTick = sim.TickCount;
                            // M7 C4: the toy glances off the ice - a high clink and a few shards.
                            AudioPlayer.Play(Sfx.Dodge, 1.8f);
                            if (!Juice.ReduceMotion) Particles.Burst(at - new Vector2(0f, _map.EnemyWidth(e.Pos.Y, false) * 0.5f), ImmuneColor, 6, 260f);
                            _texts.Spawn(ImmuneText, at - new Vector2(0f, _map.EnemyWidth(e.Pos.Y, false) * 1.35f), ImmuneColor, 30);
                        }
                        _texts.ShowHit(e.EnemyId, e.Amount, e.Crit, at - new Vector2(0f, _map.EnemyWidth(e.Pos.Y, false) * 1.05f));
                        break;
                    }
                    case CombatEventType.Dodge:
                        AudioPlayer.Play(Sfx.Dodge);
                        // M33 (review): over the head like the other words, not on the body.
                        _texts.Spawn("DODGE", at - new Vector2(0f, _map.EnemyWidth(e.Pos.Y, false) * 1.2f), new Color32(0xBF, 0xE4, 0xFF, 0xFF), 36, flavor: true);
                        break;
                    case CombatEventType.Kill:
                        kill = true;
                        boss |= e.Code == 'K';
                        lastKill = at - new Vector2(0f, _map.EnemyWidth(e.Pos.Y, e.Code == 'K') * 0.5f);
                        // M7 D1: kills close together climb a semitone each (up to +6) - a combo you can hear.
                        AddCombo(Time.unscaledTime - _lastKillAt < KillStreakWindow);
                        _killStreak = Time.unscaledTime - _lastKillAt < KillStreakWindow ? Mathf.Min(_killStreak + 1, 6) : 0;
                        _lastKillAt = Time.unscaledTime;
                        AudioPlayer.Play(Sfx.Death, Mathf.Pow(2f, _killStreak / 12f));
                        if (_byId.TryGetValue(e.EnemyId, out var dead)) dead.Killed = true; // pops instead of vanishing
                        {
                            float w = _map.EnemyWidth(e.Pos.Y, e.Code == 'K');
                            var mid = at - new Vector2(0f, w * 0.5f);
                            if (e.Code == 'K')
                            {
                                // Boss down: the biggest moment of the run.
                                Particles.Burst(mid, EnemyLook.ColorFor(e.Code), 30, 520f);
                                Impacts.Sparkle(mid, KillSpark, 7, w * 0.3f);
                                Shake(0.4f);
                                FlashScreen(0.15f);
                            }
                            else
                            {
                                Particles.Burst(mid, EnemyLook.ColorFor(e.Code), e.Code == 'P' ? 14 : 8);
                                Impacts.Sparkle(mid, KillSpark, 3, w * 0.28f);
                            }
                        }
                        break;
                    case CombatEventType.Heal:
                        _texts.Spawn(NumberText.Plus(e.Amount), at, new Color32(0x7C, 0xE8, 0x6A, 0xFF), 34);
                        break;
                    case CombatEventType.Overflow:
                        // Spec M3a 2.7: never fail silently — something (enemy/projectile/trap) was dropped.
                        Debug.LogError($"[Doggo Toss] Combat pool overflow at t={sim.Time:0.00}s in wave {sim.Wave.Number}: an enemy, projectile or trap was dropped.");
                        break;
                    case CombatEventType.Land:
                    {
                        var d = ItemOf(sim, e.ItemUid);
                        if (d == null) break;
                        // Real radii from GD 4.2 in screen pixels (x scale), drawn as a ground ellipse.
                        if (d.Id == "water-balloon") Rings.Spawn(at, 0.18f * FieldMapper.XSpan * _map.Width, WaterRing, d.Id);
                        else if (d.Id == "rubber-chicken")
                        {
                            Rings.Spawn(at, 0.12f * FieldMapper.XSpan * _map.Width, ChickenRing, d.Id);
                            _texts.Spawn(WeaponFx.Squeak, at - new Vector2(0f, 0.06f * _map.Height), WeaponFx.For(d.Id).Spark, 34, flavor: true);
                        }
                        else if (d.Id == "mud-ball") Rings.Spawn(at, 0.06f * FieldMapper.XSpan * _map.Width, MudRing, d.Id);
                        break;
                    }
                    case CombatEventType.TrapTriggered:
                    {
                        // Banana: the victim slips - a word and a little burst of stars.
                        var bd = ItemOf(sim, e.ItemUid);
                        var bfx = WeaponFx.For(bd?.Id);
                        if (bfx.Word.Length > 0) _texts.Spawn(bfx.Word, at - new Vector2(0f, _map.EnemyWidth(e.Pos.Y, false) * 1.2f), bfx.Spark, 34, flavor: true);
                        Impacts.Sparkle(at - new Vector2(0f, _map.EnemyWidth(e.Pos.Y, false) * 0.5f), bfx.Spark, 3, _map.EnemyWidth(e.Pos.Y, false) * 0.25f);
                        break;
                    }
                    case CombatEventType.Spawn:
                        // A puff where it appears (the view grows in: EnemyView spawn pop).
                        Particles.Burst(at, SpawnDust, 4, 140f);
                        if (e.Code == 'p')
                        {
                            // M7 C3: the purple slime bursts and its children jump out.
                            LastSpawnFx = SplitFx;
                            Particles.Burst(at, SplitGoo, 10, 300f);
                        }
                        else if (e.Code == 'm')
                        {
                            // M7 C3: the king calls — smoke where the monkey drops in, "!" over the king.
                            LastSpawnFx = SummonFx;
                            Particles.Burst(at, SummonSmoke, 12, 220f);
                            int king = BossSlot(sim);
                            var shout = king >= 0 ? _map.ToLocal(sim.EnemyPos(king)) : at;
                            _texts.Spawn(Shout, shout - new Vector2(0f, _map.EnemyWidth(sim.EnemyPos(Mathf.Max(0, king)).Y, true) * 0.9f), ShoutColor, 64);
                        }
                        if (e.Code == 'K')
                        {
                            ShowBanner("Gorilla King!", 1.6f);
                            FlashScreen(0.5f, new Color(0f, 0f, 0f, 0.45f)); // M7 C5: the field darkens as he stomps in
                            Shake(0.3f); // the king stomps in
                            Particles.Burst(at, SpawnDust, 14, 360f);
                        }
                        break;
                    case CombatEventType.Leak:
                        AudioPlayer.Play(Sfx.Leak);
                        var doggo = _map.ToLocal(_c.DoggoPos);
                        _texts.Spawn(NumberText.Minus(e.Amount), doggo, new Color32(0xFF, 0x5A, 0x4A, 0xFF), 40);
                        var leaker = sim.Balance.Enemy(e.Code);
                        bool rewardLeft = sim.Wave.Number <= sim.Balance.Economy.WaveRewards.Count;
                        if ((leaker.Skills & EnemySkill.StealsReward) != 0 && rewardLeft)
                            _texts.Spawn(_raccoonText, doggo + new Vector2(0f, 50f), new Color32(0xFF, 0xD2, 0x7A, 0xFF), 30);
                        Shake(0.15f);
                        _vignetteLeft = 0.35f;
                        _hurtLeft = HurtTime;
                        break;
                }
            }
            // M35 (step 5): the kill that clears the wave gets a moment of its own (the King has his own, bigger one).
            if (kill && !boss && sim.Outcome == CombatOutcome.WaveCleared)
            {
                FinaleCount++;
                Haptics.Pulse(HapticKind.Heavy);
                if (!Juice.ReduceMotion) Particles.Burst(lastKill, KillSpark, 22, 460f);
                Impacts.Sparkle(lastKill, KillSpark, 5, 40f);
                Shake(0.22f);
                FlashScreen(0.1f);
            }
        }

        /// <summary>Moves enemies, toys, traps and Doggo to the sim's current state. Call once per frame.</summary>
        public const string SplitFx = "split", SummonFx = "summon", Shout = "!";
        static readonly Color SplitGoo = new Color32(0xB0, 0x6A, 0xE8, 0xFF), SummonSmoke = new Color32(0x9A, 0x96, 0x90, 0xFF),
            ShoutColor = new Color32(0xFF, 0x4A, 0x3A, 0xFF);
        /// <summary>Last mid-field spawn effect played (tests): split, summon or null.</summary>
        public string LastSpawnFx { get; private set; }
        static readonly int[] PopupSizes = { 28, 30, 32, 34, 36, 40, 42, 44, 48, 56, 64 };

        static int BossSlot(CombatSim sim)
        {
            for (int s = 0; s < sim.EnemyCapacity; s++)
            {
                ref readonly var e = ref sim.Enemy(s);
                if (e.Alive && (e.Def.Skills & EnemySkill.Boss) != 0) return s;
            }
            return -1;
        }

        readonly Dictionary<int, (DashPhase phase, float start)> _batPhase = new Dictionary<int, (DashPhase, float)>(MaxEnemyViews * 2); // sized once: no GC in battle
        /// <summary>Tests: bat wind-ups shown (each gets a "!").</summary>
        public int BatWindups { get; private set; }

        /// <summary>M39: how high a flyer is drawn above its ground spot (share of the field's height).</summary>
        public const float FlyLift = 0.07f;
        BalanceDef _bal;
        public float FieldHeight => _map.Height;

        /// <summary>
        /// Where an event on enemy <paramref name="code"/> at sim position <paramref name="pos"/> shows: its ground spot, lifted
        /// for a flyer so sparks and numbers land on the drawn body, not its shadow (M39 review).
        /// </summary>
        public Vector2 EventSpot(Vec2 pos, char code, BalanceDef balance = null)
        {
            var at = _map.ToLocal(pos);
            var b = balance ?? _bal;
            if (code != '\0' && b != null && b.Enemy(code).Flying) at.y -= FlyLift * _map.Height;
            return at;
        }
        const float FlyerLayer = 100000f;
        /// <summary>Draw order of an actor: by its feet, flyers over the whole ground crowd (M39).</summary>
        static float SortKey(EnemyView v) => v.FeetY + (v.Flying ? FlyerLayer : 0f);

        public void Sync(CombatSim sim)
        {
            _stamp++;
            int visible = 0;
            int bossSlot = -1;
            for (int slot = 0; slot < sim.EnemyCapacity; slot++)
            {
                ref readonly var e = ref sim.Enemy(slot);
                if (!e.Alive) continue;
                if (!_byId.TryGetValue(e.Id, out var view))
                {
                    view = _free.Count > 0 ? _free.Pop() : EnemyView.Create(_enemyLayer, _overheadLayer);
                    _byId[e.Id] = view;
                }
                view.Stamp = _stamp;
                visible++;
                if ((e.Def.Skills & EnemySkill.Boss) != 0) bossSlot = slot;
                var pos = sim.EnemyPos(slot);
                var at = _map.ToLocal(pos);
                if ((e.Def.Skills & EnemySkill.Boss) == 0) // M32: a crowd in one lane fans out a little (drawn only, small: hits still land on it)
                    at.x += ((((e.Id * 5) % 3) + 3) % 3 - 1) * 0.015f * _map.Width;
                float lift = 0f; // above the ground: the shadow stays down (M7 C1)
                if (e.Def.Flying) lift = FlyLift * _map.Height; // M39: above the heads of the crowd, not among them
                if (e.Jumping)
                {
                    float u = Mathf.Clamp01((sim.Time - e.JumpStart) / _c.FishJumpDuration);
                    lift += 4f * 0.05f * u * (1f - u) * _map.Height;
                }
                at.y -= lift;
                bool boss = (e.Def.Skills & EnemySkill.Boss) != 0;
                float size = _map.EnemyWidth(pos.Y, boss) * (boss ? 1f : EnemyLook.SizeFactor(e.Def));
                if (boss) at.x = Mathf.Min(at.x, _map.Width - size * 0.55f); // M32 (review): the King is always whole on screen
                // M7 C2: a slowed enemy bobs slower, a tied one stands still.
                var status = EnemyLook.StatusOf(in e, sim.Time);
                float bobRate = status == EnemyLook.Status.Control ? 0f : sim.Time < e.SlowUntil ? 8f * Mathf.Clamp(e.SlowMul, 0.3f, 1f) : 8f;
                // M45: each kind has its own gait on its own clock (frozen when tied, slower when slowed, faster on a charge).
                float gaitSpeed = bobRate / 8f * (e.Charging ? 1.8f : 1f);
                var pose = view.Gait(in e, sim.Time, gaitSpeed);
                float bob = Juice.ReduceMotion ? 0f
                    : EnemyGait.KindOf(e.Def.Code) == EnemyGait.Kind.None ? Mathf.Abs(Mathf.Sin(sim.Time * bobRate + e.Id)) * 6f
                    : pose.Bob * size;
                // M39: the bat's dash phases read — "!" on the wind-up, a whoosh into the dash, a puff on the brake.
                if (e.Def.Code == 'A')
                {
                    _batPhase.TryGetValue(e.Id, out var was);
                    if (was.phase != e.Dash)
                    {
                        _batPhase[e.Id] = (e.Dash, sim.Time);
                        var head = at - new Vector2(0f, size * 1.05f);
                        if (e.Dash == DashPhase.Windup) { _texts.Spawn("!", head, ShoutColor, 56); BatWindups++; }
                        else if (e.Dash == DashPhase.Dash) AudioPlayer.Play(Sfx.Throw, 0.7f);
                        else if (e.Dash == DashPhase.Brake && !Juice.ReduceMotion) Particles.Burst(at - new Vector2(size * 0.45f, size * 0.4f), SpawnDust, 6, 160f);
                    }
                    if (e.Dash == DashPhase.Windup && !Juice.ReduceMotion) bob = Mathf.Sin(sim.Time * 70f) * 2.5f; // it quivers, coiled
                }
                _batPhase.TryGetValue(e.Id, out var bp);
                view.Show(in e, at, size, EnemyLook.StatusRim(in e, sim.Time), bob, status, lift, sim.Time, bp.start);
                view.SetMood(e.Charging, e.Enraged, sim.Time);
                // Charging boar kicks up dust behind it (GD 7.1: the charge must read).
                if (e.Charging && !Juice.ReduceMotion && (sim.TickCount + e.Id) % 9 == 0)
                    Particles.Burst(at + new Vector2(size * 0.35f, 0f), new Color32(0xB0, 0x92, 0x6A, 0xFF), 3, 120f);
            }
            _release.Clear();
            foreach (var kv in _byId) if (kv.Value.Stamp != _stamp) _release.Add(kv.Key);
            foreach (var id in _release)
            {
                var v = _byId[id];
                _byId.Remove(id);
                _batPhase.Remove(id);
                if (v.Killed && v.DieHere()) _dying.Add(v); // back to the pool when its pop ends
                else { v.Hide(); _free.Push(v); }
            }
            VisibleEnemyCount = visible;
            SyncLaneWarnings(sim);

            _bossBarBg.gameObject.SetActive(bossSlot >= 0);
            AudioPlayer.SetBossDrums(bossSlot >= 0); // M7 D3: drums while the king is on the field
            if (bossSlot >= 0)
            {
                ref readonly var boss = ref sim.Enemy(bossSlot);
                UiFactory.Place(_bossBarFill, 0, 0, _rect.width * 0.6f * Mathf.Clamp01((float)boss.Hp / boss.MaxHp), 34f);
            }

            SyncDoggo(sim);
            SortActors();
            SyncTraps(sim);
            SyncProjectiles(sim);
        }

        /// <summary>
        /// Demo draw order: actors further back (smaller feet y) first, so nearer ones cover them. Stable insertion
        /// sort over reused arrays; siblings only move when the order changes.
        /// </summary>
        void SortActors()
        {
            int n = 0;
            _sortT[n] = _doggo.rectTransform;
            _sortY[n++] = -_doggo.rectTransform.anchoredPosition.y;
            foreach (var v in _byId.Values)
            {
                if (n >= _sortT.Length) break;
                _sortT[n] = v.Rect;
                _sortY[n++] = SortKey(v);
            }
            for (int i = 1; i < n; i++)
            {
                var t = _sortT[i];
                float y = _sortY[i];
                int j = i - 1;
                while (j >= 0 && _sortY[j] > y) { _sortT[j + 1] = _sortT[j]; _sortY[j + 1] = _sortY[j]; j--; }
                _sortT[j + 1] = t;
                _sortY[j + 1] = y;
            }
            for (int i = 0; i < n; i++)
                if (_sortT[i].GetSiblingIndex() != i + 1) _sortT[i].SetSiblingIndex(i + 1); // 0 = Doggo's shadow
        }

        /// <summary>Wind-up before the 0.625 s release, follow-through after, gentle breathing when idle.</summary>
        void SyncDoggo(CombatSim sim)
        {
            if (GameArt.HasKitDoggo) { SyncKitDoggo(sim); return; }
            int frame = 0;
            float sx = 1f, sy = 1f;
            if (sim.MotionActive)
            {
                if (sim.MotionTime < _c.ThrowRelease) { frame = 1; sx = 1.06f; sy = 0.92f; }
                else { frame = 2; sx = 0.96f; sy = 1.06f; }
            }
            else
            {
                float b = Mathf.Sin(Time.unscaledTime * 3f) * 0.015f;
                sy = 1f + b;
                sx = 1f - b;
            }
            if (Juice.ReduceMotion) { sx = sy = 1f; }
            if (frame != _doggoFrame) { _doggoFrame = frame; _doggo.sprite = ProceduralArt.Doggo(frame); }
            _doggo.rectTransform.localScale = new Vector3(sx, sy, 1f);
        }

        /// <summary>Kit animation: throw frames follow the sim's motion clock (release on frame 30), idle loops at 24 fps.</summary>
        void SyncKitDoggo(CombatSim sim)
        {
            Sprite s;
            if (sim.MotionActive)
            {
                s = KitArt.DoggoThrow(KitArt.ThrowFrame(sim.MotionTime, _c.ThrowRelease, _c.ThrowMotion));
                _idleClock = 0f;
            }
            else
            {
                _idleClock += Time.unscaledDeltaTime;
                s = KitArt.DoggoIdle(Juice.ReduceMotion ? 0 : KitArt.IdleFrame(_idleClock));
            }
            if (_doggo.sprite != s) _doggo.sprite = s;
        }

        void SyncTraps(CombatSim sim)
        {
            float trapSize = _map.TrapSize;
            for (int i = 0; i < _traps.Length && i < sim.TrapCapacity; i++)
            {
                ref readonly var t = ref sim.Trap(i);
                var img = _traps[i];
                if (img.gameObject.activeSelf != t.Active) img.gameObject.SetActive(t.Active);
                if (!t.Active) continue;
                var at = _map.ToLocal(t.Pos);
                UiFactory.Place((RectTransform)img.transform, at.x - trapSize / 2f, at.y - trapSize / 2f, trapSize, trapSize);
            }
        }

        void SyncProjectiles(CombatSim sim)
        {
            for (int i = 0; i < MaxProjectiles && i < sim.ProjectileCapacity; i++)
            {
                ref readonly var p = ref sim.Projectile(i);
                var img = _projectiles[i];
                if (!p.Active)
                {
                    if (img.gameObject.activeSelf)
                    {
                        img.gameObject.SetActive(false);
                        _ghostA[i].gameObject.SetActive(false);
                        _ghostB[i].gameObject.SetActive(false);
                    }
                    continue;
                }
                bool pellet = p.Kind == ProjectileKind.Pellet;
                float size = pellet ? _map.ProjectileSize(false) * 0.45f : _map.ProjectileSize(p.Kind == ProjectileKind.Boomerang);
                var at = _map.ToLocal(p.Pos);
                at.y -= p.Height * _map.Height;
                if (!img.gameObject.activeSelf)
                {
                    var sprite = pellet ? ProceduralArt.Particle : GameArt.Item(p.Hit.Def.Id, p.Hit.Level); // rank art in flight
                    var color = pellet ? (Color)new Color32(0x7A, 0x4A, 0x24, 0xFF) : Color.white;
                    img.sprite = sprite; img.color = color;
                    _ghostA[i].sprite = sprite;
                    _ghostB[i].sprite = sprite;
                    _ghostA[i].color = new Color(color.r, color.g, color.b, 0.35f);
                    _ghostB[i].color = new Color(color.r, color.g, color.b, 0.15f);
                    _prevA[i] = _prevB[i] = at;
                    img.gameObject.SetActive(true);
                    if (!pellet) { _ghostA[i].gameObject.SetActive(true); _ghostB[i].gameObject.SetActive(true); }
                }
                float spin = p.Kind == ProjectileKind.Pierce || p.Kind == ProjectileKind.Boomerang ? 900f : p.Kind == ProjectileKind.Tennis ? 360f : 120f;
                var rot = Quaternion.Euler(0, 0, -(sim.Time * spin + i * 47f));
                Place(img, at, size, rot);
                if (!pellet)
                {
                    Place(_ghostA[i], _prevA[i], size * 0.85f, rot);
                    Place(_ghostB[i], _prevB[i], size * 0.7f, rot);
                }
                _prevB[i] = _prevA[i];
                _prevA[i] = at;
            }
        }

        static void Place(Image img, Vector2 center, float size, Quaternion rot)
        {
            var rt = img.rectTransform;
            rt.anchoredPosition = new Vector2(center.x, -center.y);
            rt.sizeDelta = new Vector2(size, size);
            rt.localRotation = rot;
        }

        void Update()
        {
            if (_texts.Ceiling > 0f && !_banner.Showing) _texts.Ceiling = 0f; // the banner is gone: the sky is free again
            float dt = Time.unscaledDeltaTime;
            for (int i = _dying.Count - 1; i >= 0; i--)
                if (!_dying[i].Busy) { var v = _dying[i]; _dying.RemoveAt(i); v.Hide(); _free.Push(v); }
            if (_comboAge < ComboLife)
            {
                _comboAge += dt;
                if (_comboAge >= ComboLife) _combo.text = ""; else PlaceCombo();
            }
            if (_critFlashLeft > 0f)
            {
                _critFlashLeft = Mathf.Max(0f, _critFlashLeft - dt);
                _critFlash.color = new Color(_flashColor.r, _flashColor.g, _flashColor.b, _flashColor.a * _critFlashLeft / _critFlashTime);
                if (_critFlashLeft <= 0f) _critFlash.gameObject.SetActive(false);
            }
            if (_anyWarn)
            {
                float a = Juice.ReduceMotion ? 0.45f : 0.3f + 0.3f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 12f));
                for (int lane = 0; lane < Lanes; lane++)
                    if (_warned[lane]) _laneWarn[lane].color = new Color(1f, 0.15f, 0.1f, a);
            }
            if (_shakeLeft > 0f)
            {
                _shakeLeft -= dt;
                if (_shakeLeft <= 0f || Juice.ReduceMotion) { _shakeLeft = 0f; ShakeOffset = Vector2.zero; }
                else
                {
                    float k = 9f * _shakeLeft / _shakeDuration;
                    ShakeOffset = new Vector2(Mathf.Sin(Time.unscaledTime * 91f) * k, Mathf.Cos(Time.unscaledTime * 73f) * k);
                }
                Rect.anchoredPosition = _basePos + ShakeOffset;
            }
            if (_cheering)
            {
                _cheerAge += dt;
                float hop = Mathf.Abs(Mathf.Sin(_cheerAge * 4.5f)) * 30f;
                _doggo.rectTransform.anchoredPosition = _doggoBase + new Vector2(0f, hop);
            }
            if (_hurtLeft > 0f)
            {
                // M7 A9: Doggo flinches back and flashes red when something gets through.
                _hurtLeft = Mathf.Max(0f, _hurtLeft - dt);
                float k = _hurtLeft / HurtTime;
                _doggo.color = Color.Lerp(Color.white, HurtTint, k);
                float back = Juice.ReduceMotion ? 0f : -12f * k * Mathf.Abs(Mathf.Sin(k * Mathf.PI * 3f));
                _doggo.rectTransform.anchoredPosition = _doggoBase + new Vector2(back, 0f);
            }
            if (_vignetteLeft > 0f)
            {
                _vignetteLeft -= dt;
                _vignette.color = new Color(0.85f, 0.1f, 0.1f, Mathf.Clamp01(_vignetteLeft / 0.35f) * 0.22f);
            }
        }
    }
}
