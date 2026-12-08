using DoggoToss.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Presentation
{
    /// <summary>Demo stash: a stitched panel labelled STASH holding 5 green cells, attached under the backpack.</summary>
    public sealed class StashView : MonoBehaviour
    {
        readonly Image[] _slots = new Image[Stash.Capacity];
        readonly Image[] _hl = new Image[Stash.Capacity];
        readonly Color?[] _shown = new Color?[Stash.Capacity];
        Image _panel;
        PanelPlaque _label;
        public PanelPlaque Plaque => _label;
        public float Cell { get; private set; }
        public RectTransform Rect => (RectTransform)transform;

        public static StashView Create(Transform parent)
        {
            var rt = UiFactory.Rect("Stash", parent);
            var view = rt.gameObject.AddComponent<StashView>();
            view._panel = UiFactory.Image("Panel", rt, ItemPalette.Panel);
            UiSkin.Sliced(view._panel, KitArt.Gui(KitGui.BackpackPanel), 22f);
            view._label = UiSkin.PanelLabel(view._panel.transform, "STASH");
            for (int i = 0; i < Stash.Capacity; i++)
            {
                var slot = UiFactory.Image($"Slot{i}", rt, ItemPalette.Panel);
                UiSkin.Sliced(slot, KitArt.Gui(KitGui.Cell), 16f);
                var hl = UiFactory.Image("Hl", slot.transform, Color.white);
                UiSkin.Sliced(hl, KitArt.Gui(KitGui.Cell), 16f);
                UiFactory.Stretch((RectTransform)hl.transform);
                hl.enabled = false;
                view._slots[i] = slot;
                view._hl[i] = hl;
            }
            return view;
        }

        public void Layout(float x, float y, float cell)
        {
            Cell = cell;
            float w = LayoutMath.GridSize(Stash.Capacity, cell, LayoutMath.Spacing), pad = LayoutMath.PanelPad;
            UiFactory.Place(Rect, x, y, w, cell);
            UiFactory.Place((RectTransform)_panel.transform, -pad, -pad, w + 2 * pad, cell + 2 * pad);
            UiSkin.PlaceLabel(_label, pad * 0.5f, Mathf.Min(220f, w * 0.3f));
            for (int i = 0; i < Stash.Capacity; i++)
                UiFactory.Place((RectTransform)_slots[i].transform, i * (cell + LayoutMath.Spacing), 0, cell, cell);
        }

        /// <summary>Slot rect relative to this view's top-left.</summary>
        public Rect SlotRect(int slot) => new Rect(slot * (Cell + LayoutMath.Spacing), 0, Cell, Cell);

        public bool TryScreenToSlot(Vector2 screen, Camera cam, out int slot)
        {
            slot = -1;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(Rect, screen, cam, out var local)) return false;
            if (local.y > 0 || -local.y > Cell || local.x < 0) return false;
            slot = Mathf.FloorToInt(local.x / (Cell + LayoutMath.Spacing));
            return slot < Stash.Capacity;
        }

        public void ClearHighlight()
        {
            for (int i = 0; i < Stash.Capacity; i++) { _hl[i].enabled = false; _shown[i] = null; }
        }

        /// <summary>Drop preview on a slot: a tinted overlay, the painted cell underneath keeps its look.</summary>
        public void Highlight(int slot, Color color)
        {
            _hl[slot].enabled = true;
            _hl[slot].color = new Color(color.r, color.g, color.b, 0.75f);
            _shown[slot] = color;
        }

        public Color? HighlightOf(int slot) => slot >= 0 && slot < Stash.Capacity ? _shown[slot] : null;
    }
}
