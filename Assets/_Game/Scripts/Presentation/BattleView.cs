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
        const float EnemySize = 0.095f;
        const float ProjectileSize = 0.055f;
        const float DoggoSize = 0.16f;
        const int MaxProjectiles = 64;

        FieldMapper _map;
        CombatDef _c;
        Image _ground, _doggo, _doggoShadow, _vignette, _bossBarBg;
        RectTransform _bossBarFill;
        Text _banner, _bossName;
        RectTransform _enemyLayer;
        Image[] _projectiles, _ghostA, _ghostB, _traps;
        readonly Vector2[] _prevA = new Vector2[MaxProjectiles], _prevB = new Vector2[MaxProjectiles];
        readonly Dictionary<int, EnemyView> _byId = new Dictionary<int, EnemyView>();
        readonly Stack<EnemyView> _free = new Stack<EnemyView>();
        readonly List<int> _release = new List<int>();
        int _stamp;
        FloatingTextPool _texts;
        Rect _rect;
        Vector2 _basePos;
        float _shakeLeft, _shakeDuration, _vignetteLeft, _bannerLeft;
        int _doggoFrame = -1;
        float _idleClock;
        // Kit Doggo frames are 192x224 with the feet at 55.6% / 4.6% (kit hero-animation pivot).
        static readonly Vector2 KitDoggoPivot = new Vector2(0.556f, 0.046f);
        const float KitDoggoAspect = 192f / 224f, KitDoggoHeight = 0.26f;

        public Sprite DoggoSprite => _doggo.sprite;
        public Sprite GroundSprite => _ground.sprite;

        public RectTransform Rect => (RectTransform)transform;
        public int VisibleEnemyCount { get; private set; }
        public ParticleBurst Particles { get; private set; }
        public Vector2 ShakeOffset { get; private set; }

        public static BattleView Create(Transform parent)
        {
            KitArt.PrewarmEnemies(); // first gorilla at 4x must not stall on a texture load
            var rt = UiFactory.Rect("Battle", parent);
            var v = rt.gameObject.AddComponent<BattleView>();
            v._ground = UiFactory.Image("Ground", rt, new Color32(0xE4, 0xF0, 0xCF, 0xFF));
            if (KitArt.Ground != null)
            {
                v._ground.sprite = KitArt.Ground;
                v._ground.type = Image.Type.Tiled;
                v._ground.pixelsPerUnitMultiplier = 1.6f; // ~320 px grass tiles
                v._ground.color = Color.white;
            }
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
            v._doggoShadow = UiFactory.Image("DoggoShadow", rt, Color.white);
            v._doggoShadow.sprite = ProceduralArt.Shadow;
            v._doggo = UiFactory.Image("Doggo", rt, Color.white);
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
            v.Particles = ParticleBurst.Create(rt);
            v._texts = FloatingTextPool.Create(rt);
            v._vignette = UiFactory.Image("Vignette", rt, new Color(0.85f, 0.1f, 0.1f, 0f));
            UiFactory.Stretch(v._vignette.rectTransform);
            v._bossBarBg = UiFactory.Image("BossBar", rt, new Color(0f, 0f, 0f, 0.45f));
            v._bossBarFill = (RectTransform)UiFactory.Image("Fill", v._bossBarBg.transform, new Color32(0xE0, 0x40, 0x40, 0xFF)).transform;
            v._bossName = UiFactory.Text("BossName", v._bossBarBg.transform, "Gorilla King", 26, TextAnchor.MiddleCenter, Color.white);
            UiFactory.Stretch((RectTransform)v._bossName.transform);
            v._bossBarBg.gameObject.SetActive(false);
            v._banner = UiFactory.Text("Banner", rt, "", 72, TextAnchor.MiddleCenter, ItemPalette.Ink);
            var outline = v._banner.gameObject.AddComponent<Outline>();
            outline.effectColor = Color.white;
            outline.effectDistance = new Vector2(3f, -3f);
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
            foreach (var v in _byId.Values) { v.Hide(); _free.Push(v); }
            _byId.Clear();
            _texts.Clear();
            Particles.Clear();
            _bossBarBg.gameObject.SetActive(false);
            gameObject.SetActive(true);
            PlaceStatic();
            ShowBanner($"Wave {sim.Wave.Number}", 1.1f);
            Sync(sim);
        }

        void PlaceStatic()
        {
            _map = new FieldMapper(_c, _rect);
            var top = _map.ToLocal(new Vec2(_c.FieldMinX, _c.FieldMinY));
            var bottom = _map.ToLocal(new Vec2(_c.FieldMaxX, _c.FieldMaxY));
            UiFactory.Place((RectTransform)_ground.transform, top.x, top.y, bottom.x - top.x, bottom.y - top.y);
            float d = DoggoSize * _map.Scale;
            var dp = _map.ToLocal(_c.DoggoPos);
            UiFactory.Place((RectTransform)_doggoShadow.transform, dp.x - d * 0.4f, dp.y + d * 0.28f, d * 0.8f, d * 0.22f);
            _doggo.rectTransform.anchoredPosition = new Vector2(dp.x, -(dp.y + d * 0.38f));
            if (GameArt.HasKitDoggo)
            {
                float kh = KitDoggoHeight * _map.Scale;
                _doggo.rectTransform.sizeDelta = new Vector2(kh * KitDoggoAspect, kh);
            }
            else _doggo.rectTransform.sizeDelta = new Vector2(d, d);
            UiFactory.Place((RectTransform)_bossBarBg.transform, _rect.width * 0.2f, 12f, _rect.width * 0.6f, 34f);
            UiFactory.Place((RectTransform)_banner.transform, 0f, _rect.height * 0.3f, _rect.width, 120f);
        }

        public void End()
        {
            ShakeOffset = Vector2.zero;
            Rect.anchoredPosition = _basePos;
            gameObject.SetActive(false);
        }

        public void ShowBanner(string text, float seconds)
        {
            _banner.text = text;
            _bannerLeft = seconds;
        }

        /// <summary>Small screen shake (prompt §10: very light, off with Reduce Motion).</summary>
        public void Shake(float seconds)
        {
            if (Juice.ReduceMotion) return;
            _shakeLeft = _shakeDuration = seconds;
        }

        /// <summary>Turns this tick's events into feedback. Call after every sim tick.</summary>
        public void Consume(CombatSim sim)
        {
            if (!gameObject.activeSelf) return;
            for (int i = 0; i < sim.EventCount; i++)
            {
                ref readonly var e = ref sim.Event(i);
                var at = _map.ToLocal(e.Pos);
                switch (e.Type)
                {
                    case CombatEventType.Throw:
                        AudioPlayer.Play(Sfx.Throw);
                        break;
                    case CombatEventType.Hit:
                        AudioPlayer.Play(e.Crit ? Sfx.Crit : Sfx.Hit);
                        if (_byId.TryGetValue(e.EnemyId, out var hit)) hit.Flash();
                        _texts.ShowHit(e.EnemyId, e.Amount, e.Crit, at - new Vector2(0f, EnemySize * _map.Scale * 0.9f));
                        break;
                    case CombatEventType.Dodge:
                        AudioPlayer.Play(Sfx.Dodge);
                        _texts.Spawn("DODGE", at, new Color32(0x55, 0x55, 0x99, 0xFF), 30);
                        break;
                    case CombatEventType.Kill:
                        AudioPlayer.Play(Sfx.Death);
                        Particles.Burst(at, EnemyLook.ColorFor(e.Code), e.Code == 'P' ? 14 : 8);
                        break;
                    case CombatEventType.Heal:
                        _texts.Spawn("+" + e.Amount, at, new Color32(0x2E, 0xA0, 0x4F, 0xFF), 34);
                        break;
                    case CombatEventType.Overflow:
                        // Spec M3a 2.7: never fail silently — something (enemy/projectile/trap) was dropped.
                        Debug.LogError($"[Doggo Toss] Combat pool overflow at t={sim.Time:0.00}s in wave {sim.Wave.Number}: an enemy, projectile or trap was dropped.");
                        break;
                    case CombatEventType.Spawn:
                        if (e.Code == 'K') ShowBanner("Gorilla King!", 1.4f);
                        break;
                    case CombatEventType.Leak:
                        AudioPlayer.Play(Sfx.Leak);
                        var doggo = _map.ToLocal(_c.DoggoPos);
                        _texts.Spawn("-" + e.Amount, doggo, new Color32(0xD0, 0x30, 0x30, 0xFF), 40);
                        var leaker = sim.Balance.Enemy(e.Code);
                        bool rewardLeft = sim.Wave.Number <= sim.Balance.Economy.WaveRewards.Count;
                        if ((leaker.Skills & EnemySkill.StealsReward) != 0 && rewardLeft)
                            _texts.Spawn($"-{_c.RaccoonPenalty} coins", doggo + new Vector2(0f, 50f), new Color32(0x8A, 0x60, 0x10, 0xFF), 30);
                        Shake(0.15f);
                        _vignetteLeft = 0.35f;
                        break;
                }
            }
        }

        /// <summary>Moves enemies, toys, traps and Doggo to the sim's current state. Call once per frame.</summary>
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
                    view = _free.Count > 0 ? _free.Pop() : EnemyView.Create(_enemyLayer);
                    _byId[e.Id] = view;
                }
                view.Stamp = _stamp;
                visible++;
                if ((e.Def.Skills & EnemySkill.Boss) != 0) bossSlot = slot;
                var pos = sim.EnemyPos(slot);
                var at = _map.ToLocal(pos);
                if (e.Def.Flying) at.y -= 0.03f * _map.Scale;
                if (e.Jumping)
                {
                    float u = Mathf.Clamp01((sim.Time - e.JumpStart) / _c.FishJumpDuration);
                    at.y -= 4f * 0.05f * u * (1f - u) * _map.Scale;
                }
                float size = EnemySize * _map.Scale * _map.DepthScale(pos.Y) * EnemyLook.SizeFactor(e.Def);
                view.Show(in e, at, size, EnemyLook.StatusRim(in e, sim.Time));
            }
            _release.Clear();
            foreach (var kv in _byId) if (kv.Value.Stamp != _stamp) _release.Add(kv.Key);
            foreach (var id in _release) { var v = _byId[id]; v.Hide(); _free.Push(v); _byId.Remove(id); }
            VisibleEnemyCount = visible;

            _bossBarBg.gameObject.SetActive(bossSlot >= 0);
            if (bossSlot >= 0)
            {
                ref readonly var boss = ref sim.Enemy(bossSlot);
                UiFactory.Place(_bossBarFill, 0, 0, _rect.width * 0.6f * Mathf.Clamp01((float)boss.Hp / boss.MaxHp), 34f);
            }

            SyncDoggo(sim);
            SyncTraps(sim);
            SyncProjectiles(sim);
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
            float trapSize = 2.2f * _c.TrapRadius * _map.Scale;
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
                float size = ProjectileSize * _map.Scale * (pellet ? 0.45f : 1f);
                var at = _map.ToLocal(p.Pos);
                at.y -= p.Height * _map.Scale;
                if (!img.gameObject.activeSelf)
                {
                    var sprite = pellet ? ProceduralArt.Particle : GameArt.Item(p.Hit.Def.Id, 1);
                    var color = pellet ? (Color)new Color32(0x7A, 0x4A, 0x24, 0xFF) : Color.white;
                    foreach (var g in new[] { img, _ghostA[i], _ghostB[i] }) { g.sprite = sprite; g.color = color; }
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
            float dt = Time.unscaledDeltaTime;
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
            if (_vignetteLeft > 0f)
            {
                _vignetteLeft -= dt;
                _vignette.color = new Color(0.85f, 0.1f, 0.1f, Mathf.Clamp01(_vignetteLeft / 0.35f) * 0.22f);
            }
            if (_bannerLeft > 0f)
            {
                _bannerLeft -= dt;
                var c = _banner.color;
                c.a = Mathf.Clamp01(_bannerLeft / 0.3f);
                _banner.color = c;
                float pop = Juice.ReduceMotion ? 1f : 1f + 0.15f * Ease.Punch(Mathf.Clamp01(1f - _bannerLeft));
                _banner.rectTransform.localScale = new Vector3(pop, pop, 1f);
                if (_bannerLeft <= 0f) _banner.text = "";
            }
        }
    }
}
