using UnityEngine;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// Minimal anti-aliased raster for generated sprites. Coordinates are y-down (0 = top) in pixels.
    /// Shapes alpha-blend over what is already drawn.
    /// </summary>
    public sealed class Canvas32
    {
        public readonly int W, H;
        readonly Color32[] _px;
        readonly float _k;

        /// <summary>w×h design units rasterised at <paramref name="scale"/> pixels per unit.</summary>
        public Canvas32(int w, int h, float scale = 1f)
        {
            _k = scale;
            W = Mathf.RoundToInt(w * scale);
            H = Mathf.RoundToInt(h * scale);
            _px = new Color32[W * H];
        }

        void Blend(int x, int y, Color c, float coverage)
        {
            if (x < 0 || y < 0 || x >= W || y >= H || coverage <= 0f) return;
            float a = c.a * Mathf.Clamp01(coverage);
            int i = (H - 1 - y) * W + x;
            Color d = _px[i];
            float outA = a + d.a * (1f - a);
            if (outA <= 0f) return;
            Color o = new Color(
                (c.r * a + d.r * d.a * (1f - a)) / outA,
                (c.g * a + d.g * d.a * (1f - a)) / outA,
                (c.b * a + d.b * d.a * (1f - a)) / outA,
                outA);
            _px[i] = o;
        }

        public void Ellipse(float cx, float cy, float rx, float ry, Color c)
        {
            cx *= _k; cy *= _k; rx *= _k; ry *= _k;
            int x0 = Mathf.FloorToInt(cx - rx - 1), x1 = Mathf.CeilToInt(cx + rx + 1);
            int y0 = Mathf.FloorToInt(cy - ry - 1), y1 = Mathf.CeilToInt(cy + ry + 1);
            float k = Mathf.Min(rx, ry);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
                    float d = (Mathf.Sqrt(dx * dx + dy * dy) - 1f) * k;
                    Blend(x, y, c, 0.5f - d);
                }
        }

        public void Circle(float cx, float cy, float r, Color c) => Ellipse(cx, cy, r, r, c);

        /// <summary>Ellipse with a darker rim and a soft top highlight: the "toy" look.</summary>
        public void Ball(float cx, float cy, float rx, float ry, Color fill, float outline = 3f)
        {
            // works in design units: delegates to Ellipse, which scales
            Ellipse(cx, cy, rx + outline, ry + outline, Darken(fill, 0.45f));
            Ellipse(cx, cy, rx, ry, fill);
            Ellipse(cx, cy + ry * 0.25f, rx * 0.92f, ry * 0.7f, new Color(0f, 0f, 0f, 0.10f));
            Ellipse(cx - rx * 0.3f, cy - ry * 0.4f, rx * 0.32f, ry * 0.2f, new Color(1f, 1f, 1f, 0.45f));
        }

        public void RoundRect(float x0, float y0, float x1, float y1, float r, Color c)
        {
            x0 *= _k; y0 *= _k; x1 *= _k; y1 *= _k; r *= _k;
            for (int y = Mathf.FloorToInt(y0 - 1); y <= Mathf.CeilToInt(y1 + 1); y++)
                for (int x = Mathf.FloorToInt(x0 - 1); x <= Mathf.CeilToInt(x1 + 1); x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    float qx = Mathf.Max(Mathf.Abs(px - (x0 + x1) / 2f) - ((x1 - x0) / 2f - r), 0f);
                    float qy = Mathf.Max(Mathf.Abs(py - (y0 + y1) / 2f) - ((y1 - y0) / 2f - r), 0f);
                    float d = Mathf.Sqrt(qx * qx + qy * qy) - r;
                    Blend(x, y, c, 0.5f - d);
                }
        }

        /// <summary>Filled polygon, 4× supersampled for soft edges.</summary>
        public void Polygon(Color c, params Vector2[] pts)
        {
            var scaled = new Vector2[pts.Length];
            for (int i = 0; i < pts.Length; i++) scaled[i] = pts[i] * _k;
            pts = scaled;
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            foreach (var p in pts) { minX = Mathf.Min(minX, p.x); minY = Mathf.Min(minY, p.y); maxX = Mathf.Max(maxX, p.x); maxY = Mathf.Max(maxY, p.y); }
            for (int y = Mathf.FloorToInt(minY); y <= Mathf.CeilToInt(maxY); y++)
                for (int x = Mathf.FloorToInt(minX); x <= Mathf.CeilToInt(maxX); x++)
                {
                    int inside = 0;
                    for (int s = 0; s < 4; s++)
                        if (Inside(pts, x + 0.25f + (s & 1) * 0.5f, y + 0.25f + (s >> 1) * 0.5f)) inside++;
                    Blend(x, y, c, inside / 4f);
                }
        }

        static bool Inside(Vector2[] p, float x, float y)
        {
            bool c = false;
            for (int i = 0, j = p.Length - 1; i < p.Length; j = i++)
                if ((p[i].y > y) != (p[j].y > y) && x < (p[j].x - p[i].x) * (y - p[i].y) / (p[j].y - p[i].y) + p[i].x) c = !c;
            return c;
        }

        /// <summary>Thick round-capped line.</summary>
        public void Line(float ax, float ay, float bx, float by, float width, Color c)
        {
            ax *= _k; ay *= _k; bx *= _k; by *= _k; width *= _k;
            float r = width / 2f;
            int x0 = Mathf.FloorToInt(Mathf.Min(ax, bx) - r - 1), x1 = Mathf.CeilToInt(Mathf.Max(ax, bx) + r + 1);
            int y0 = Mathf.FloorToInt(Mathf.Min(ay, by) - r - 1), y1 = Mathf.CeilToInt(Mathf.Max(ay, by) + r + 1);
            float vx = bx - ax, vy = by - ay, len2 = vx * vx + vy * vy;
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float px = x + 0.5f - ax, py = y + 0.5f - ay;
                    float t = len2 > 0f ? Mathf.Clamp01((px * vx + py * vy) / len2) : 0f;
                    float dx = px - vx * t, dy = py - vy * t;
                    Blend(x, y, c, r - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                }
        }

        /// <summary>Arc of a circle as a thick polyline, angles in degrees (0 = right, clockwise in y-down).</summary>
        public void Arc(float cx, float cy, float r, float fromDeg, float toDeg, float width, Color c)
        {
            const int steps = 24;
            for (int i = 0; i < steps; i++)
            {
                float a0 = Mathf.Deg2Rad * Mathf.Lerp(fromDeg, toDeg, i / (float)steps);
                float a1 = Mathf.Deg2Rad * Mathf.Lerp(fromDeg, toDeg, (i + 1) / (float)steps);
                Line(cx + Mathf.Cos(a0) * r, cy + Mathf.Sin(a0) * r, cx + Mathf.Cos(a1) * r, cy + Mathf.Sin(a1) * r, width, c);
            }
        }

        /// <summary>Radial soft gradient (glow / particle).</summary>
        public void Soft(float cx, float cy, float r, Color c)
        {
            cx *= _k; cy *= _k; r *= _k;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy)) / r;
                    if (d < 1f) Blend(x, y, c, (1f - d) * (1f - d));
                }
        }

        /// <summary>M51: a round blob that stays solid out to <paramref name="solid"/> of its radius, then fades smoothly to nothing at the rim.</summary>
        public void Blob(float cx, float cy, float r, Color c, float solid)
        {
            cx *= _k; cy *= _k; r *= _k;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy)) / r;
                    if (d < 1f) Blend(x, y, c, 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(solid, 1f, d)));
                }
        }

        public static Color Darken(Color c, float k) => new Color(c.r * (1f - k), c.g * (1f - k), c.b * (1f - k), c.a);
        public static Color Lighten(Color c, float k) => Color.Lerp(c, Color.white, k);

        public Sprite ToSprite(string name)
        {
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false)
            {
                name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear,
            };
            tex.SetPixels32(_px);
            tex.Apply(false, false);
            var s = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 100f);
            s.name = name;
            return s;
        }
    }
}
