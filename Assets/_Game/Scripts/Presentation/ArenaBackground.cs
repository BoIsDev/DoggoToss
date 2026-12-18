using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// The painted field behind everything. M51 (user): a side-view picture (Google Flow) — sky, a flat grass lane the
    /// enemies walk along, a jagged grass edge, then soil behind the backpack. The picture keeps its shape, covers the
    /// screen's width and puts its grass edge on the battle's ground line (just over the bag's stats row); when the screen
    /// is taller than the picture reaches, the bottom band of soil is stretched down to the screen's bottom. It never
    /// moves between phases.
    /// </summary>
    public sealed class ArenaBackground : MonoBehaviour
    {
        /// <summary>Height fraction of battle-field.png (1125x2000) where the grass edge meets the soil.</summary>
        public const float SourceGround = 0.605f;
        /// <summary>Bottom fraction of the picture used to extend the soil (plain stripes, no stones in the way).</summary>
        public const float SoilSlice = 0.12f;
        Image _img, _soil;

        /// <summary>Picture rect (top-left, y down) for a picture iw×ih on a screen w×h whose ground line is at groundY:
        /// as wide as the screen at least, no blank top, the grass edge on groundY (it may end above the screen's bottom:
        /// the soil fills the rest).</summary>
        public static Rect CoverRect(float iw, float ih, float w, float h, float groundY)
        {
            float height = Mathf.Max(w * ih / iw, groundY / SourceGround);
            float width = height * iw / ih;
            return new Rect((w - width) / 2f, groundY - height * SourceGround, width, height);
        }

        public static ArenaBackground Create(Transform parent, Sprite field)
        {
            var img = UiFactory.Image("Arena", parent, new Color32(0xC2, 0xDC, 0x91, 0xFF));
            img.transform.SetAsFirstSibling();
            var bg = img.gameObject.AddComponent<ArenaBackground>();
            bg._img = img;
            if (field != null) { img.sprite = field; img.color = Color.white; }
            bg._soil = UiFactory.Image("Soil", img.transform, new Color32(0xC8, 0x6A, 0x32, 0xFF));
            bg._soil.raycastTarget = false;
            if (field != null)
            {
                var r = field.rect;
                bg._soil.sprite = Sprite.Create(field.texture, new Rect(r.x, r.y, r.width, r.height * SoilSlice), new Vector2(0.5f, 0.5f), 100f);
                bg._soil.color = Color.white;
            }
            return bg;
        }

        public Sprite Sprite => _img.sprite;
        public float SoilHeight { get; private set; }

        public void Layout(float w, float h, float groundY)
        {
            var s = _img.sprite;
            var r = s != null ? CoverRect(s.rect.width, s.rect.height, w, h, groundY) : new Rect(0, 0, w, h);
            UiFactory.Place((RectTransform)transform, r.x, r.y, r.width, r.height);
            // The soil goes on under the picture (overlapping it a little, so no seam shows) down to the screen's bottom.
            SoilHeight = Mathf.Max(0f, h - (r.y + r.height));
            _soil.gameObject.SetActive(SoilHeight > 0.5f);
            float overlap = r.height * SoilSlice * 0.5f;
            UiFactory.Place(_soil.rectTransform, 0f, r.height - overlap, r.width, SoilHeight + overlap);
        }
    }
}
