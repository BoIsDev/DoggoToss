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
        readonly Image[,] _hl = new Image[BackpackGrid.Width, BackpackGrid.Height];
        readonly Color?[,] _shown = new Color?[BackpackGrid.Width, BackpackGrid.Height];
        Image _panel;
        PanelPlaque _label;
        public PanelPlaque Plaque => _label;
        public RectTransform Rect => (RectTransform)transform;

        public static BackpackView Create(Transform parent)
        {
            var rt = UiFactory.Rect("Backpack", parent);
            var view = rt.gameObject.AddComponent<BackpackView>();
            view._panel = UiFactory.Image("Panel", rt, Color.clear);
            UiSkin.Panel(view._panel, 26f);
            if (view._panel.sprite == null) view._panel.enabled = false;
            view._label = UiSkin.PanelLabel(view._panel.transform, "BACKPACK");
            for (int x = 0; x < BackpackGrid.Width; x++)
                for (int y = 0; y < BackpackGrid.Height; y++)
                {
                    var cell = UiFactory.Image($"Cell{x}{y}", rt, ItemPalette.CellEmpty);
                    UiSkin.Sliced(cell, KitArt.Gui(KitGui.Cell), 20f);
                    view._cells[x, y] = cell;
                    // Drop previews tint an overlay: the painted cell itself stays its own colour.
                    var hl = UiFactory.Image("Hl", cell.transform, Color.white);
                    UiSkin.Sliced(hl, KitArt.Gui(KitGui.Cell), 20f);
                    UiFactory.Stretch((RectTransform)hl.transform);
                    hl.enabled = false;
                    view._hl[x, y] = hl;
                }
            return view;
        }

        public void Layout(float x, float y, float cell)
        {
            Cell = cell;
            float size = LayoutMath.GridSize(BackpackGrid.Width, cell, LayoutMath.Spacing);
            UiFactory.Place(Rect, x, y, size, size);
            float pad = LayoutMath.PanelPad, pw = size + 2 * pad;
            UiFactory.Place((RectTransform)_panel.transform, -pad, -pad, pw, pw);
            UiSkin.PlaceLabel(_label, pw * 0.27f, pw * 0.46f);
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
            for (int x = 0; x < BackpackGrid.Width; x++)
                for (int y = 0; y < BackpackGrid.Height; y++)
                {
                    _hl[x, y].enabled = false;
                    _shown[x, y] = null;
                }
        }

        public void Highlight(Cell cell, Color color)
        {
            if (cell.X < 0 || cell.Y < 0 || cell.X >= BackpackGrid.Width || cell.Y >= BackpackGrid.Height) return;
            var hl = _hl[cell.X, cell.Y];
            hl.enabled = true;
            hl.color = new Color(color.r, color.g, color.b, 0.75f);
            _shown[cell.X, cell.Y] = color;
        }

        /// <summary>The drop-preview colour shown on a cell, or null.</summary>
        public Color? HighlightOf(Cell cell)
        {
            if (cell.X < 0 || cell.Y < 0 || cell.X >= BackpackGrid.Width || cell.Y >= BackpackGrid.Height) return null;
            return _shown[cell.X, cell.Y];
        }
    }
}
