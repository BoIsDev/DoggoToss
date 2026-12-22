using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Presentation
{
    /// <summary>Builders for the rough M1 UI (replaced by authored prefabs and art in M4).</summary>
    public static class UiFactory
    {
        static Font _font;
        public static Font Font => _font != null ? _font : _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        /// <summary>RectTransform anchored and pivoted top-left, so anchoredPosition = (x, -y).</summary>
        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            return rt;
        }

        public static void Place(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
        }

        /// <summary>
        /// M59: the whole canvas in a stage child's top-left coordinates (x and y are zero or negative): full-screen art
        /// covers the notch and home-indicator bands outside the safe-area stage too.
        /// </summary>
        public static Rect FullScreen(Transform stage, float width, float height)
        {
            var canvas = stage.GetComponentInParent<Canvas>();
            if (canvas == null) return new Rect(0f, 0f, width, height);
            var screen = (RectTransform)canvas.rootCanvas.transform;
            var own = ((RectTransform)stage).rect;
            var a = stage.InverseTransformPoint(screen.TransformPoint(new Vector3(screen.rect.xMin, screen.rect.yMax)));
            var b = stage.InverseTransformPoint(screen.TransformPoint(new Vector3(screen.rect.xMax, screen.rect.yMin)));
            float left = Mathf.Max(0f, own.xMin - a.x), top = Mathf.Max(0f, a.y - own.yMax);
            float right = Mathf.Max(0f, b.x - own.xMax), bottom = Mathf.Max(0f, own.yMin - b.y);
            return new Rect(-left, -top, width + left + right, height + top + bottom);
        }

        public static void Stretch(RectTransform rt, float inset = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
        }

        public static Image Image(string name, Transform parent, Color color, bool raycast = false)
        {
            var rt = Rect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        public static Button Button(string name, Transform parent, string label, Color color,
            UnityEngine.Events.UnityAction onClick, out Text text)
        {
            var img = Image(name, parent, color, raycast: true);
            var button = img.gameObject.AddComponent<Button>();
            button.onClick.AddListener(onClick);
            img.gameObject.AddComponent<PressFeel>(); // M35: every button dips and springs back
            text = Text("Label", img.transform, label, 30, TextAnchor.MiddleCenter, ItemPalette.Ink);
            Stretch((RectTransform)text.transform, 4f);
            return button;
        }

        static Sprite _circle;

        /// <summary>Soft-edged white disc generated once (no art yet), tint with Image.color.</summary>
        public static Sprite Circle
        {
            get
            {
                if (_circle != null) return _circle;
                const int size = 64;
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                var px = new Color32[size * size];
                float r = size / 2f - 1f;
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float d = Mathf.Sqrt((x - r) * (x - r) + (y - r) * (y - r));
                        byte a = (byte)(Mathf.Clamp01(r - d + 0.5f) * 255);
                        px[y * size + x] = new Color32(255, 255, 255, a);
                    }
                tex.SetPixels32(px);
                tex.Apply();
                _circle = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
                return _circle;
            }
        }

        public static Text Text(string name, Transform parent, string value, int size, TextAnchor align, Color color)
        {
            var rt = Rect(name, parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = value;
            t.fontSize = size;
            t.alignment = align;
            t.color = color;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }
    }
}
