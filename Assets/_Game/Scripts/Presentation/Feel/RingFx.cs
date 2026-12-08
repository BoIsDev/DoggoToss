using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// Ground bursts for area toys (GD 4.2): Water's 0.18 splash, Rubber Chicken's 0.12 shove, Mud's splat — an
    /// ellipse (ground perspective) that grows to the real radius and fades. Pooled; no per-frame allocation.
    /// </summary>
    public sealed class RingFx : MonoBehaviour
    {
        const float Life = 0.4f;
        Image[] _rings;
        float[] _age;
        float[] _radius;
        Vector2[] _at;
        Color[] _color;
        int _next;
        static Sprite _sprite;

        public int ActiveCount { get { int n = 0; foreach (var a in _age) if (a < Life) n++; return n; } }
        public string LastItemId { get; private set; } = "";

        static Sprite RingSprite()
        {
            if (_sprite != null) return _sprite;
            const int s = 128;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "ring" };
            var px = new Color32[s * s];
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float dx = (x + 0.5f) / s * 2f - 1f, dy = (y + 0.5f) / s * 2f - 1f, d = Mathf.Sqrt(dx * dx + dy * dy);
                    // Soft filled disc (alpha .35) with a bright rim near the edge.
                    float fill = d < 0.86f ? 0.35f : 0f;
                    float rim = Mathf.Clamp01(1f - Mathf.Abs(d - 0.9f) / 0.08f);
                    float a = Mathf.Clamp01(Mathf.Max(fill, rim)) * (d <= 1f ? 1f : 0f);
                    px[y * s + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return _sprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
        }

        public static RingFx Create(Transform parent, int capacity = 12)
        {
            var rt = UiFactory.Rect("Rings", parent);
            UiFactory.Stretch(rt);
            rt.pivot = new Vector2(0f, 1f);
            var fx = rt.gameObject.AddComponent<RingFx>();
            fx._rings = new Image[capacity];
            fx._age = new float[capacity];
            fx._radius = new float[capacity];
            fx._at = new Vector2[capacity];
            fx._color = new Color[capacity];
            for (int i = 0; i < capacity; i++)
            {
                fx._rings[i] = UiFactory.Image($"Ring{i}", rt, Color.clear);
                fx._rings[i].sprite = RingSprite();
                fx._rings[i].canvasRenderer.cullTransparentMesh = true;
                fx._age[i] = Life;
            }
            return fx;
        }

        /// <param name="at">Ground point (local, y down).</param>
        /// <param name="radius">Real effect radius in pixels.</param>
        public void Spawn(Vector2 at, float radius, Color color, string itemId)
        {
            int i = _next;
            _next = (_next + 1) % _rings.Length;
            _at[i] = at;
            _radius[i] = radius;
            _color[i] = color;
            _age[i] = 0f;
            LastItemId = itemId;
            Place(i);
        }

        public void Clear()
        {
            for (int i = 0; i < _rings.Length; i++) { _age[i] = Life; _rings[i].color = Color.clear; }
        }

        void Place(int i)
        {
            float k = Mathf.Clamp01(_age[i] / Life);
            float r = _radius[i] * (Juice.ReduceMotion ? 1f : Mathf.Lerp(0.35f, 1f, Ease.OutCubic(k)));
            var c = _color[i];
            c.a *= 1f - k * k;
            _rings[i].color = c;
            UiFactory.Place(_rings[i].rectTransform, _at[i].x - r, _at[i].y - r * 0.45f, 2f * r, r * 0.9f);
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < _rings.Length; i++)
            {
                if (_age[i] >= Life) continue;
                _age[i] += dt;
                if (_age[i] >= Life) { _rings[i].color = Color.clear; continue; }
                Place(i);
            }
        }
    }
}
