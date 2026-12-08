using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// Pooled impact stars (UI space, y down): a hit pops a star that grows, spins a little and fades in ~0.14 s.
    /// Sparkles (small stars that drift up) dress kills. Oldest star is recycled; nothing allocates while playing.
    /// </summary>
    public sealed class ImpactPool : MonoBehaviour
    {
        Image[] _stars;
        Vector2[] _pos, _vel;
        float[] _age, _life, _size, _spin;
        int _next;

        public int Capacity => _stars.Length;
        public int ActiveCount { get { int n = 0; for (int i = 0; i < _age.Length; i++) if (_age[i] < _life[i]) n++; return n; } }
        /// <summary>Size of the most recent star (tests: crits pop bigger).</summary>
        public float LastSize { get; private set; }

        public static ImpactPool Create(Transform parent, int capacity = 32)
        {
            var rt = UiFactory.Rect("Impacts", parent);
            UiFactory.Stretch(rt);
            rt.pivot = new Vector2(0f, 1f);
            var p = rt.gameObject.AddComponent<ImpactPool>();
            p._stars = new Image[capacity];
            p._pos = new Vector2[capacity];
            p._vel = new Vector2[capacity];
            p._age = new float[capacity];
            p._life = new float[capacity];
            p._size = new float[capacity];
            p._spin = new float[capacity];
            for (int i = 0; i < capacity; i++)
            {
                var img = UiFactory.Image($"S{i}", rt, Color.white);
                img.sprite = ProceduralArt.Spark;
                img.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                img.gameObject.SetActive(false);
                p._stars[i] = img;
                p._age[i] = p._life[i] = 1f;
            }
            return p;
        }

        /// <summary>Impact star at a hit: grows from 40% to full while fading.</summary>
        public void Hit(Vector2 at, Color color, float size, float life = 0.14f) => Spawn(at, Vector2.zero, color, size, life);

        /// <summary>Small stars that pop out and float up (kills).</summary>
        public void Sparkle(Vector2 at, Color color, int count, float size)
        {
            for (int k = 0; k < count; k++)
            {
                float a = Mathf.PI * (0.15f + 0.7f * (k + 0.5f) / count); // fan upwards
                Spawn(at, new Vector2(Mathf.Cos(a) * 140f, -Mathf.Sin(a) * 220f), color, size, 0.4f);
            }
        }

        void Spawn(Vector2 at, Vector2 vel, Color color, float size, float life)
        {
            int i = _next;
            _next = (_next + 1) % _stars.Length;
            _pos[i] = at;
            _vel[i] = vel;
            _age[i] = 0f;
            _life[i] = life;
            _size[i] = size;
            _spin[i] = (i % 2 == 0 ? 1f : -1f) * (90f + 30f * (i % 3));
            _stars[i].color = color;
            if (!_stars[i].gameObject.activeSelf) _stars[i].gameObject.SetActive(true);
            LastSize = size;
            Place(i);
        }

        public void Clear()
        {
            for (int i = 0; i < _stars.Length; i++) { _age[i] = _life[i]; _stars[i].gameObject.SetActive(false); }
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < _stars.Length; i++)
            {
                if (_age[i] >= _life[i]) continue;
                _age[i] += dt;
                if (_age[i] >= _life[i]) { _stars[i].gameObject.SetActive(false); continue; }
                _pos[i] += _vel[i] * dt;
                _vel[i] *= 1f - 3f * dt;
                Place(i);
            }
        }

        void Place(int i)
        {
            float k = _age[i] / _life[i];
            float s = _size[i] * (0.4f + 0.8f * Ease.OutCubic(Mathf.Min(1f, k * 2f)));
            var c = _stars[i].color;
            c.a = 1f - k * k;
            _stars[i].color = c;
            var rt = _stars[i].rectTransform;
            rt.anchoredPosition = new Vector2(_pos[i].x, -_pos[i].y);
            rt.sizeDelta = new Vector2(s, s);
            rt.localEulerAngles = new Vector3(0f, 0f, _spin[i] * _age[i]);
        }
    }
}
