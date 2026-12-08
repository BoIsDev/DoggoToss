using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Presentation
{
    /// <summary>Sell area: drag an item here to sell it; shows the price while hovering.</summary>
    public sealed class SuppliesZone : MonoBehaviour
    {
        Image _bg;
        Text _label;
        public RectTransform Rect => (RectTransform)transform;

        public static SuppliesZone Create(Transform parent)
        {
            var bg = UiFactory.Image("Supplies", parent, ItemPalette.Panel);
            var zone = bg.gameObject.AddComponent<SuppliesZone>();
            zone._bg = bg;
            UiSkin.Sliced(bg, KitArt.Gui(KitGui.SuppliesPanel), 28f);
            zone._label = UiFactory.Text("Label", bg.transform, "", 40, TextAnchor.MiddleCenter, ItemPalette.Ink);
            UiFactory.Stretch((RectTransform)zone._label.transform);
            zone.ShowSellPrice(null);
            return zone;
        }

        public void Layout(float x, float y, float w, float h) => UiFactory.Place(Rect, x, y, w, h);

        public bool Contains(Vector2 screen, Camera cam) => RectTransformUtility.RectangleContainsScreenPoint(Rect, screen, cam);

        public void ShowSellPrice(int? price)
        {
            _bg.color = price.HasValue ? ItemPalette.Sell : _bg.sprite != null ? Color.white : ItemPalette.Panel;
            _label.text = price.HasValue ? $"Sell +{price.Value}" : "Supplies — drop here to sell";
        }
    }
}
