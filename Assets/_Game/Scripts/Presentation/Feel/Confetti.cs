using UnityEngine;
using UnityEngine.UI;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// Victory confetti (M7 A10): pooled paper bits, tumbling and drifting.
    /// M56 (user's pick "Pháo giấy hai bên", 140 %, "shoot into the middle of the screen, a bit more"): two cannons at the
    /// bottom corners fire the bits up and inward in quick volleys; they burst over the middle, then flutter down.
    /// M56b (user: "spread them out evenly"): each cannon's shots fan over the whole width and height — reach and height
    /// come from two golden-ratio sequences, so the bits cover the screen evenly instead of clumping in the middle.
    /// </summary>
    public sealed class Confetti : MonoBehaviour
    {
        public const int Count = 130;
        public const float Life = 3.4f, Gravity = 900f, Drag = 1.6f, Volley = 0.09f;
        const int Volleys = 4;
        static readonly Color32[] Colors =
        {
            new Color32(0xFF, 0x6B, 0x6B, 0xFF), new Color32(0xFF, 0xD1, 0x4A, 0xFF), new Color32(0x6B, 0xCB, 0x77, 0xFF),
            new Color32(0x4D, 0x96, 0xFF, 0xFF), new Color32(0xC7, 0x7D, 0xFF, 0xFF), new Color32(0xFF, 0x9F, 0x43, 0xFF),
        };
        readonly Image[] _bits = new Image[Count];
        readonly Vector2[] _pos = new Vector2[Count], _vel = new Vector2[Count];
        readonly float[] _spin = new float[Count], _delay = new float[Count];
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

        /// <summary>
        /// Bit <paramref name="i"/>'s cannon shot over a width × height area (y down): even bits from the bottom-left corner,
        /// odd from the bottom-right, aimed up and inward so they open out over the middle; fired in <see cref="Volleys"/> pops.
        /// </summary>
        public static void Launch(int i, float width, float height, out Vector2 pos, out Vector2 vel, out float delay)
        {
            int k = i / 2; // this cannon's k-th shot
            float a = Frac(k * 0.6180339f + 0.13f), b = Frac(k * 0.7548777f + 0.41f); // evenly spread, no Random
            float side = i % 2 == 0 ? 1f : -1f; // +1: the left cannon, shooting right
            pos = new Vector2(side > 0f ? -10f : width + 10f, height + 10f);
            // Speeds scale with the area: the bits peak 12–55 % down and 10–90 % across from their corner, so each
            // cannon covers the whole screen and the two together fill it evenly.
            float up = height * (1.25f + 0.85f * b), across = width * (0.15f + 1.35f * a);
            vel = new Vector2(side * across, -up);
            delay = (i / 2 % Volleys) * Volley;
        }

        static float Frac(float v) => v - Mathf.Floor(v);

        /// <summary>One physics step for a bit <paramref name="age"/> s after its launch.</summary>
        public static void Advance(ref Vector2 pos, ref Vector2 vel, float age, int i, float dt)
        {
            vel.y += Gravity * dt;
            vel *= 1f - Drag * dt; // paper drag: the burst slows, then settles into a flutter-fall
            if (vel.y > 0f) vel.x += Mathf.Sin(age * 3f + i) * 160f * dt; // side-to-side drift once falling
            pos += vel * dt;
        }

        /// <summary>Fires both cannons over a width × height area (this layer's space, y down).</summary>
        public void Play(float width, float height)
        {
            if (Juice.ReduceMotion) return;
            _age = 0f;
            for (int i = 0; i < Count; i++)
            {
                Launch(i, width, height, out _pos[i], out _vel[i], out _delay[i]);
                float a = (i * 37 % 100) / 100f;
                _spin[i] = (i % 2 == 0 ? 1f : -1f) * (180f + 300f * a);
                _bits[i].gameObject.SetActive(false);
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
                float own = _age - _delay[i];
                if (own < 0f) continue; // its volley has not fired yet
                if (!_bits[i].gameObject.activeSelf) _bits[i].gameObject.SetActive(true);
                Advance(ref _pos[i], ref _vel[i], own, i, Mathf.Min(dt, own));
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
