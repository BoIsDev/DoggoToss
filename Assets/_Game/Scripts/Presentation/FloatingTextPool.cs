using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// Pooled rising labels. Slots [0, HitSlots) show merged per-enemy damage (HitNumberStack); the rest are
    /// round-robin for DODGE/heal/leak.
    /// </summary>
    public sealed class FloatingTextPool : MonoBehaviour
    {
        const int Size = 32;
        const int HitSlots = 24;
        const float Life = 0.7f;
        const float MergeWindow = 0.5f;
        /// <summary>M32 (review: numbers piled up): at most this many plain hit numbers live at once; crits always show.</summary>
        public const int MaxLiveHits = 8;
        /// <summary>Air between stacked labels: crits pop to 1.45× for a moment, so touching boxes still read as one blob.</summary>
        const float Gap = 8f;
        /// <summary>Labels never rise into the HUD and the DEV/speed row under it (Mac playtest 2).</summary>
        public const float MinTop = LayoutMath.HudHeight + 50f;
        /// <summary>Extra top limit (field units, y down) while something sits in the sky — the boss banner (M12c).</summary>
        public float Ceiling
        {
            get => _ceiling;
            set { _ceiling = value; if (value > 0f) ClearAboveCeiling(); }
        }
        float _ceiling;

        /// <summary>M32 (review: "CRIT 154" over the boss banner): labels already up when the banner comes are cleared.</summary>
        void ClearAboveCeiling()
        {
            for (int i = 0; i < Size; i++)
                if (_age[i] < Life && _texts[i].text.Length > 0 && Box(i).yMin < _ceiling) { _age[i] = Life; _texts[i].text = ""; }
        }

        /// <summary>How far a label rises over its life.</summary>
        const float Rise = 50f;
        /// <summary>Hit and crit number sizes (M7 A8: bigger, crits clearly bigger).</summary>
        public const int HitSize = 36, CritSize = 48;
        readonly bool[] _pop = new bool[Size];
        readonly HitNumberStack _hits = new HitNumberStack(HitSlots, MergeWindow);
        readonly Text[] _texts = new Text[Size];
        readonly float[] _age = new float[Size];
        readonly Vector2[] _origin = new Vector2[Size];
        int _next;

        public static FloatingTextPool Create(Transform parent)
        {
            var rt = UiFactory.Rect("FloatingText", parent);
            UiFactory.Stretch(rt);
            rt.pivot = new Vector2(0f, 1f);
            var pool = rt.gameObject.AddComponent<FloatingTextPool>();
            for (int i = 0; i < Size; i++)
            {
                pool._texts[i] = UiFactory.Text($"T{i}", rt, "", 30, TextAnchor.MiddleCenter, Color.white);
                // Popups stay active and blank when idle: toggling Text on/off re-registers it with the canvas and
                // font tracker, which allocates when many appear in one frame (a water splash hitting 16 enemies).
                pool._texts[i].text = "";
                // Demo style: bold brown numbers with a light outline so they read over sky and grass.
                pool._texts[i].fontStyle = FontStyle.Bold;
                pool._texts[i].horizontalOverflow = HorizontalWrapMode.Overflow; // "CRIT 224" never wraps
                pool._texts[i].rectTransform.pivot = new Vector2(0.5f, 0.5f);
                var o = pool._texts[i].gameObject.AddComponent<UnityEngine.UI.Outline>();
                // M7 A8: dark, thick outline so light numbers read over sky, grass and enemies alike.
                o.effectColor = new Color32(0x2E, 0x1A, 0x0C, 0xFF);
                o.effectDistance = new Vector2(3.5f, -3.5f);
                pool._age[i] = Life;
            }
            return pool;
        }

        public void ShowHit(int enemyId, int amount, bool crit, Vector2 at)
        {
            if (!crit && LiveHits() >= MaxLiveHits && !_hits.WouldMerge(enemyId, Time.unscaledTime)) return;
            var n = _hits.Add(enemyId, amount, crit, Time.unscaledTime);
            // Neighbours in a crowd get their own column (−2..+2 × 28 px, interleaved by enemy id so consecutive
            // spawns land far apart): "75" and "26" never fuse into "7526".
            at.x += ((((enemyId * 3) % 5) + 5) % 5 - 2) * 28f;
            at.y += ((((enemyId * 7) % 3) + 3) % 3 - 1) * 26f; // overlapping bodies also split by row (15 slots)
            string text = n.Crit ? NumberText.Crit(n.Total) : NumberText.Plain(n.Total);
            int size = n.Crit ? CritSize : HitSize;
            // A merged total stays where it was; a new number steps up past any live one it would cover
            // ("CRIT 224" landing on "8" when two enemies stand together).
            // A merged total grows ("46" → "CRIT 97") and pops 1.45×, so it is re-checked against its neighbours too.
            float pop = n.Crit && !Juice.ReduceMotion ? 1.45f : 1f;
            var from = n.Merged && _age[n.Slot] < Life ? _origin[n.Slot] : ClampToField(at, text, size, n.Crit);
            _texts[n.Slot].text = ""; // its old box must not push itself
            at = ClearSpot(n.Slot, from, Width(text, size) * pop, size * pop);
            Show(n.Slot, text, n.Crit ? (Color)new Color32(0xFF, 0xC4, 0x20, 0xFF) : Color.white, size, at);
            _pop[n.Slot] = n.Crit && !Juice.ReduceMotion; // crits bounce
        }

        /// <summary>Rough rendered width of a bold number: no text layout (it allocates) on the battle hot path.</summary>
        static float Width(string text, int size) => text.Length * size * 0.62f;

        /// <summary>
        /// Where a label of size (w, h) wanted at <paramref name="at"/> overlaps no live label: the spot itself, then
        /// a row up at a time (never into the HUD), then a row down, then a column either side, then those columns' rows.
        /// </summary>
        Vector2 ClearSpot(int self, Vector2 at, float w, float h)
        {
            float step = h + Gap;
            at = Inside(at, w, h);
            for (int k = 0; k < 13; k++)
            {
                Vector2 c = at;
                if (k >= 1 && k <= 4) { c.y = at.y - k * step; if (c.y < MinTop + Rise + h / 2f) continue; }
                else if (k >= 5 && k <= 8) c.y = at.y + (k - 4) * step;
                else if (k >= 9) c.x = at.x + ((k & 1) == 1 ? 1f : -1f) * (w + Gap) * ((k - 7) / 2);
                c = Inside(c, w, h);
                if (Free(self, c, w, h)) return c;
            }
            // A narrow (portrait) field clamps the side columns back onto the middle one: try each column's rows too,
            // nearest first, before giving up on a free spot.
            for (int n = 1; n <= 3; n++)
                for (int a = 1; a <= 4; a++)
                    for (int k = 0; k < 4; k++)
                    {
                        float side = (k & 1) == 0 ? 1f : -1f, row = k < 2 ? -a : a; // up first, like the plain rows
                        var c = new Vector2(at.x + side * n * (w + Gap), at.y + row * step);
                        if (row < 0f && c.y < MinTop + Rise + h / 2f) continue;
                        c = Inside(c, w, h);
                        if (Free(self, c, w, h)) return c;
                    }
            return at;
        }

        /// <summary>
        /// Keeps a label of size (w, h) on the field for its whole life: under the HUD/DEV row even after it rises,
        /// above the field's bottom edge, clear of the sides.
        /// </summary>
        Vector2 Inside(Vector2 at, float w, float h)
        {
            var r = ((RectTransform)transform).rect;
            float half = w / 2f + 10f;
            if (r.width > 2f * half) at.x = Mathf.Clamp(at.x, half, r.width - half);
            float top = Mathf.Max(MinTop, Ceiling) + Rise + h / 2f, bottom = r.height - h / 2f - 4f;
            at.y = bottom > top ? Mathf.Clamp(at.y, top, bottom) : top;
            return at;
        }

        bool Free(int self, Vector2 at, float w, float h)
        {
            for (int j = 0; j < Size; j++) // words (SQUEAK!, DODGE) too, not only numbers
            {
                if (j == self || _age[j] >= Life || _texts[j].text.Length == 0) continue;
                var b = Box(j);
                if (Mathf.Abs(b.center.x - at.x) * 2f < b.width + w + 2f * Gap && Mathf.Abs(b.center.y - at.y) * 2f < b.height + h + 2f * Gap)
                    return false;
            }
            return true;
        }

        /// <summary>Where hit number <paramref name="i"/> is drawn now: centre and the text's rough size.</summary>
        public Rect Box(int i)
        {
            var t = _texts[i];
            float s = PopScale(i); // a popping crit is drawn bigger (from the very frame it is shown)
            float w = Width(t.text, t.fontSize) * s, h = t.fontSize * s;
            float y = _origin[i].y - Rise * (_age[i] / Life);
            return new Rect(_origin[i].x - w / 2f, y - h / 2f, w, h);
        }

        public bool IsLive(int i) => _age[i] < Life && _texts[i].text.Length > 0;

        public int LiveHits()
        {
            int n = 0;
            for (int i = 0; i < HitSlots; i++) if (IsLive(i)) n++;
            return n;
        }
        public const int HitSlotCount = HitSlots;

        /// <summary>M33 (review: DODGE / SQUEAK! fading over the enemies): words sit above the HP bars, live shorter, at most 3.</summary>
        public const int MaxLiveWords = 3;
        public const float WordLift = 46f, WordLife = 0.42f;
        /// <summary>M33: words never sit lower than this (field y, down) — the band over the front lane's heads, so a word in a
        /// crowd floats over the whole crowd instead of on a neighbour's body. 0 = off.</summary>
        public float WordFloor;

        public int LiveWords()
        {
            int n = 0;
            for (int i = HitSlots; i < Size; i++) if (IsLive(i)) n++;
            return n;
        }

        /// <param name="flavor">
        /// M33: flavour words (DODGE, SQUEAK!, SLIP!, TIED!…) lift over the crowd, live shorter, at most 3, and are skipped rather
        /// than stacked. Messages the player needs (IMMUNE, the King's shout, heals, leaks) always show, as before.
        /// </param>
        public void Spawn(string text, Vector2 at, Color color, int fontSize, bool flavor = false)
        {
            if (flavor)
            {
                if (LiveWords() >= MaxLiveWords) return;
                at.y -= WordLift;
                if (WordFloor > 0f) at.y = Mathf.Min(at.y, WordFloor);
            }
            int i = HitSlots + _next;
            _next = (_next + 1) % (Size - HitSlots);
            // Words keep clear of live numbers as well ("SQUEAK!" sat on "CRIT 136" in a crowd).
            var spot = ClearSpot(i, ClampToField(at, text, fontSize, false), Width(text, fontSize), fontSize);
            if (flavor)
            {
                _texts[i].text = ""; // this slot's old word must not block itself
                if (!Free(i, spot, Width(text, fontSize), fontSize)) return; // no room in the sky band: skip rather than stack
                if (WordFloor > 0f && spot.y > WordFloor + 1f) return; // pushed back down onto the bodies: skip it
            }
            Show(i, text, color, fontSize, spot);
            if (flavor) _age[i] = Life - WordLife; // starts part-way through its life: gone sooner
        }

        /// <summary>Keeps the whole label on screen: a crit at the right edge was cut off ("CRIT 90…").</summary>
        /// <summary>Keeps the whole label on screen (a crit at the right edge was cut off: "CRIT 90…").</summary>
        Vector2 ClampToField(Vector2 at, string text, int fontSize, bool pops)
        {
            float k = pops ? 1.45f : 1f;
            return Inside(at, Width(text, fontSize) * k, fontSize * k);
        }

        void Show(int i, string text, Color color, int fontSize, Vector2 at)
        {
            var t = _texts[i];
            _pop[i] = false;
            t.text = text;
            t.color = color;
            t.fontSize = fontSize;
            at = ClampToField(at, text, fontSize, i < HitSlots && fontSize >= CritSize);
            _origin[i] = at;
            _age[i] = 0f;
            Place(i);
        }

        public void Clear()
        {
            _hits.Clear();
            for (int i = 0; i < Size; i++) { _age[i] = Life; _texts[i].text = ""; }
        }

        void Update()
        {
            for (int i = 0; i < Size; i++)
            {
                if (_age[i] >= Life) continue;
                _age[i] += Time.unscaledDeltaTime;
                if (_age[i] >= Life) { _texts[i].text = ""; continue; }
                // M32: a label that rises into the banner's band while it shows is cleared too.
                if (_ceiling > 0f && Box(i).yMin < _ceiling) { _age[i] = Life; _texts[i].text = ""; continue; }
                Place(i);
            }
        }

        float PopScale(int i) => _pop[i] ? 1f + 0.45f * Mathf.Max(0f, 1f - _age[i] / 0.14f) : 1f;

        void Place(int i)
        {
            float k = _age[i] / Life;
            var c = _texts[i].color;
            c.a = 1f - k * k;
            _texts[i].color = c;
            var rt = (RectTransform)_texts[i].transform;
            UiFactory.Place(rt, _origin[i].x, _origin[i].y - Rise * k, 320, 72); // pivot at the centre
            float s = PopScale(i);
            rt.localScale = new Vector3(s, s, 1f);
        }
    }
}
