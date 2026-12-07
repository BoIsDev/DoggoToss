using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Presentation
{
    /// <summary>Pooled rising numbers/labels (damage, CRIT, DODGE, heal, leak). No allocations after creation.</summary>
    public sealed class FloatingTextPool : MonoBehaviour
    {
        const int Size = 32;
        const float Life = 0.7f;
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
                pool._texts[i].gameObject.SetActive(false);
                pool._age[i] = Life;
            }
            return pool;
        }

        public void Spawn(string text, Vector2 at, Color color, int fontSize)
        {
            int i = _next;
            _next = (_next + 1) % Size;
            var t = _texts[i];
            t.text = text;
            t.color = color;
            t.fontSize = fontSize;
            _origin[i] = at;
            _age[i] = 0f;
            t.gameObject.SetActive(true);
            Place(i);
        }

        public void Clear()
        {
            for (int i = 0; i < Size; i++) { _age[i] = Life; _texts[i].gameObject.SetActive(false); }
        }

        void Update()
        {
            for (int i = 0; i < Size; i++)
            {
                if (_age[i] >= Life) continue;
                _age[i] += Time.unscaledDeltaTime;
                if (_age[i] >= Life) { _texts[i].gameObject.SetActive(false); continue; }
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
