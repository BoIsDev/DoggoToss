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
        const float MergeWindow = 0.3f;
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
                var o = pool._texts[i].gameObject.AddComponent<UnityEngine.UI.Outline>();
                o.effectColor = new Color32(0xFF, 0xF8, 0xE8, 0xFF);
                o.effectDistance = new Vector2(3f, -3f);
                pool._age[i] = Life;
            }
            return pool;
        }

        public void ShowHit(int enemyId, int amount, bool crit, Vector2 at)
        {
            var n = _hits.Add(enemyId, amount, crit, Time.unscaledTime);
            // Neighbours in a crowd get their own column (−2..+2 × 28 px, interleaved by enemy id so consecutive
            // spawns land far apart): "75" and "26" never fuse into "7526".
            at.x += ((((enemyId * 3) % 5) + 5) % 5 - 2) * 28f;
            at.y += ((((enemyId * 7) % 3) + 3) % 3 - 1) * 26f; // overlapping bodies also split by row (15 slots)
            Show(n.Slot, n.Crit ? NumberText.Crit(n.Total) : NumberText.Plain(n.Total),
                n.Crit ? (Color)new Color32(0xFF, 0x7A, 0x00, 0xFF) : (Color)new Color32(0x9E, 0x60, 0x40, 0xFF), n.Crit ? 40 : 32, at);
        }

        public void Spawn(string text, Vector2 at, Color color, int fontSize)
        {
            int i = HitSlots + _next;
            _next = (_next + 1) % (Size - HitSlots);
            Show(i, text, color, fontSize, at);
        }

        void Show(int i, string text, Color color, int fontSize, Vector2 at)
        {
            var t = _texts[i];
            t.text = text;
            t.color = color;
            t.fontSize = fontSize;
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
                Place(i);
            }
        }

        void Place(int i)
        {
            float k = _age[i] / Life;
            var c = _texts[i].color;
            c.a = 1f - k * k;
            _texts[i].color = c;
            UiFactory.Place((RectTransform)_texts[i].transform, _origin[i].x - 100, _origin[i].y - 30 - 50 * k, 200, 60);
        }
    }
}
