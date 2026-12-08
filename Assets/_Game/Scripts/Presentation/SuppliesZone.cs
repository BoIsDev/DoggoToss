using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// Demo Supplies: the panel that holds the shop. It is also the sell zone: drop an item anywhere on it (offers
    /// included) to sell; while hovering, a "Sell +N" overlay covers the offers.
    /// </summary>
    public sealed class SuppliesZone : MonoBehaviour
    {
        Image _bg;
        Image _overlay;
        Text _label;
        PanelPlaque _plaque;
        public PanelPlaque Plaque => _plaque;
        public RectTransform Rect => (RectTransform)transform;
        public bool ShowingSellPrice => _overlay.gameObject.activeSelf;

        public static SuppliesZone Create(Transform parent)
        {
            var bg = UiFactory.Image("Supplies", parent, ItemPalette.Panel);
            var zone = bg.gameObject.AddComponent<SuppliesZone>();
            zone._bg = bg;
            UiSkin.Sliced(bg, KitArt.Gui(KitGui.SuppliesPanel), LayoutMath.SuppliesFrame);
            zone._plaque = UiSkin.PanelLabel(bg.transform, "SUPPLIES");
            // The overlay is a sibling so it can sit above the shop offers (they are drawn after this panel).
            zone._overlay = UiFactory.Image("SellOverlay", parent, new Color(ItemPalette.Sell.r, ItemPalette.Sell.g, ItemPalette.Sell.b, 0.92f));
            UiSkin.Sliced(zone._overlay, KitArt.Gui(KitGui.SuppliesPanel), LayoutMath.SuppliesFrame);
            zone._overlay.color = ItemPalette.Sell;
            zone._label = UiFactory.Text("Label", zone._overlay.transform, "", 48, TextAnchor.MiddleCenter, ItemPalette.Ink);
            zone._label.fontStyle = FontStyle.Bold;
            UiFactory.Stretch((RectTransform)zone._label.transform);
            zone.ShowSellPrice(null);
            return zone;
        }

        public void Layout(float x, float y, float w, float h)
        {
            UiFactory.Place(Rect, x, y, w, h);
            UiFactory.Place((RectTransform)_overlay.transform, x, y, w, h);
            UiSkin.PlaceLabel(_plaque, LayoutMath.PanelPad * 0.5f, Mathf.Min(260f, w * 0.32f));
        }

        /// <summary>Keeps the sell overlay drawn just above the shop offers.</summary>
        public void PlaceOverlayAbove(Transform shop) => _overlay.transform.SetSiblingIndex(shop.GetSiblingIndex() + 1);

        public bool Contains(Vector2 screen, Camera cam) => RectTransformUtility.RectangleContainsScreenPoint(Rect, screen, cam);

        public void ShowSellPrice(int? price)
        {
            _overlay.gameObject.SetActive(price.HasValue);
            _label.text = price.HasValue ? $"Sell +{price.Value}" : "";
        }
    }
}
