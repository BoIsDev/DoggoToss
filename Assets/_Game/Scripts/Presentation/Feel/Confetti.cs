using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Presentation
{
    /// <summary>Victory confetti (M7 A10): pooled paper bits that rain down over the whole screen from above, tumbling and drifting.</summary>
    public sealed class Confetti : MonoBehaviour
    {
        const int Count = 100;
        const float Life = 3.4f, Gravity = 520f;
        static readonly Color32[] Colors =
        {
            new Color32(0xFF, 0x6B, 0x6B, 0xFF), new Color32(0xFF, 0xD1, 0x4A, 0xFF), new Color32(0x6B, 0xCB, 0x77, 0xFF),
            new Color32(0x4D, 0x96, 0xFF, 0xFF), new Color32(0xC7, 0x7D, 0xFF, 0xFF), new Color32(0xFF, 0x9F, 0x43, 0xFF),
        };
        readonly Image[] _bits = new Image[Count];
        readonly Vector2[] _pos = new Vector2[Count], _vel = new Vector2[Count];
        readonly float[] _spin = new float[Count];
        float _age = Life;

        public bool Playing => _age < Life;
        public int ActiveCount { get { int n = 0; foreach (var b in _bits) if (b.gameObject.activeSelf) n++; return n; } }

        public static Confetti Create(Transform parent)
        {
            var rt = UiFactory.Rect("Confetti", parent);
            UiFactory.Stretch(rt);
            rt.pivot = new Vector2(0f, 1f);
            var c = rt.gameObject.AddComponent<Confetti>();
            for (int i = 0; i < Count; i++)
            {
                var img = UiFactory.Image($"Bit{i}", rt, Colors[i % Colors.Length]);
                img.raycastTarget = false;
                img.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                img.rectTransform.sizeDelta = new Vector2(18f + (i % 3) * 4f, 28f + (i % 4) * 4f);
                img.gameObject.SetActive(false);
                c._bits[i] = img;
            }
            return c;
        }

        /// <summary>Rains over a width × height area (this layer's space, y down): bits start above the top edge, staggered.</summary>
        public void Play(float width, float height)
        {
            if (Juice.ReduceMotion) return;
            _age = 0f;
            for (int i = 0; i < Count; i++)
            {
                float a = (i * 37 % 100) / 100f, b = (i * 53 % 100) / 100f; // deterministic variety, no Random
                // Spread across the whole width; start just above the top (up to 0.3h) so the screen fills within a second.
                _pos[i] = new Vector2(width * (0.03f + 0.94f * ((i * 61 % Count) + a) / Count), -30f - height * 0.3f * b);
                _vel[i] = new Vector2((a - 0.5f) * 240f, 380f + 260f * b);
                _spin[i] = (i % 2 == 0 ? 1f : -1f) * (180f + 300f * a);
                _bits[i].gameObject.SetActive(true);
                var c = _bits[i].color; c.a = 1f; _bits[i].color = c;
            }
            transform.SetAsLastSibling();
            Step(0f);
        }

        public void Stop()
        {
            _age = Life;
            foreach (var b in _bits) b.gameObject.SetActive(false);
        }

        void Update()
        {
            if (_age >= Life) return;
            float dt = Time.unscaledDeltaTime;
            _age += dt;
            if (_age >= Life) { Stop(); return; }
            Step(dt);
        }

        void Step(float dt)
        {
            float fade = Mathf.Clamp01((Life - _age) / 0.6f);
            for (int i = 0; i < Count; i++)
            {
                _vel[i].y += Gravity * dt;
                _vel[i] *= 1f - 1.4f * dt; // paper drag: settles into a flutter-fall
                _vel[i].x += Mathf.Sin(_age * 3f + i) * 160f * dt; // side-to-side drift
                _pos[i] += _vel[i] * dt;
                var rt = _bits[i].rectTransform;
                rt.anchoredPosition = new Vector2(_pos[i].x, -_pos[i].y);
                rt.localEulerAngles = new Vector3(0f, 0f, _spin[i] * _age);
                // Flutter: the bit turns edge-on and back.
                rt.localScale = new Vector3(Mathf.Cos(_age * (6f + i % 5)), 1f, 1f);
                var c = _bits[i].color; c.a = fade; _bits[i].color = c;
            }
        }
    }
}
