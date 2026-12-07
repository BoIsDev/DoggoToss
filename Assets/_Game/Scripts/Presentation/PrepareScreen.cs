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
        DebugPanel _debug;

        readonly Dictionary<int, ItemView> _views = new Dictionary<int, ItemView>();
        HudView _hud;
        Vector2 _laidOutSize;

        public RectTransform Stage => (RectTransform)transform;

        public void Bind(InventoryService service, RunState run)
        {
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
            float w = size.x, h = size.y, m = LayoutMath.Margin, g = LayoutMath.Gap;

            float cell = LayoutMath.BackpackCell(w, h - LayoutMath.HudHeight);
            float stashCell = Mathf.Min(LayoutMath.StashCell(w), cell);
            float bagSize = LayoutMath.GridSize(BackpackGrid.Width, cell, LayoutMath.Spacing);
            float stashWidth = LayoutMath.GridSize(Stash.Capacity, stashCell, LayoutMath.Spacing);

            float suppliesY = h - m - LayoutMath.SuppliesHeight;
            float stashY = suppliesY - g - stashCell;
            float bagY = stashY - g - bagSize;

            _hud.Layout(w);
            Backpack.Layout((w - bagSize) / 2f, bagY, cell);
            StashRow.Layout((w - stashWidth) / 2f, stashY, stashCell);
            Supplies.Layout(m, suppliesY, w - 2 * m, LayoutMath.SuppliesHeight);

            // Field area between HUD and backpack: debug buttons (dev builds) and the item detail panel.
            float fieldY = LayoutMath.HudHeight;
            _debug.Layout(m, fieldY, w - 2 * m);
            float detailY = fieldY + (Debug.isDebugBuild ? DebugPanel.Height + g : 0f);
            Detail.Layout(m, detailY, w - 2 * m, Mathf.Max(120f, bagY - g - detailY));
            Refresh();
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
                if (item != null) PlaceInStash(ViewFor(item), item, slot);
            }
            _hud.Render(Run);
            if (Detail.ShownUid >= 0) Detail.Show(Detail.ShownUid);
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
