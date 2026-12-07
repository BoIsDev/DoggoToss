using System.Collections.Generic;
using DoggoToss.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Presentation
{
    /// <summary>Rough battle field: Doggo, enemies, projectiles and floating numbers. Reads the sim, never writes it.</summary>
    public sealed class BattleView : MonoBehaviour
    {
        const float EnemySize = 0.095f;
        const float ProjectileSize = 0.055f;
        const float DoggoSize = 0.16f;

        FieldMapper _map;
        CombatDef _c;
        Image _doggo;
        Image _doggoShadow;
        Image _ground;
        readonly List<EnemyView> _enemyViews = new List<EnemyView>();
        Image[] _projectiles;
        Image[] _traps;
        FloatingTextPool _texts;
        RectTransform _enemyLayer;
        Rect _rect;

        public RectTransform Rect => (RectTransform)transform;
        public int VisibleEnemyCount { get; private set; }

        public static BattleView Create(Transform parent)
        {
            var rt = UiFactory.Rect("Battle", parent);
            var v = rt.gameObject.AddComponent<BattleView>();
            v._ground = UiFactory.Image("Ground", rt, new Color32(0xE9, 0xF2, 0xD8, 0xFF));
            v._enemyLayer = UiFactory.Rect("Enemies", rt);
            UiFactory.Stretch(v._enemyLayer);
            v._enemyLayer.pivot = new Vector2(0f, 1f);
            v._doggoShadow = UiFactory.Image("DoggoShadow", rt, Color.white);
            v._doggoShadow.sprite = ProceduralArt.Shadow;
            v._doggo = UiFactory.Image("Doggo", rt, Color.white);
            v._doggo.sprite = ProceduralArt.Doggo(0);
            v._projectiles = new Image[64];
            for (int i = 0; i < v._projectiles.Length; i++)
            {
                v._projectiles[i] = UiFactory.Image($"P{i}", rt, Color.white);
                v._projectiles[i].preserveAspect = true; // toy icons carry their own dark outline
                v._projectiles[i].gameObject.SetActive(false);
            }
            v._traps = new Image[32];
            for (int i = 0; i < v._traps.Length; i++)
            {
                v._traps[i] = UiFactory.Image($"Trap{i}", rt, Color.white);
                v._traps[i].sprite = ProceduralArt.Item("banana-peel");
                v._traps[i].preserveAspect = true;
                v._traps[i].gameObject.SetActive(false);
                v._traps[i].transform.SetSiblingIndex(1); // on the ground, under enemies
            }
            v._texts = FloatingTextPool.Create(rt);
            rt.gameObject.SetActive(false);
            return v;
        }

        public void Layout(float x, float y, float w, float h)
        {
            UiFactory.Place(Rect, x, y, w, h);
            _rect = new Rect(0, 0, w, h);
            if (_c != null) _map = new FieldMapper(_c, _rect);
        }

        public void Begin(CombatSim sim)
        {
            _c = sim.Combat;
            _map = new FieldMapper(_c, _rect);
            foreach (var e in _enemyViews) e.Hide();
            _texts.Clear();
            gameObject.SetActive(true);

            var top = _map.ToLocal(new Vec2(_c.FieldMinX, _c.FieldMinY));
            var bottom = _map.ToLocal(new Vec2(_c.FieldMaxX, _c.FieldMaxY));
            UiFactory.Place((RectTransform)_ground.transform, top.x, top.y, bottom.x - top.x, bottom.y - top.y);
            float d = DoggoSize * _map.Scale;
            var dp = _map.ToLocal(_c.DoggoPos);
            UiFactory.Place((RectTransform)_doggo.transform, dp.x - d / 2f, dp.y - d * 0.62f, d, d);
            UiFactory.Place((RectTransform)_doggoShadow.transform, dp.x - d * 0.4f, dp.y + d * 0.28f, d * 0.8f, d * 0.22f);
            Sync(sim);
        }

        public void End()
        {
            gameObject.SetActive(false);
        }

        /// <summary>Turns this tick's events into floating feedback. Call after every sim tick.</summary>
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
                    case CombatEventType.Kill:
                        AudioPlayer.Play(Sfx.Death);
                        break;
                    case CombatEventType.Hit:
                        AudioPlayer.Play(e.Crit ? Sfx.Crit : Sfx.Hit);
                        // Above the head so the number never covers the HP bar (GD 9.1).
                        _texts.ShowHit(e.EnemyId, e.Amount, e.Crit, at - new Vector2(0f, EnemySize * _map.Scale * 0.9f));
                        break;
                    case CombatEventType.Dodge:
                        AudioPlayer.Play(Sfx.Dodge);
                        _texts.Spawn("DODGE", at, new Color32(0x55, 0x55, 0x99, 0xFF), 30);
                        break;
                    case CombatEventType.Heal:
                        _texts.Spawn("+" + e.Amount, at, new Color32(0x2E, 0xA0, 0x4F, 0xFF), 34);
                        break;
                    case CombatEventType.Overflow:
                        // Spec M3a 2.7: never fail silently — something (enemy/projectile/trap) was dropped.
                        Debug.LogError($"[Doggo Toss] Combat pool overflow at t={sim.Time:0.00}s in wave {sim.Wave.Number}: an enemy, projectile or trap was dropped.");
                        break;
                    case CombatEventType.Leak:
                        AudioPlayer.Play(Sfx.Leak);
                        _texts.Spawn("-" + e.Amount, _map.ToLocal(_c.DoggoPos), new Color32(0xD0, 0x30, 0x30, 0xFF), 40);
                        var leaker = sim.Balance.Enemy(e.Code);
                        bool rewardLeft = sim.Wave.Number <= sim.Balance.Economy.WaveRewards.Count;
                        if ((leaker.Skills & EnemySkill.StealsReward) != 0 && rewardLeft)
                            _texts.Spawn($"-{_c.RaccoonPenalty} coins", _map.ToLocal(_c.DoggoPos) + new Vector2(0f, 50f), new Color32(0x8A, 0x60, 0x10, 0xFF), 30);
                        break;
                }
            }
        }

        /// <summary>Moves enemies and projectiles to the sim's current state. Call once per frame.</summary>
        public void Sync(CombatSim sim)
        {
            int used = 0;
            for (int slot = 0; slot < sim.EnemyCapacity; slot++)
            {
                ref readonly var e = ref sim.Enemy(slot);
                if (!e.Alive) continue;
                if (used == _enemyViews.Count) _enemyViews.Add(EnemyView.Create(_enemyLayer));
                var pos = sim.EnemyPos(slot);
                var at = _map.ToLocal(pos);
                if (e.Def.Flying) at.y -= 0.03f * _map.Scale; // bats fly a little above their lane
                if (e.Jumping)
                {
                    float u = Mathf.Clamp01((sim.Time - e.JumpStart) / _c.FishJumpDuration);
                    at.y -= 4f * 0.05f * u * (1f - u) * _map.Scale;
                }
                float size = EnemySize * _map.Scale * _map.DepthScale(pos.Y) * EnemyLook.SizeFactor(e.Def);
                _enemyViews[used++].Show(in e, at, size, EnemyLook.StatusRim(in e, sim.Time));
            }
            for (int i = used; i < _enemyViews.Count; i++) if (_enemyViews[i].EnemyId >= 0) _enemyViews[i].Hide();
            VisibleEnemyCount = used;

            float trapSize = 2.2f * _c.TrapRadius * _map.Scale;
            for (int i = 0; i < _traps.Length; i++)
            {
                ref readonly var t = ref sim.Trap(i);
                var img = _traps[i];
                if (img.gameObject.activeSelf != t.Active) img.gameObject.SetActive(t.Active);
                if (!t.Active) continue;
                var at = _map.ToLocal(t.Pos);
                UiFactory.Place((RectTransform)img.transform, at.x - trapSize / 2f, at.y - trapSize / 2f, trapSize, trapSize);
            }

            for (int i = 0; i < _projectiles.Length; i++)
            {
                ref readonly var p = ref sim.Projectile(i);
                float size = ProjectileSize * _map.Scale * (p.Kind == ProjectileKind.Pellet ? 0.55f : 1f);
                var img = _projectiles[i];
                if (!p.Active) { if (img.gameObject.activeSelf) img.gameObject.SetActive(false); continue; }
                if (!img.gameObject.activeSelf)
                {
                    img.gameObject.SetActive(true);
                    bool pellet = p.Kind == ProjectileKind.Pellet;
                    img.sprite = pellet ? ProceduralArt.Particle : ProceduralArt.Item(p.Hit.Def.Id);
                    img.color = pellet ? new Color32(0x7A, 0x4A, 0x24, 0xFF) : Color.white;
                }
                var at = _map.ToLocal(p.Pos);
                at.y -= p.Height * _map.Scale;
                UiFactory.Place((RectTransform)img.transform, at.x - size / 2f, at.y - size / 2f, size, size);
            }
        }
    }
}
