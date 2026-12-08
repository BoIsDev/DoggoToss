using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// The painted meadow behind everything (scenery.mjs): covers the whole screen without stretching and keeps the
    /// picture's horizon at 35% of the arena when there is room to crop. It never moves between phases.
    /// </summary>
    public sealed class ArenaBackground : MonoBehaviour
    {
        public const float SourceHorizon = 0.27f, ArenaHorizon = 0.35f;
        Image _img;

        /// <summary>Image rect (top-left, y down) for a picture iw×ih on a screen w×h whose arena is arenaH tall.</summary>
        public static Rect CoverRect(float iw, float ih, float w, float h, float arenaH)
        {
            float scale = Mathf.Max(w / iw, h / ih);
            float width = iw * scale, height = ih * scale;
            float top = Mathf.Max(h - height, Mathf.Min(0f, arenaH * ArenaHorizon - height * SourceHorizon));
            return new Rect((w - width) / 2f, top, width, height);
        }

        public static ArenaBackground Create(Transform parent, Sprite map)
        {
            var img = UiFactory.Image("Arena", parent, new Color32(0xC2, 0xDC, 0x91, 0xFF));
            img.transform.SetAsFirstSibling();
            var bg = img.gameObject.AddComponent<ArenaBackground>();
            bg._img = img;
            if (map != null) { img.sprite = map; img.color = Color.white; }
            return bg;
        }

        public Sprite Sprite => _img.sprite;

        public void Layout(float w, float h, float arenaH)
        {
            var s = _img.sprite;
            var r = s != null ? CoverRect(s.rect.width, s.rect.height, w, h, arenaH) : new Rect(0, 0, w, h);
            UiFactory.Place((RectTransform)transform, r.x, r.y, r.width, r.height);
        }
    }
}
