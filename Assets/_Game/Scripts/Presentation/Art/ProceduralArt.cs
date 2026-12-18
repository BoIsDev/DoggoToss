using System.Collections.Generic;
using UnityEngine;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// Cute placeholder art generated at runtime (spec M4a): enemies, toys, Doggo, shadow, particles.
    /// Deterministic and cached; real art can replace any entry later.
    /// </summary>
    public static class ProceduralArt
    {
        static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        // Hot-path caches by id/char/frame: a cached lookup builds no key string and no closure (prompt §11).
        static readonly Sprite[] EnemyByCode = new Sprite[128], SilhouetteByCode = new Sprite[128], DoggoByFrame = new Sprite[3];
        static readonly Dictionary<string, Sprite> ItemById = new Dictionary<string, Sprite>();
        static Sprite _shadow, _particle;

        static Sprite Cached(string key, System.Func<Sprite> make)
        {
            if (!Cache.TryGetValue(key, out var s) || s == null) Cache[key] = s = make();
            return s;
        }

        static Color C(uint rgb) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f);
        static readonly Color Ink = C(0x2B2320), White = Color.white;

        // ---------- shared bits ----------

        static void Eyes(Canvas32 c, float cx, float cy, float gap, float r, bool angry = false)
        {
            foreach (var sx in new[] { -1f, 1f })
            {
                c.Circle(cx + sx * gap, cy, r, White);
                c.Circle(cx + sx * gap + 1.5f, cy + 1f, r * 0.55f, Ink);
                c.Circle(cx + sx * gap + 3f, cy - 2f, r * 0.2f, White);
                if (angry) c.Line(cx + sx * (gap + r), cy - r - 4, cx + sx * (gap - r * 0.6f), cy - r + 2, 4f, Ink);
            }
        }

        static void Smile(Canvas32 c, float cx, float cy, float w) => c.Arc(cx, cy - w * 0.4f, w, 30, 150, 3.5f, Ink);

        static void Slime(Canvas32 c, Color body, float scale = 1f)
        {
            float cx = 64, cy = 72;
            c.Ellipse(cx, cy + 4, 50 * scale + 3, 40 * scale + 3, Canvas32.Darken(body, 0.45f));
            c.Ellipse(cx, cy + 4, 50 * scale, 40 * scale, body);
            c.Ellipse(cx, cy - 26 * scale, 22 * scale + 3, 22 * scale + 3, Canvas32.Darken(body, 0.45f));
            c.Ellipse(cx, cy - 26 * scale, 22 * scale, 22 * scale, body);
            c.Ellipse(cx, cy + 4, 46 * scale, 34 * scale, body);
            c.Ellipse(cx - 18 * scale, cy - 20 * scale, 12 * scale, 7 * scale, new Color(1, 1, 1, 0.5f));
        }

        // ---------- enemies ----------

        public static Sprite Enemy(char code)
        {
            if (code < 128 && EnemyByCode[code] != null) return EnemyByCode[code];
            var s = EnemySlow(code);
            if (code < 128) EnemyByCode[code] = s;
            return s;
        }

        static Sprite DrawEnemy(char code)
        {
            var c = new Canvas32(128, 128);
            switch (code)
            {
                case 'B': Slime(c, C(0x4A90E2)); Eyes(c, 64, 70, 14, 8); Smile(c, 64, 92, 10); break;
                case 'R': Slime(c, C(0xE0504F)); Eyes(c, 64, 70, 14, 8, angry: true); break;
                case 'P':
                    Slime(c, C(0x9B4DCA));
                    c.Ball(40, 44, 10, 10, C(0xB878E0), 2); c.Ball(88, 44, 10, 10, C(0xB878E0), 2);
                    Eyes(c, 64, 72, 14, 8); Smile(c, 64, 94, 9); break;
                case 'p': Slime(c, C(0xC98CF0), 0.7f); Eyes(c, 64, 78, 10, 6); break;
                case 'M':
                case 'm':
                {
                    var fur = code == 'M' ? C(0x9A6A3A) : C(0xC4925E);
                    c.Ball(26, 56, 14, 14, fur); c.Ball(102, 56, 14, 14, fur);
                    c.Circle(26, 56, 7, C(0xF1C9A0)); c.Circle(102, 56, 7, C(0xF1C9A0));
                    c.Ball(64, 66, 42, 40, fur);
                    c.Ellipse(64, 76, 28, 24, C(0xF1C9A0));
                    Eyes(c, 64, 64, 12, 7); Smile(c, 64, 90, 9);
                    if (code == 'm') c.Polygon(C(0xF5C542), new Vector2(50, 30), new Vector2(64, 18), new Vector2(78, 30));
                    break;
                }
                case 'C':
                    c.Ball(64, 70, 40, 40, C(0xF7D04E));
                    c.Ball(54, 28, 7, 8, C(0xE04040), 2); c.Ball(66, 24, 8, 9, C(0xE04040), 2); c.Ball(78, 29, 7, 8, C(0xE04040), 2);
                    c.Polygon(C(0xF08A24), new Vector2(58, 76), new Vector2(70, 76), new Vector2(64, 88));
                    Eyes(c, 64, 62, 13, 7); break;
                case 'Q':
                    c.Polygon(C(0x5A5A66), new Vector2(26, 50), new Vector2(34, 18), new Vector2(50, 40));
                    c.Polygon(C(0x5A5A66), new Vector2(102, 50), new Vector2(94, 18), new Vector2(78, 40));
                    c.Ball(64, 70, 42, 38, C(0x8A8A96));
                    c.RoundRect(26, 56, 102, 76, 10, C(0x2A2A30));
                    Eyes(c, 64, 66, 16, 7);
                    c.Ellipse(64, 92, 12, 8, C(0xE8E8EE)); c.Circle(64, 88, 4, Ink); break;
                case 'A':
                    c.Polygon(C(0x2A2040), new Vector2(64, 60), new Vector2(4, 40), new Vector2(14, 66), new Vector2(4, 88), new Vector2(40, 80));
                    c.Polygon(C(0x2A2040), new Vector2(64, 60), new Vector2(124, 40), new Vector2(114, 66), new Vector2(124, 88), new Vector2(88, 80));
                    c.Ball(64, 66, 30, 30, C(0x4A3A70));
                    c.Polygon(C(0x4A3A70), new Vector2(42, 46), new Vector2(46, 26), new Vector2(56, 42));
                    c.Polygon(C(0x4A3A70), new Vector2(86, 46), new Vector2(82, 26), new Vector2(72, 42));
                    Eyes(c, 64, 62, 10, 6, angry: true);
                    c.Polygon(White, new Vector2(56, 80), new Vector2(60, 80), new Vector2(58, 87));
                    c.Polygon(White, new Vector2(68, 80), new Vector2(72, 80), new Vector2(70, 87)); break;
                case 'T':
                    c.Ball(100, 76, 16, 15, C(0x8FD07A));
                    Eyes(c, 104, 72, 6, 4);
                    c.Ball(58, 74, 46, 34, C(0x3E8E4E));
                    for (int i = 0; i < 3; i++) c.Circle(36 + i * 22, 68, 9, Canvas32.Darken(C(0x3E8E4E), 0.25f));
                    c.Ellipse(58, 102, 44, 8, C(0x2E6E3A)); break;
                case 'O':
                    c.Ball(64, 68, 46, 40, C(0x8C4A2A));
                    c.Polygon(C(0x5A2E18), new Vector2(30, 40), new Vector2(36, 20), new Vector2(50, 36));
                    c.Polygon(C(0x5A2E18), new Vector2(98, 40), new Vector2(92, 20), new Vector2(78, 36));
                    c.Ellipse(64, 84, 18, 13, C(0xF0A0A0)); c.Circle(58, 84, 3, Ink); c.Circle(70, 84, 3, Ink);
                    c.Polygon(White, new Vector2(42, 88), new Vector2(48, 90), new Vector2(40, 102));
                    c.Polygon(White, new Vector2(86, 88), new Vector2(80, 90), new Vector2(88, 102));
                    Eyes(c, 64, 60, 15, 6, angry: true); break;
                case 'F':
                    c.Polygon(C(0x1E8A86), new Vector2(98, 64), new Vector2(124, 42), new Vector2(124, 88));
                    c.Ball(60, 64, 44, 30, C(0x28B4B0));
                    c.Polygon(C(0x1E8A86), new Vector2(50, 36), new Vector2(66, 18), new Vector2(76, 38));
                    c.Arc(78, 64, 18, 110, 250, 3f, C(0x1E8A86));
                    Eyes(c, 40, 58, 0.1f, 8); c.Circle(26, 74, 3, Ink); break;
                case 'I':
                    c.RoundRect(16, 22, 112, 112, 18, C(0x7FC8E0));
                    c.RoundRect(20, 26, 108, 108, 15, C(0xBFE9F7));
                    c.Polygon(new Color(1, 1, 1, 0.7f), new Vector2(28, 34), new Vector2(54, 34), new Vector2(28, 60));
                    Eyes(c, 64, 66, 16, 8); Smile(c, 64, 92, 10); break;
                case 'K':
                    c.Ball(64, 72, 52, 46, C(0x30302E), 3);
                    c.Ellipse(64, 82, 34, 28, C(0x6E6660));
                    c.Polygon(C(0xF5C542), new Vector2(34, 32), new Vector2(40, 8), new Vector2(52, 24), new Vector2(64, 4),
                        new Vector2(76, 24), new Vector2(88, 8), new Vector2(94, 32));
                    c.Circle(64, 22, 4, C(0xE04040));
                    Eyes(c, 64, 70, 15, 8, angry: true);
                    c.Line(50, 98, 78, 98, 4, Ink); break;
                default:
                    c.Ball(64, 64, 44, 44, C(0x8A8A96)); Eyes(c, 64, 60, 14, 7); break;
            }
            return c.ToSprite("enemy-" + code);
        }

        // ---------- toys ----------

        public static Sprite Item(string id)
        {
            if (id != null && ItemById.TryGetValue(id, out var hit) && hit != null) return hit;
            var s = ItemSlow(id);
            if (id != null) ItemById[id] = s;
            return s;
        }

        // Slow paths live in their own methods: a lambda capturing a parameter allocates its closure on entry,
        // even when the cached branch returns first.
        static Sprite ItemSlow(string id) => Cached("item-" + id, () => DrawItem(id));
        static Sprite EnemySlow(char code) => Cached("enemy-" + code, () => DrawEnemy(code));
        static Sprite DoggoSlow(int frame) => Cached("doggo-" + frame, () => DrawDoggo(frame));

        static void BoneShape(Canvas32 c, float x0, float x1, float cy, float t, Color col)
        {
            var dark = Canvas32.Darken(col, 0.4f);
            foreach (var pass in new[] { 0, 1 })
            {
                var k = pass == 0 ? dark : col; float o = pass == 0 ? 3f : 0f;
                c.Circle(x0, cy - t, t + o, k); c.Circle(x0, cy + t, t + o, k);
                c.Circle(x1, cy - t, t + o, k); c.Circle(x1, cy + t, t + o, k);
                c.RoundRect(x0, cy - t * 0.8f - o, x1, cy + t * 0.8f + o, t * 0.5f, k);
            }
        }

        static Sprite DrawItem(string id)
        {
            var c = new Canvas32(128, 128, 2f); // drawn at 256 px: icons fill big 2×2 tiles
            switch (id)
            {
                case "tennis-ball":
                    c.Ball(64, 64, 44, 44, C(0xC8E04A));
                    c.Arc(18, 64, 34, -60, 60, 5, White); c.Arc(110, 64, 34, 120, 240, 5, White); break;
                case "bone-boomerang":
                    BoneShape(c, 30, 98, 64, 13, C(0xF2EBD8)); break;
                case "bone-biscuit":
                    BoneShape(c, 36, 92, 64, 11, C(0xD9A47A));
                    c.Circle(56, 62, 3, C(0x8A5A30)); c.Circle(70, 66, 3, C(0x8A5A30)); break;
                case "frisbee":
                    c.Ball(64, 64, 52, 30, C(0x5AB4F0));
                    c.Ellipse(64, 62, 30, 16, Canvas32.Darken(C(0x5AB4F0), 0.15f));
                    c.Ellipse(64, 60, 24, 11, C(0x8ACCF6)); break;
                case "fish-toy":
                    c.Polygon(C(0xD0632A), new Vector2(92, 64), new Vector2(122, 40), new Vector2(122, 88));
                    c.Ball(58, 64, 42, 26, C(0xF08A5A));
                    Eyes(c, 36, 58, 0.1f, 7); c.Arc(70, 64, 14, 110, 250, 3, C(0xD0632A)); break;
                case "water-balloon":
                    c.Polygon(C(0x2A90B0), new Vector2(58, 22), new Vector2(70, 22), new Vector2(64, 32));
                    c.Ball(64, 72, 40, 44, C(0x6ED0E0)); break;
                case "banana-peel":
                    c.Polygon(C(0xC8A010), new Vector2(64, 70), new Vector2(18, 108), new Vector2(34, 74));
                    c.Polygon(C(0xC8A010), new Vector2(64, 70), new Vector2(110, 108), new Vector2(94, 74));
                    c.Polygon(C(0xF5DC4A), new Vector2(64, 70), new Vector2(24, 100), new Vector2(38, 76));
                    c.Polygon(C(0xF5DC4A), new Vector2(64, 70), new Vector2(104, 100), new Vector2(90, 76));
                    c.Ball(64, 54, 18, 26, C(0xF5DC4A));
                    c.RoundRect(60, 20, 68, 32, 3, C(0x6A5010)); break;
                case "rubber-chicken":
                    c.Ball(64, 80, 30, 34, C(0xF5C542));
                    c.Ball(64, 34, 20, 20, C(0xF5C542));
                    c.Ball(64, 12, 6, 7, C(0xE04040), 2);
                    c.Polygon(C(0xF08A24), new Vector2(80, 32), new Vector2(98, 38), new Vector2(80, 42));
                    Eyes(c, 62, 30, 0.1f, 5); break;
                case "kibble-bag":
                    c.RoundRect(22, 26, 106, 112, 14, C(0x8A5A34));
                    c.RoundRect(26, 30, 102, 108, 11, C(0xB07A4E));
                    c.RoundRect(34, 54, 94, 92, 8, C(0xF2E0B8));
                    for (int i = 0; i < 6; i++) c.Circle(44 + (i % 3) * 20, 66 + (i / 3) * 14, 5, C(0x7A4A24));
                    c.Line(30, 30, 98, 30, 5, C(0x6A4020)); break;
                case "mud-ball":
                    c.Ball(64, 66, 44, 40, C(0x8A6A4A));
                    c.Circle(46, 56, 8, C(0x6A4E32)); c.Circle(78, 74, 10, C(0x6A4E32)); c.Circle(60, 86, 6, C(0x6A4E32)); break;
                case "rope-knot":
                    c.Arc(64, 64, 34, 0, 360, 14, C(0x8A6A40));
                    c.Arc(64, 64, 34, 0, 360, 9, C(0xC99A6B));
                    c.Ball(64, 30, 14, 12, C(0xC99A6B), 3);
                    c.Line(58, 40, 50, 60, 7, C(0xC99A6B)); c.Line(70, 40, 78, 60, 7, C(0xC99A6B)); break;
                case "treat-jar":
                    c.RoundRect(28, 30, 100, 114, 14, C(0x7A9AB0));
                    c.RoundRect(32, 34, 96, 110, 11, new Color(0.78f, 0.9f, 0.97f, 1f));
                    for (int i = 0; i < 5; i++) c.Circle(46 + (i % 3) * 18, 92 - (i / 3) * 18, 7, i % 2 == 0 ? C(0xD9A47A) : C(0xC68BD9));
                    c.RoundRect(24, 16, 104, 34, 6, C(0xC68BD9));
                    c.Polygon(new Color(1, 1, 1, 0.6f), new Vector2(38, 42), new Vector2(48, 42), new Vector2(38, 70)); break;
                default:
                    c.Ball(64, 64, 40, 40, C(0x9A9A9A)); break;
            }
            return c.ToSprite("item-" + id);
        }

        // ---------- Doggo ----------

        /// <summary>0 idle, 1 crouch (wind-up), 2 throw (mouth open, tongue).</summary>
        public static Sprite Doggo(int frame)
        {
            if (frame >= 0 && frame < DoggoByFrame.Length && DoggoByFrame[frame] != null) return DoggoByFrame[frame];
            var s = DoggoSlow(frame);
            if (frame >= 0 && frame < DoggoByFrame.Length) DoggoByFrame[frame] = s;
            return s;
        }

        static Sprite DrawDoggo(int frame)
        {
            var c = new Canvas32(192, 192);
            var fur = C(0xC08A54);
            float headY = frame == 1 ? 104 : 92;
            c.Ball(96, 150, 50, 34, fur);
            c.Ellipse(96, 162, 30, 18, C(0xF2DCC0));
            c.Ball(48, headY - 4, 18, 36, C(0x7A4E2A));
            c.Ball(144, headY - 4, 18, 36, C(0x7A4E2A));
            c.Ball(96, headY, 56, 50, fur);
            c.Ellipse(96, headY + 24, 30, 22, C(0xF2DCC0));
            c.Ellipse(96, headY + 12, 10, 7, Ink);
            Eyes(c, 96, headY - 10, 20, frame == 1 ? 7 : 10);
            if (frame == 2)
            {
                c.Ellipse(96, headY + 36, 14, 12, Ink);
                c.Ellipse(96, headY + 42, 9, 8, C(0xF07080));
            }
            else
            {
                c.Arc(88, headY + 22, 8, 20, 160, 3, Ink);
                c.Arc(104, headY + 22, 8, 20, 160, 3, Ink);
            }
            return c.ToSprite("doggo-" + frame);
        }

        /// <summary>White silhouette of an enemy (same alpha) for hit flashes.</summary>
        public static Sprite Silhouette(char code)
        {
            if (code < 128 && SilhouetteByCode[code] != null) return SilhouetteByCode[code];
            var s = MakeSilhouette(code);
            if (code < 128) SilhouetteByCode[code] = s;
            return s;
        }

        static Sprite MakeSilhouette(char code) => Cached("silhouette-" + code, () =>
        {
            var src = Enemy(code).texture;
            var px = src.GetPixels32();
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, px[i].a);
            var tex = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, src.width, src.height), new Vector2(0.5f, 0.5f), 100f);
        });

        // ---------- effects ----------

        public static Sprite Shadow => _shadow != null ? _shadow : _shadow = Cached("shadow", () =>
        {
            var c = new Canvas32(64, 64);
            c.Soft(32, 32, 31, new Color(0, 0, 0, 0.55f));
            return c.ToSprite("shadow");
        });

        /// <summary>M51: the enemies' ground shadow, solid in the middle (its strength comes from EffectColors).</summary>
        public static Sprite EnemyShadow => _enemyShadow != null ? _enemyShadow : _enemyShadow = Cached("enemy-shadow", () =>
        {
            // Square canvas so the round blob is never clipped flat; the Image stretches it into a ground ellipse.
            var c = new Canvas32(64, 64);
            c.Blob(32, 32, 31, new Color(0, 0, 0, 1f), 0.35f);
            return c.ToSprite("enemy-shadow");
        });
        static Sprite _enemyShadow;

        public static Sprite Particle => _particle != null ? _particle : _particle = Cached("particle", () =>
        {
            var c = new Canvas32(32, 32);
            c.Soft(16, 16, 16, Color.white);
            return c.ToSprite("particle");
        });

        static Sprite _spark;
        /// <summary>White four-point impact star with a soft core (tinted per hit).</summary>
        public static Sprite Spark => _spark != null ? _spark : _spark = Cached("spark", () =>
        {
            var c = new Canvas32(64, 64);
            // Dark rim first (survives the tint), so the star reads on white ice and pale slimes too.
            var rim = new Color(0.18f, 0.1f, 0.04f, 0.85f);
            c.Polygon(rim, new Vector2(32, 0), new Vector2(39, 25), new Vector2(64, 32), new Vector2(39, 39),
                new Vector2(32, 64), new Vector2(25, 39), new Vector2(0, 32), new Vector2(25, 25));
            c.Soft(32, 32, 17, new Color(1f, 1f, 1f, 0.8f));
            c.Polygon(Color.white, new Vector2(32, 5), new Vector2(36, 28), new Vector2(59, 32), new Vector2(36, 36),
                new Vector2(32, 59), new Vector2(28, 36), new Vector2(5, 32), new Vector2(28, 28));
            return c.ToSprite("spark");
        });

        static readonly Sprite[] _statIcons = new Sprite[4];

        /// <summary>
        /// M7c bag-stat icons: 0 damage (paw-pommel sword), 1 speed (lightning), 2 crit (gold star), 3 anti-air (up arrow).
        /// Dark rim under a bright fill so they read on the wooden stats bar.
        /// </summary>
        public static Sprite StatIcon(int kind) =>
            _statIcons[kind] != null ? _statIcons[kind] : _statIcons[kind] = Cached("stat" + kind, () =>
            {
                var c = new Canvas32(64, 64);
                var rim = new Color(0.22f, 0.12f, 0.05f, 1f);
                switch (kind)
                {
                    case 0: // sword, blade up-right
                        c.Polygon(rim, new Vector2(52, 4), new Vector2(60, 12), new Vector2(26, 46), new Vector2(18, 38));
                        c.Polygon(new Color(0.88f, 0.92f, 0.98f, 1f), new Vector2(52, 8), new Vector2(56, 12), new Vector2(26, 42), new Vector2(22, 38));
                        c.Polygon(rim, new Vector2(10, 34), new Vector2(30, 54), new Vector2(26, 58), new Vector2(6, 38));
                        c.Polygon(new Color(0.95f, 0.7f, 0.2f, 1f), new Vector2(11, 37), new Vector2(27, 53), new Vector2(26, 55), new Vector2(9, 38));
                        c.Circle(10, 54, 7, rim);
                        c.Circle(10, 54, 4.5f, new Color(0.95f, 0.7f, 0.2f, 1f));
                        break;
                    case 1: // lightning
                        c.Polygon(rim, new Vector2(38, 2), new Vector2(12, 36), new Vector2(30, 36), new Vector2(22, 62), new Vector2(54, 24), new Vector2(35, 24), new Vector2(46, 2));
                        c.Polygon(new Color(1f, 0.85f, 0.2f, 1f), new Vector2(38, 6), new Vector2(17, 33), new Vector2(34, 33), new Vector2(27, 54), new Vector2(49, 27), new Vector2(31, 27), new Vector2(41, 6));
                        break;
                    case 2: // crit star
                        c.Polygon(rim, new Vector2(32, 0), new Vector2(41, 22), new Vector2(64, 24), new Vector2(46, 39), new Vector2(52, 63), new Vector2(32, 50), new Vector2(12, 63), new Vector2(18, 39), new Vector2(0, 24), new Vector2(23, 22));
                        c.Polygon(new Color(1f, 0.62f, 0.15f, 1f), new Vector2(32, 6), new Vector2(39, 25), new Vector2(58, 27), new Vector2(43, 39), new Vector2(48, 57), new Vector2(32, 46), new Vector2(16, 57), new Vector2(21, 39), new Vector2(6, 27), new Vector2(25, 25));
                        break;
                    default: // anti-air: up arrow with a wing stroke
                        c.Polygon(rim, new Vector2(32, 2), new Vector2(58, 30), new Vector2(42, 30), new Vector2(42, 62), new Vector2(22, 62), new Vector2(22, 30), new Vector2(6, 30));
                        c.Polygon(new Color(0.45f, 0.78f, 1f, 1f), new Vector2(32, 7), new Vector2(52, 27), new Vector2(38, 27), new Vector2(38, 58), new Vector2(26, 58), new Vector2(26, 27), new Vector2(12, 27));
                        break;
                }
                return c.ToSprite("stat" + kind);
            });

        static Sprite _motion;

        /// <summary>M12 Settings "Reduce Motion" row: a ball with three speed lines, in the kit's brown.</summary>
        public static Sprite MotionIcon => _motion != null ? _motion : _motion = Cached("motion-icon", () =>
        {
            var c = new Canvas32(64, 64);
            var ink = new Color(0.35f, 0.2f, 0.09f, 1f);
            c.Circle(42, 32, 15, ink);
            c.Circle(42, 32, 10, new Color(0.96f, 0.62f, 0.25f, 1f));
            for (int i = 0; i < 3; i++)
            {
                float y = 20 + i * 12, len = i == 1 ? 22 : 16;
                c.Polygon(ink, new Vector2(22 - len, y - 2.5f), new Vector2(22, y - 2.5f), new Vector2(22, y + 2.5f), new Vector2(22 - len, y + 2.5f));
            }
            return c.ToSprite("motion-icon");
        });

        static Sprite _statusStrip;
        static readonly Sprite[] _status = new Sprite[5];

        /// <summary>
        /// All four status badges side by side (M7 C2), in <see cref="EnemyLook.Status"/> order from Control: rope loop =
        /// tied, down arrow = weakened, flame = burning, snowflake = slowed. One texture so an enemy's badge changes by
        /// moving its UV window (RawImage.uvRect), never by swapping sprites mid-battle (that allocated: player GC gate).
        /// </summary>
        public static Sprite StatusStrip => _statusStrip != null ? _statusStrip : _statusStrip = Cached("status-strip", () =>
        {
            var c = new Canvas32(192, 48, 2f);
            for (var s = EnemyLook.Status.Control; s <= EnemyLook.Status.Slow; s++) DrawStatus(c, s, 48f * ((int)s - 1));
            return c.ToSprite("status-strip");
        });

        /// <summary>UV window of one badge in <see cref="StatusStrip"/>.</summary>
        public static Rect StatusUv(EnemyLook.Status s) =>
            s == EnemyLook.Status.None ? new Rect(0f, 0f, 0.25f, 1f) : new Rect(((int)s - 1) * 0.25f, 0f, 0.25f, 1f);

        /// <summary>One badge cut from the strip (tests, previews); null for no status.</summary>
        public static Sprite StatusIcon(EnemyLook.Status s)
        {
            if (s == EnemyLook.Status.None) return null;
            int i = (int)s;
            if (_status[i] != null) return _status[i];
            var tex = StatusStrip.texture;
            var uv = StatusUv(s);
            return _status[i] = Sprite.Create(tex, new Rect(uv.x * tex.width, 0f, uv.width * tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        }

        static void DrawStatus(Canvas32 c, EnemyLook.Status s, float ox)
        {
            var w = Color.white;
            c.Ball(ox + 24, 24, 21, 21, EnemyLook.StatusColor(s), 3f);
            switch (s)
            {
                case EnemyLook.Status.Control: // rope loop: two rings
                    c.Arc(ox + 20, 24, 9, 0, 360, 4f, w);
                    c.Arc(ox + 29, 24, 9, 0, 360, 4f, w);
                    break;
                case EnemyLook.Status.Weaken: // down arrow
                    c.RoundRect(ox + 20, 11, ox + 28, 27, 2, w);
                    c.Polygon(w, new Vector2(ox + 13, 25), new Vector2(ox + 35, 25), new Vector2(ox + 24, 38));
                    break;
                case EnemyLook.Status.Dot: // flame
                    c.Polygon(new Color(1f, 0.85f, 0.4f, 1f), new Vector2(ox + 24, 8), new Vector2(ox + 33, 24), new Vector2(ox + 32, 34),
                        new Vector2(ox + 24, 39), new Vector2(ox + 16, 34), new Vector2(ox + 15, 24));
                    c.Circle(ox + 24, 31, 5, w);
                    break;
                case EnemyLook.Status.Slow: // snowflake: three crossed bars
                    c.Line(ox + 24, 10, ox + 24, 38, 3.5f, w);
                    c.Line(ox + 12, 17, ox + 36, 31, 3.5f, w);
                    c.Line(ox + 12, 31, ox + 36, 17, 3.5f, w);
                    c.Circle(ox + 24, 24, 4, w);
                    break;
            }
        }
    }
}
