using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Presentation
{
    /// <summary>Pooled soft-dot particles for poofs and bursts (UI space, y down). Oldest particle is recycled.</summary>
    public sealed class ParticleBurst : MonoBehaviour
    {
        const float Life = 0.45f;
        Image[] _dots;
        Vector2[] _pos, _vel;
        float[] _age;
        int _next;

        public int Capacity => _dots.Length;
        public int ActiveCount { get { int n = 0; for (int i = 0; i < _age.Length; i++) if (_age[i] < Life) n++; return n; } }

        public static ParticleBurst Create(Transform parent, int capacity = 64)
        {
            var rt = UiFactory.Rect("Particles", parent);
            UiFactory.Stretch(rt);
            rt.pivot = new Vector2(0f, 1f);
            var p = rt.gameObject.AddComponent<ParticleBurst>();
            p._dots = new Image[capacity];
            p._pos = new Vector2[capacity];
            p._vel = new Vector2[capacity];
            p._age = new float[capacity];
            for (int i = 0; i < capacity; i++)
            {
                p._dots[i] = UiFactory.Image($"D{i}", rt, Color.white);
                p._dots[i].sprite = ProceduralArt.Particle;
                p._dots[i].gameObject.SetActive(false);
                p._age[i] = Life;
            }
            return p;
        }

        public void Burst(Vector2 at, Color color, int count, float speed = 260f)
        {
            for (int k = 0; k < count; k++)
            {
                int i = _next;
                _next = (_next + 1) % _dots.Length;
                float a = (k + 0.37f * (i % 7)) / count * Mathf.PI * 2f;
                _pos[i] = at;
                _vel[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * speed * (0.6f + 0.4f * ((i * 37) % 10) / 10f);
                _age[i] = 0f;
                _dots[i].color = color;
                _dots[i].gameObject.SetActive(true);
            }
        }

        public void Clear()
        {
            for (int i = 0; i < _dots.Length; i++) { _age[i] = Life; _dots[i].gameObject.SetActive(false); }
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < _dots.Length; i++)
            {
                if (_age[i] >= Life) continue;
                _age[i] += dt;
                if (_age[i] >= Life) { _dots[i].gameObject.SetActive(false); continue; }
                _vel[i] *= 1f - 4f * dt;
                _pos[i] += _vel[i] * dt;
                float k = _age[i] / Life;
                float size = Mathf.Lerp(26f, 6f, k);
                var c = _dots[i].color;
                c.a = 1f - k;
                _dots[i].color = c;
                UiFactory.Place((RectTransform)_dots[i].transform, _pos[i].x - size / 2f, _pos[i].y - size / 2f, size, size);
            }
        }
    }
}
