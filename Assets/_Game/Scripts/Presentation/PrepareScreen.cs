using UnityEngine.UI;
using System.Collections.Generic;
using System.Linq;
using DoggoToss.Core;
using UnityEngine;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// Rough Prepare screen: HUD, backpack, stash, Supplies. Reads RunState, never writes it — every change
    /// goes through InventoryService, and the view re-syncs on Changed.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class PrepareScreen : MonoBehaviour
    {
        public InventoryService Service { get; private set; }
        public RunState Run { get; private set; }
        public BackpackView Backpack { get; private set; }
        public StashView StashRow { get; private set; }
        public SuppliesZone Supplies { get; private set; }
        public RectTransform ItemLayer { get; private set; }
        public RectTransform LabelLayer { get; private set; }
        public IReadOnlyDictionary<int, Buffs> CurrentBuffs { get; private set; } = new Dictionary<int, Buffs>();
        public ItemDetailPanel Detail { get; private set; }
        public HudView Hud => _hud;
        public PrepareLayout Layout { get; private set; }
        /// <summary>True outside Prepare: no dragging or tapping items.</summary>
        public bool Locked { get; set; }
        /// <summary>Raised after every relayout so other views (battle, buttons) can follow.</summary>
        public event System.Action LaidOut;
        DebugPanel _debug;
        bool _chromeVisible = true;
        /// <summary>Dev builds: debug panel opened from the HUD DEV button (closed by default, M3b).</summary>
        public bool DebugOpen { get; private set; }

        public void ToggleDebug()
        {
            DebugOpen = !DebugOpen;
            _debug.gameObject.SetActive(_chromeVisible && DebugOpen && Debug.isDebugBuild);
            if (DebugOpen) _debug.transform.SetAsLastSibling();
        }

        readonly Dictionary<int, ItemView> _views = new Dictionary<int, ItemView>();
        readonly Dictionary<int, Vector2> _snapshot = new Dictionary<int, Vector2>();
        Vector2 _backpackSnapshot;
        Tweener _tweener;
        readonly Dictionary<int, int> _levels = new Dictionary<int, int>();
        readonly List<ItemView> _popped = new List<ItemView>();
        readonly List<ItemView> _squashed = new List<ItemView>();
        bool _fresh = true; // first fill after Bind: views appear without popping

        int _flyCard = -1;
        Vector3 _flyFrom;
        float _levelUpAge = LevelUpLife;
        Vector2 _levelUpAt;
        const float LevelUpLife = 1.0f;

        /// <summary>M7 E2: "Lv N!" over a freshly merged toy (created on the first merge).</summary>
        public Text LevelUpText { get; private set; }

        /// <summary>M7 E1: the shop card whose detail is open; a toy bought from it flies from there into the stash.</summary>
        public void FlyFrom(int card, Vector3 world) { _flyCard = card; _flyFrom = world; } // card -1 clears

        /// <summary>Merge sparkles on the item layer.</summary>
        public ParticleBurst Particles { get; private set; }

        /// <summary>Stage tween runner (null in bare EditMode setups).</summary>
        public Tweener Tweens => _tweener != null ? _tweener : (_tweener = GetComponent<Tweener>());
        HudView _hud;
        Vector2 _laidOutSize;

        public RectTransform Stage => (RectTransform)transform;

        public void Bind(InventoryService service, RunState run)
        {
            // A new run replaces every item view: end any drag first so it cannot hold a stale uid.
            GetComponent<DragController>()?.Cancel();
            if (Service != null) Service.Changed -= Refresh;
            Service = service;
            Run = run;
            if (_hud == null) Build();
            Service.Changed += Refresh;
            Detail.Hide();
            foreach (var v in _views.Values) Destroy(v.gameObject);
            _views.Clear();
            _levels.Clear();
            _fresh = true;
            Relayout();
        }

        void Build()
        {
            _hud = HudView.Create(Stage);
            Backpack = BackpackView.Create(Stage);
            StashRow = StashView.Create(Stage);
            Supplies = SuppliesZone.Create(Stage);
            ItemLayer = UiFactory.Rect("Items", Stage);
            UiFactory.Stretch(ItemLayer);
            ItemLayer.pivot = new Vector2(0f, 1f);
            // Panel names sit above the items: a top-row item or a merge pop never covers "BACKPACK".
            LabelLayer = UiFactory.Rect("PanelLabels", Stage);
            UiFactory.Stretch(LabelLayer);
            foreach (var p in new[] { Backpack.Plaque, StashRow.Plaque, Supplies.Plaque }) p.Lift(LabelLayer);
            _debug = DebugPanel.Create(Stage, this);
            _debug.gameObject.SetActive(false);
            _hud.DevClicked = ToggleDebug;
            Detail = ItemDetailPanel.Create(Stage, this);
        }

        void OnRectTransformDimensionsChange()
        {
            if (Service != null && Stage.rect.size != _laidOutSize) Relayout();
        }

        public void Relayout()
        {
            if (Tweens != null) Tweens.CompleteAll();
            var size = Stage.rect.size;
            _laidOutSize = size;
            float w = size.x, m = LayoutMath.Margin;
            var l = LayoutMath.Compute(w, size.y, Debug.isDebugBuild);

            _hud.Layout(w);
            Backpack.Layout(l.BagX, _chromeVisible ? l.BagY : l.BattleBagY, l.Cell);
            StashRow.Layout(l.StashX, l.StashY, l.StashCell);
            Supplies.Layout(l.SuppliesX, l.SuppliesY, l.SuppliesW, l.SuppliesH);
            _debug.Layout(m, l.DebugY, w - 2 * m);
            // The item / shop-card detail sits right on top of the bag's stats row, as tall as its text (ItemDetailPanel.Fit).
            Detail.Layout(m, l.DetailY, w - 2 * m, l.DetailHeight);
            Layout = l;
            Refresh();
            LaidOut?.Invoke();
        }

        public void Refresh()
        {
            if (Run == null) return;
            // Placing is authoritative: a tween still running would later drag a view off its new spot.
            if (Tweens != null) Tweens.CompleteAll();
            CurrentBuffs = AdjacencyResolver.Resolve(Run.Bag);
            var live = new HashSet<int>(Run.Bag.Items.Concat(Run.Stash.Items).Select(i => i.Uid));

            foreach (var uid in _views.Keys.Where(u => !live.Contains(u)).ToList())
            {
                Destroy(_views[uid].gameObject);
                _views.Remove(uid);
                _levels.Remove(uid);
            }

            _popped.Clear();
            _squashed.Clear();
            foreach (var item in Run.Bag.Items) PlaceInBag(ViewFor(item), item);
            for (int slot = 0; slot < Stash.Capacity; slot++)
            {
                var item = Run.Stash.Get(slot);
                if (item == null) continue;
                var view = ViewFor(item);
                view.gameObject.SetActive(_chromeVisible);
                if (_chromeVisible) PlaceInStash(view, item, slot);
            }
            _hud.Render(Run);
            if (Detail.ShownUid >= 0) Detail.Show(Detail.ShownUid);
            _fresh = false;
            PlayChangeJuice();
        }

        /// <summary>New items (bought / added) pop in; a merged item squashes and sparkles (prompt §10).</summary>
        void PlayChangeJuice()
        {
            var t = Tweens;
            if (t == null) return;
            bool bought = _flyCard >= 0; // set by ShopView only around its Buy call
            foreach (var v in _popped)
            {
                if (!v.gameObject.activeSelf) continue;
                if (bought && !Juice.ReduceMotion && Run.Stash.Items.Any(i => i.Uid == v.Uid))
                {
                    // Bought: it leaves the card and lands in its stash slot.
                    var rest = v.Rect.anchoredPosition;
                    v.Rect.position += _flyFrom - v.Rect.TransformPoint(v.Rect.rect.center);
                    t.Move(v.Rect, rest, 0.35f, Ease.OutCubic);
                    bought = false;
                    continue;
                }
                float scale = v.Rect.localScale.x;
                t.Scale(v.Rect, scale * 0.5f, scale, 0.25f, Ease.OutBack, centered: true);
            }
            foreach (var v in _squashed)
            {
                float rest = v.Rect.localScale.x;
                t.Scale(v.Rect, rest * 1.25f, rest, 0.3f, Ease.OutBack, centered: true);
                if (Particles == null) Particles = ParticleBurst.Create(ItemLayer, 32);
                Particles.transform.SetAsLastSibling();
                var r = v.Rect.rect;
                var center = new Vector2(v.Rect.anchoredPosition.x + r.width * rest / 2f, -v.Rect.anchoredPosition.y + r.height * rest / 2f);
                Particles.Burst(center, ItemPalette.Merge, 8 + 5 * v.Item.Level, 260f + 50f * v.Item.Level); // M57: a higher level bursts bigger
                ShowLevelUp(v, center);
            }
        }

        static readonly Color DropDust = new Color32(0xE8, 0xCF, 0xA0, 0xFF);

        /// <summary>M57: a piece set down in the bag puffs a little dust. Call once it is at its home position.</summary>
        public void PuffUnder(ItemView v)
        {
            if (Juice.ReduceMotion) return;
            var at = HomeCenter(v);
            if (Particles == null) Particles = ParticleBurst.Create(ItemLayer, 32);
            Particles.transform.SetAsLastSibling();
            Particles.Burst(at, DropDust, 8, 240f);
        }

        Vector2 HomeCenter(ItemView v)
        {
            Run.Bag.TryGetAnchor(v.Uid, out var anchor);
            var r = LayoutMath.ItemRect(v.Item.Def.Footprint, anchor, Backpack.Cell, LayoutMath.Spacing);
            return TopLeftInStage(Backpack.Rect) + new Vector2(r.x + r.width / 2f, r.y + r.height / 2f);
        }

        void ShowLevelUp(ItemView v, Vector2 center)
        {
            if (LevelUpText == null)
            {
                LevelUpText = UiFactory.Text("LevelUp", LabelLayer, // M58: over the panel names, or a top-row merge hid it behind BACKPACK
                    "", 42, TextAnchor.MiddleCenter, new Color32(0xFF, 0xE0, 0x4A, 0xFF));
                LevelUpText.fontStyle = FontStyle.Bold;
                LevelUpText.horizontalOverflow = HorizontalWrapMode.Overflow;
                LevelUpText.raycastTarget = false;
                LevelUpText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                var o = LevelUpText.gameObject.AddComponent<Outline>();
                o.effectColor = new Color32(0x5A, 0x2E, 0x0C, 0xFF);
                o.effectDistance = new Vector2(3f, -3f);
            }
            LevelUpText.text = "Lv " + v.Item.Level + "!";
            LevelUpText.transform.SetAsLastSibling();
            LevelUpText.gameObject.SetActive(true);
            _levelUpAt = center - new Vector2(0f, v.Rect.rect.height * 0.35f);
            _levelUpAge = 0f;
            PlaceLevelUp();
        }

        /// <summary>A merge's "Lv N!" is still up.</summary>
        public bool LevelUpShowing => LevelUpText != null && _levelUpAge < LevelUpLife;

        public static float LevelUpScale(float age)
        {
            float u = age / LevelUpPop;
            return u >= 1f ? 1f : Mathf.LerpUnclamped(0f, 1f, OutBackStrong(u));
        }
        const float LevelUpPop = 0.25f;
        static float OutBackStrong(float t) { const float c1 = 2.5f, c3 = c1 + 1f; float u = Mathf.Clamp01(t) - 1f; return 1f + c3 * u * u * u + c1 * u * u; }

        void PlaceLevelUp()
        {
            float k = _levelUpAge / LevelUpLife;
            UiFactory.Place(LevelUpText.rectTransform, _levelUpAt.x, _levelUpAt.y - (Juice.ReduceMotion ? 0f : 80f * Ease.OutCubic(Mathf.Max(0f, (_levelUpAge - LevelUpPop) / (LevelUpLife - LevelUpPop)))), 300, 64);
            var c = LevelUpText.color; c.a = k < 0.6f ? 1f : 1f - (k - 0.6f) / 0.4f; LevelUpText.color = c;
            // M55 (user's pick "Nhãn LV bay lên"): the label springs out of the merged toy (0 → overshoot → 1), then floats up and fades.
            float s = Juice.ReduceMotion ? 1f : LevelUpScale(_levelUpAge);
            LevelUpText.rectTransform.localScale = new Vector3(s, s, 1f);
        }

        void Update()
        {
            if (LevelUpText == null || _levelUpAge >= LevelUpLife) return;
            _levelUpAge += Time.unscaledDeltaTime;
            if (_levelUpAge >= LevelUpLife) { LevelUpText.gameObject.SetActive(false); return; }
            PlaceLevelUp();
        }

        /// <summary>Prepare-only parts (stash, Supplies, detail, debug) are hidden during battle and results.</summary>
        public void SetChromeVisible(bool visible)
        {
            bool moved = _chromeVisible != visible;
            _chromeVisible = visible;
            StashRow.gameObject.SetActive(visible);
            Supplies.gameObject.SetActive(visible);
            _debug.gameObject.SetActive(visible && DebugOpen && Debug.isDebugBuild);
            if (!visible) Detail.Hide();
            if (moved && Service != null) Relayout(); // backpack moves between Prepare and Battle positions
            else Refresh();
        }

        /// <summary>Remembers where the backpack and visible items are, before a phase change moves them.</summary>
        public void SnapshotPositions()
        {
            _snapshot.Clear();
            foreach (var kv in _views)
                if (kv.Value.gameObject.activeSelf) _snapshot[kv.Key] = kv.Value.Rect.anchoredPosition;
            _backpackSnapshot = Backpack.Rect.anchoredPosition;
        }

        /// <summary>
        /// GD 2 slide: the backpack and its items glide from the snapshot to their new layout; parts that just
        /// appeared (stash, Supplies, stash items) rise from <paramref name="riseFrom"/> px below.
        /// </summary>
        public void SlideFromSnapshot(float seconds, float riseFrom)
        {
            SlideFrom(Backpack.Rect, _backpackSnapshot, seconds);
            var below = new Vector2(0f, -riseFrom);
            foreach (var kv in _views)
            {
                if (!kv.Value.gameObject.activeSelf) continue;
                var rt = kv.Value.Rect;
                SlideFrom(rt, _snapshot.TryGetValue(kv.Key, out var p) ? p : rt.anchoredPosition + below, seconds);
            }
            if (_chromeVisible)
            {
                SlideFrom(StashRow.Rect, StashRow.Rect.anchoredPosition + below, seconds);
                var supplies = (RectTransform)Supplies.transform;
                SlideFrom(supplies, supplies.anchoredPosition + below, seconds);
            }
        }

        /// <summary>Moves rt to <paramref name="from"/> and tweens it back to where the layout put it.</summary>
        public void SlideFrom(RectTransform rt, Vector2 from, float seconds) => SlideFrom(rt, from, seconds, Ease.OutCubic);

        public void SlideFrom(RectTransform rt, Vector2 from, float seconds, System.Func<float, float> ease)
        {
            var to = rt.anchoredPosition;
            if (Tweens == null || from == to) return;
            rt.anchoredPosition = from;
            Tweens.Move(rt, to, seconds, ease);
        }

        /// <summary>Battle: each attack item's cooldown underline follows the sim (allocation-free).</summary>
        public void ShowCooldowns(CombatSim sim)
        {
            var c = sim.Combat;
            for (int i = 0; i < sim.ItemCount; i++)
            {
                ref readonly var it = ref sim.Item(i);
                if (!_views.TryGetValue(it.Uid, out var v)) continue;
                float full = CombatSim.EffectiveCooldown(c, in it);
                float fill = it.Ready || it.InBatch ? 1f : full > 0f ? 1f - it.Cooldown / full : 1f;
                v.SetCooldown(true, fill);
            }
        }

        public void HideCooldowns()
        {
            foreach (var v in _views.Values) v.SetCooldown(false, 0f);
        }

        public ItemView ViewOf(int uid) => _views.TryGetValue(uid, out var v) ? v : null;

        ItemView ViewFor(ItemInstance item)
        {
            if (!_views.TryGetValue(item.Uid, out var view))
            {
                view = ItemView.Create(ItemLayer, item);
                _views[item.Uid] = view;
                if (!_fresh) _popped.Add(view);
            }
            else if (_levels.TryGetValue(item.Uid, out var level) && item.Level > level) _squashed.Add(view);
            _levels[item.Uid] = item.Level;
            return view;
        }

        void PlaceInBag(ItemView view, ItemInstance item)
        {
            Run.Bag.TryGetAnchor(item.Uid, out var anchor);
            var r = LayoutMath.ItemRect(item.Def.Footprint, anchor, Backpack.Cell, LayoutMath.Spacing);
            var origin = TopLeftInStage(Backpack.Rect);
            view.Rect.localScale = Vector3.one;
            view.StopKick();
            UiFactory.Place(view.Rect, origin.x + r.x, origin.y + r.y, r.width, r.height);
            view.Render(item, CurrentBuffs.ContainsKey(item.Uid), Backpack.Cell);
        }

        void PlaceInStash(ItemView view, ItemInstance item, int slot)
        {
            // Draw at backpack cell size, then scale the whole piece down to fit the square slot.
            var fp = item.Def.Footprint;
            float cell = Backpack.Cell;
            float w = LayoutMath.GridSize(fp.Width, cell, LayoutMath.Spacing);
            float h = LayoutMath.GridSize(fp.Height, cell, LayoutMath.Spacing);
            var slotRect = StashRow.SlotRect(slot);
            float inner = StashRow.Cell * 0.86f;
            float scale = inner / Mathf.Max(w, h);
            var origin = TopLeftInStage(StashRow.Rect);
            float x = origin.x + slotRect.x + (slotRect.width - w * scale) / 2f;
            float y = origin.y + slotRect.y + (slotRect.height - h * scale) / 2f;
            view.StopKick();
            UiFactory.Place(view.Rect, x, y, w, h);
            view.Render(item, false, cell);
            view.Rect.localScale = new Vector3(scale, scale, 1f);
        }

        /// <summary>Top-left of a direct child of the stage, in stage "down-positive" coordinates.</summary>
        public static Vector2 TopLeftInStage(RectTransform child) =>
            new Vector2(child.anchoredPosition.x, -child.anchoredPosition.y);
    }
}
