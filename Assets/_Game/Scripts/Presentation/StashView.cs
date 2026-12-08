using DoggoToss.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Presentation
{
    /// <summary>Row of 5 square stash slots.</summary>
    public sealed class StashView : MonoBehaviour
    {
        readonly Image[] _slots = new Image[Stash.Capacity];
        public float Cell { get; private set; }
        public RectTransform Rect => (RectTransform)transform;

        public static StashView Create(Transform parent)
        {
            var rt = UiFactory.Rect("Stash", parent);
            var view = rt.gameObject.AddComponent<StashView>();
            for (int i = 0; i < Stash.Capacity; i++)
            {
                view._slots[i] = UiFactory.Image($"Slot{i}", rt, ItemPalette.Panel);
                UiSkin.Panel(view._slots[i], 14f);
            }
            return view;
        }

        public void Layout(float x, float y, float cell)
        {
            Cell = cell;
            UiFactory.Place(Rect, x, y, LayoutMath.GridSize(Stash.Capacity, cell, LayoutMath.Spacing), cell);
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
            foreach (var s in _slots) s.color = s.sprite != null ? Color.white : ItemPalette.Panel;
        }

        public void Highlight(int slot, Color color) => _slots[slot].color = color;
    }
}
