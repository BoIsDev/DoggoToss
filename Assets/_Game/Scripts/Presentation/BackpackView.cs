using DoggoToss.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Presentation
{
    /// <summary>The 4×4 cell backdrop; also converts screen points to grid cells and paints drop previews.</summary>
    public sealed class BackpackView : MonoBehaviour
    {
        readonly Image[,] _cells = new Image[BackpackGrid.Width, BackpackGrid.Height];
        public float Cell { get; private set; }
        public RectTransform Rect => (RectTransform)transform;

        public static BackpackView Create(Transform parent)
        {
            var rt = UiFactory.Rect("Backpack", parent);
            var view = rt.gameObject.AddComponent<BackpackView>();
            for (int x = 0; x < BackpackGrid.Width; x++)
                for (int y = 0; y < BackpackGrid.Height; y++)
                    view._cells[x, y] = UiFactory.Image($"Cell{x}{y}", rt, ItemPalette.CellEmpty);
            return view;
        }

        public void Layout(float x, float y, float cell)
        {
            Cell = cell;
            float size = LayoutMath.GridSize(BackpackGrid.Width, cell, LayoutMath.Spacing);
            UiFactory.Place(Rect, x, y, size, size);
            for (int cx = 0; cx < BackpackGrid.Width; cx++)
                for (int cy = 0; cy < BackpackGrid.Height; cy++)
                {
                    var r = LayoutMath.ItemRect(Footprint.Rect(1, 1), new Cell(cx, cy), cell, LayoutMath.Spacing);
                    UiFactory.Place((RectTransform)_cells[cx, cy].transform, r.x, r.y, r.width, r.height);
                }
        }

        /// <summary>Cell under a screen point (may be outside the grid). False when farther than one cell away.</summary>
        public bool TryScreenToCell(Vector2 screen, Camera cam, out Cell cell)
        {
            cell = default;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(Rect, screen, cam, out var local)) return false;
            float step = Cell + LayoutMath.Spacing;
            cell = new Cell(Mathf.FloorToInt(local.x / step), Mathf.FloorToInt(-local.y / step));
            return cell.X >= -1 && cell.Y >= -1 && cell.X <= BackpackGrid.Width && cell.Y <= BackpackGrid.Height;
        }

        public void ClearHighlight()
        {
            foreach (var img in _cells) img.color = ItemPalette.CellEmpty;
        }

        public void Highlight(Cell cell, Color color)
        {
            if (cell.X < 0 || cell.Y < 0 || cell.X >= BackpackGrid.Width || cell.Y >= BackpackGrid.Height) return;
            _cells[cell.X, cell.Y].color = color;
        }
    }
}
