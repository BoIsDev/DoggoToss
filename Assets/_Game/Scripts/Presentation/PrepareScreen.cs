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
            var size = Stage.rect.size;
            _laidOutSize = size;
            float w = size.x, m = LayoutMath.Margin;
            var l = LayoutMath.Compute(w, size.y, Debug.isDebugBuild);

            _hud.Layout(w);
            Backpack.Layout(l.BagX, _chromeVisible ? l.BagY : l.BattleBagY, l.Cell);
            StashRow.Layout(l.StashX, l.StashY, l.StashCell);
            Supplies.Layout(l.SuppliesX, l.SuppliesY, l.SuppliesW, LayoutMath.SuppliesHeight);
            _debug.Layout(m, l.DebugY, w - 2 * m);
            Detail.Layout(m, l.DetailY, w - 2 * m, l.DetailHeight);
            Layout = l;
            Refresh();
            LaidOut?.Invoke();
        }

        public void Refresh()
        {
            if (Run == null) return;
            CurrentBuffs = AdjacencyResolver.Resolve(Run.Bag);
            var live = new HashSet<int>(Run.Bag.Items.Concat(Run.Stash.Items).Select(i => i.Uid));

            foreach (var uid in _views.Keys.Where(u => !live.Contains(u)).ToList())
            {
                Destroy(_views[uid].gameObject);
                _views.Remove(uid);
            }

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

        public ItemView ViewOf(int uid) => _views.TryGetValue(uid, out var v) ? v : null;

        ItemView ViewFor(ItemInstance item)
        {
            if (!_views.TryGetValue(item.Uid, out var view))
            {
                view = ItemView.Create(ItemLayer, item);
                _views[item.Uid] = view;
            }
            return view;
        }

        void PlaceInBag(ItemView view, ItemInstance item)
        {
            Run.Bag.TryGetAnchor(item.Uid, out var anchor);
            var r = LayoutMath.ItemRect(item.Def.Footprint, anchor, Backpack.Cell, LayoutMath.Spacing);
            var origin = TopLeftInStage(Backpack.Rect);
            view.Rect.localScale = Vector3.one;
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
            UiFactory.Place(view.Rect, x, y, w, h);
            view.Render(item, false, cell);
            view.Rect.localScale = new Vector3(scale, scale, 1f);
        }

        /// <summary>Top-left of a direct child of the stage, in stage "down-positive" coordinates.</summary>
        public static Vector2 TopLeftInStage(RectTransform child) =>
            new Vector2(child.anchoredPosition.x, -child.anchoredPosition.y);
    }
}
