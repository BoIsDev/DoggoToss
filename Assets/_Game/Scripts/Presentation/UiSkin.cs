using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// Puts the kit's painted GUI on uGUI Images. Frames are 9-sliced; their corner size is set as a thickness in
    /// screen units (never more than half the rect, so short HUD buttons stay pill-shaped). Missing art leaves the
    /// flat colour look untouched.
    /// </summary>
    public static class UiSkin
    {
        static readonly Color ButtonText = new Color32(0x4A, 0x2C, 0x14, 0xFF);

        /// <summary>Image.pixelsPerUnitMultiplier that draws the sprite's border <paramref name="edge"/> units thick.</summary>
        public static float Multiplier(Sprite s, float edge, Vector2 size)
        {
            float border = Mathf.Max(Mathf.Max(s.border.x, s.border.z), Mathf.Max(s.border.y, s.border.w));
            if (border <= 0f) return 1f;
            float e = Mathf.Min(edge, 0.5f * Mathf.Min(size.x, size.y));
            return border / Mathf.Max(1f, e);
        }

        public static void Sliced(Image img, Sprite s, float edge)
        {
            if (img == null || s == null) return;
            img.sprite = s;
            img.type = Image.Type.Sliced;
            img.fillCenter = true;
            img.color = Color.white;
            var k = img.GetComponent<SkinEdge>();
            if (k == null) k = img.gameObject.AddComponent<SkinEdge>();
            k.Edge = edge;
            k.Apply();
        }

        /// <summary>Big green call-to-action (Battle, Buy, Play again, Close).</summary>
        public static void Primary(Button b)
        {
            Sliced(b.image, KitArt.Gui(KitGui.ButtonPrimary), 40f);
            var label = b.GetComponentInChildren<Text>(true);
            if (label == null || b.image.sprite == null) return;
            label.color = Color.white;
            label.fontStyle = FontStyle.Bold;
            var o = label.GetComponent<Outline>();
            if (o == null) o = label.gameObject.AddComponent<Outline>(); // not ??: Unity's missing component is not a C# null
            o.effectColor = new Color32(0x2E, 0x6B, 0x12, 0xFF);
            o.effectDistance = new Vector2(2f, -2f);
        }

        /// <summary>Small tan plaque for secondary buttons (HUD, settings rows, Skip).</summary>
        public static void Plaque(Button b)
        {
            Sliced(b.image, KitArt.Gui(KitGui.Plaque), 22f);
            var label = b.GetComponentInChildren<Text>(true);
            if (label != null && b.image.sprite != null) label.color = ButtonText;
        }

        /// <summary>Cream stitched panel (detail, result, settings, shop cards, stash slots).</summary>
        public static void Panel(Image img, float edge)
        {
            Sliced(img, KitArt.Gui(KitGui.BackpackPanel), edge);
            if (img == null || img.sprite == null || img.transform.Find("Back") != null) return;
            // The painted centre is soft and slightly see-through: a solid backing keeps text on top readable.
            var back = UiFactory.Image("Back", img.transform, ItemPalette.Background);
            back.transform.SetAsFirstSibling();
            UiFactory.Stretch((RectTransform)back.transform, edge * 0.6f);
        }

        /// <summary>
        /// Colours a skinned panel (drop previews, placeholder-art cards). The opaque backing covers the panel's own
        /// tint, so the backing takes the colour too; null restores the plain look.
        /// </summary>
        public static void Tint(Image panel, Color? color)
        {
            var back = panel.transform.Find("Back")?.GetComponent<Image>();
            if (back == null) { panel.color = color ?? ItemPalette.Panel; return; }
            panel.color = color ?? Color.white;
            back.color = color.HasValue ? Color.Lerp(ItemPalette.Background, color.Value, 0.6f) : ItemPalette.Background;
        }

        static readonly Color LabelInk = new Color32(0x5A, 0x34, 0x18, 0xFF);

        /// <summary>
        /// Demo panel name ("BACKPACK") on a tan plaque straddling the panel's top edge. The plaque is a child of
        /// <paramref name="panel"/>; <see cref="PlaceLabel"/> positions it.
        /// </summary>
        public static PanelPlaque PanelLabel(Transform panel, string text)
        {
            var spot = UiFactory.Rect("PlaqueSpot", panel);
            var plaque = UiFactory.Image("Plaque", spot, new Color32(0xE9, 0xB9, 0x7A, 0xFF));
            Sliced(plaque, KitArt.Gui(KitGui.Plaque), 22f);
            UiFactory.Stretch((RectTransform)plaque.transform);
            var t = UiFactory.Text("PanelLabel", plaque.transform, text, 30, TextAnchor.MiddleCenter, LabelInk);
            t.fontStyle = FontStyle.Bold;
            UiFactory.Stretch((RectTransform)t.transform);
            return PanelPlaque.Create(spot, (RectTransform)plaque.transform, t);
        }

        /// <summary>Puts a panel label at x (relative to the panel's left), centred on the panel's top edge.</summary>
        public static void PlaceLabel(PanelPlaque plaque, float x, float width)
        {
            UiFactory.Place((RectTransform)plaque.transform, x, -LayoutMath.LabelHeight / 2f, width, LayoutMath.LabelHeight);
            plaque.Label.fontSize = Mathf.RoundToInt(LayoutMath.LabelHeight * 0.55f);
            plaque.Label.horizontalOverflow = HorizontalWrapMode.Overflow; // M27: "SUPPLIES" wrapped on narrow plaques
            while (plaque.Label.fontSize > 12 && plaque.Label.preferredWidth > width - 12f) plaque.Label.fontSize -= 2;
            plaque.Sync();
        }

        /// <summary>Price pill: dark wallet with the paw coin on its left and a white number (demo offers/reroll).</summary>
        public static Text CoinChip(Transform parent, string name, out RectTransform chip, out Image coin)
        {
            var bg = UiFactory.Image(name, parent, new Color32(0x8A, 0x52, 0x2A, 0xFF));
            Sliced(bg, KitArt.Gui(KitGui.Wallet), 14f);
            chip = (RectTransform)bg.transform;
            coin = UiFactory.Image("Coin", bg.transform, Color.white);
            coin.sprite = KitArt.Gui(KitGui.PawCoin);
            coin.preserveAspect = true;
            var t = UiFactory.Text("Price", bg.transform, "", 30, TextAnchor.MiddleRight, Color.white);
            t.fontStyle = FontStyle.Bold;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; // "10" never breaks into "1 / 0" (user feedback)
            t.resizeTextForBestFit = true; // and shrinks to a short chip instead
            t.resizeTextMinSize = 14;
            t.resizeTextMaxSize = 30;
            var o = t.gameObject.AddComponent<Outline>();
            o.effectColor = new Color32(0x4A, 0x2C, 0x14, 0xFF);
            o.effectDistance = new Vector2(2f, -2f);
            return t;
        }

        /// <summary>Lays a coin chip out: coin overlapping the left end, number right-aligned.</summary>
        public static void PlaceChip(RectTransform chip, float x, float y, float w, float h)
        {
            UiFactory.Place(chip, x, y, w, h);
            UiFactory.Place((RectTransform)chip.Find("Coin"), -h * 0.15f, -h * 0.15f, h * 1.3f, h * 1.3f);
            var t = chip.Find("Price").GetComponent<Text>();
            UiFactory.Place((RectTransform)t.transform, h * 1.1f, 0f, w - h * 1.1f - h * 0.3f, h);
            t.fontSize = Mathf.RoundToInt(h * 0.66f);
        }

        /// <summary>Whole-icon button (close X): no slicing, keeps its proportions.</summary>
        public static void Icon(Button b, KitGui icon)
        {
            var s = KitArt.Gui(icon);
            if (s == null) return;
            b.image.sprite = s;
            b.image.type = Image.Type.Simple;
            b.image.preserveAspect = true;
            b.image.color = Color.white;
            var label = b.GetComponentInChildren<Text>(true);
            if (label != null) label.text = "";
        }
    }

    /// <summary>Keeps a sliced Image's frame thickness right whenever its rect changes size.</summary>
    [RequireComponent(typeof(Image))]
    public sealed class SkinEdge : MonoBehaviour
    {
        public float Edge = 24f;
        Image _img;

        void OnRectTransformDimensionsChange() => Apply();
        void OnEnable() => Apply(); // panels laid out while hidden

        public void Apply()
        {
            if (_img == null) _img = GetComponent<Image>();
            if (_img == null || _img.sprite == null) return;
            _img.pixelsPerUnitMultiplier = UiSkin.Multiplier(_img.sprite, Edge, ((RectTransform)transform).rect.size);
        }
    }
}
