using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Presentation
{
    /// <summary>Victory confetti (M7 A10): pooled paper bits that burst up from the bottom corners, tumble and fall.</summary>
    public sealed class Confetti : MonoBehaviour
    {
        const int Count = 48;
        const float Life = 2.6f, Gravity = 900f;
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
                img.rectTransform.sizeDelta = new Vector2(14f + (i % 3) * 4f, 22f + (i % 4) * 4f);
                img.gameObject.SetActive(false);
                c._bits[i] = img;
            }
            return c;
        }

        /// <summary>Bursts from both bottom corners of a width × height area (this layer's space, y down).</summary>
        public void Play(float width, float height)
        {
            if (Juice.ReduceMotion) return;
            _age = 0f;
            for (int i = 0; i < Count; i++)
            {
                bool left = i % 2 == 0;
                float spread = (i * 37 % 100) / 100f; // deterministic variety, no Random
                _pos[i] = new Vector2(left ? width * 0.05f : width * 0.95f, height * 0.85f);
                float vx = (left ? 1f : -1f) * (220f + 380f * spread);
                float vy = -(1100f + 600f * ((i * 53 % 100) / 100f)); // up (y down)
                _vel[i] = new Vector2(vx, vy);
                _spin[i] = (i % 2 == 0 ? 1f : -1f) * (240f + 360f * spread);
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
                _vel[i] *= 1f - 0.9f * dt; // paper drag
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
