using System;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// Tiny deterministic synthesizer (spec M4a): every sound is built from sweeps of sine/square/triangle/noise
    /// with a short attack and release, so nothing clicks and no audio files are needed.
    /// </summary>
    public static class SfxSynth
    {
        enum Wave { Sine, Square, Triangle, Noise }

        public static float Duration(Sfx s)
        {
            switch (s)
            {
                case Sfx.Pick: return 0.06f;
                case Sfx.Drop: return 0.08f;
                case Sfx.Invalid: return 0.14f;
                case Sfx.Merge: return 0.35f;
                case Sfx.Sell: return 0.25f;
                case Sfx.Buy: return 0.2f;
                case Sfx.Reroll: return 0.25f;
                case Sfx.Throw: return 0.12f;
                case Sfx.Hit: return 0.07f;
                case Sfx.Crit: return 0.18f;
                case Sfx.Dodge: return 0.15f;
                case Sfx.Death: return 0.25f;
                case Sfx.Leak: return 0.3f;
                case Sfx.WaveStart: return 0.5f;
                case Sfx.WaveClear: return 0.6f;
                case Sfx.Victory: return 1.2f;
                case Sfx.Defeat: return 1.0f;
                case Sfx.Coin: return 0.09f;
                case Sfx.Heart: return 0.32f;
                default: return 0.1f;
            }
        }

        public static float[] Samples(Sfx s, int rate)
        {
            var buf = new float[(int)Math.Round(Duration(s) * rate)];
            uint seed = 0x9E3779B9u ^ (uint)s;
            switch (s)
            {
                case Sfx.Pick: Tone(buf, rate, 0f, 0.06f, Wave.Sine, 660, 880, 0.5f, ref seed); break;
                case Sfx.Drop: Tone(buf, rate, 0f, 0.08f, Wave.Sine, 520, 330, 0.55f, ref seed); break;
                case Sfx.Invalid:
                    Tone(buf, rate, 0f, 0.07f, Wave.Square, 220, 200, 0.25f, ref seed);
                    Tone(buf, rate, 0.07f, 0.07f, Wave.Square, 180, 160, 0.25f, ref seed); break;
                case Sfx.Merge:
                    Tone(buf, rate, 0f, 0.1f, Wave.Triangle, 523, 523, 0.45f, ref seed);
                    Tone(buf, rate, 0.1f, 0.1f, Wave.Triangle, 659, 659, 0.45f, ref seed);
                    Tone(buf, rate, 0.2f, 0.15f, Wave.Triangle, 784, 1046, 0.5f, ref seed); break;
                case Sfx.Sell:
                    Tone(buf, rate, 0f, 0.1f, Wave.Square, 988, 988, 0.18f, ref seed);
                    Tone(buf, rate, 0.08f, 0.17f, Wave.Square, 1318, 1318, 0.18f, ref seed); break;
                case Sfx.Buy:
                    Tone(buf, rate, 0f, 0.08f, Wave.Triangle, 784, 784, 0.45f, ref seed);
                    Tone(buf, rate, 0.08f, 0.12f, Wave.Triangle, 1175, 1175, 0.45f, ref seed); break;
                case Sfx.Reroll: Tone(buf, rate, 0f, 0.25f, Wave.Triangle, 300, 900, 0.4f, ref seed); break;
                case Sfx.Throw: Tone(buf, rate, 0f, 0.12f, Wave.Noise, 0, 0, 0.25f, ref seed); Tone(buf, rate, 0f, 0.12f, Wave.Sine, 400, 700, 0.25f, ref seed); break;
                case Sfx.Hit: Tone(buf, rate, 0f, 0.07f, Wave.Noise, 0, 0, 0.35f, ref seed); Tone(buf, rate, 0f, 0.07f, Wave.Sine, 220, 120, 0.4f, ref seed); break;
                case Sfx.Crit:
                    Tone(buf, rate, 0f, 0.08f, Wave.Noise, 0, 0, 0.4f, ref seed);
                    Tone(buf, rate, 0f, 0.18f, Wave.Square, 880, 1320, 0.22f, ref seed); break;
                case Sfx.Dodge: Tone(buf, rate, 0f, 0.15f, Wave.Sine, 900, 1500, 0.35f, ref seed); break;
                case Sfx.Death: Tone(buf, rate, 0f, 0.25f, Wave.Noise, 0, 0, 0.3f, ref seed); Tone(buf, rate, 0f, 0.25f, Wave.Triangle, 300, 80, 0.35f, ref seed); break;
                case Sfx.Leak: Tone(buf, rate, 0f, 0.3f, Wave.Square, 160, 90, 0.3f, ref seed); break;
                case Sfx.WaveStart:
                    Tone(buf, rate, 0f, 0.15f, Wave.Triangle, 392, 392, 0.4f, ref seed);
                    Tone(buf, rate, 0.15f, 0.35f, Wave.Triangle, 587, 587, 0.4f, ref seed); break;
                case Sfx.WaveClear:
                    for (int i = 0; i < 3; i++) Tone(buf, rate, i * 0.15f, 0.15f, Wave.Triangle, 523 * (1 + i * 0.25f), 523 * (1 + i * 0.25f), 0.4f, ref seed);
                    Tone(buf, rate, 0.45f, 0.15f, Wave.Triangle, 1046, 1046, 0.4f, ref seed); break;
                case Sfx.Victory:
                    foreach (var (t, f) in new[] { (0f, 523f), (0.15f, 659f), (0.3f, 784f), (0.45f, 1046f) })
                        Tone(buf, rate, t, 0.15f, Wave.Square, f, f, 0.2f, ref seed);
                    Tone(buf, rate, 0.6f, 0.6f, Wave.Triangle, 1046, 1046, 0.45f, ref seed); break;
                case Sfx.Defeat:
                    foreach (var (t, f) in new[] { (0f, 392f), (0.25f, 330f), (0.5f, 262f) })
                        Tone(buf, rate, t, 0.25f, Wave.Triangle, f, f * 0.98f, 0.4f, ref seed);
                    Tone(buf, rate, 0.75f, 0.25f, Wave.Triangle, 196, 180, 0.4f, ref seed); break;
                // A bright two-step "ting" per coin landing in the wallet (M7 A5).
                case Sfx.Coin:
                    Tone(buf, rate, 0f, 0.04f, Wave.Square, 1568, 1568, 0.16f, ref seed);
                    Tone(buf, rate, 0.035f, 0.055f, Wave.Sine, 2093, 2093, 0.4f, ref seed); break;
                // Low "lub-dub" while HP is low (M7 A6): soft so it warns without nagging.
                case Sfx.Heart:
                    Tone(buf, rate, 0f, 0.1f, Wave.Sine, 70, 55, 0.5f, ref seed);
                    Tone(buf, rate, 0.16f, 0.12f, Wave.Sine, 62, 48, 0.4f, ref seed); break;
            }
            Normalize(buf, 0.9f);
            return buf;
        }

        /// <summary>Looping background music: soft pentatonic sine for Prepare, faster triangle/square for Battle.</summary>
        public static float[] Music(bool battle, int rate)
        {
            float bpm = battle ? 132f : 92f;
            float beat = 60f / bpm;
            int beats = 16;
            var buf = new float[(int)Math.Round(beat * beats * rate)];
            uint seed = battle ? 7u : 3u;
            float[] scale = { 262, 294, 330, 392, 440, 523 };
            int[] melody = battle ? new[] { 0, 2, 4, 2, 5, 4, 2, 3, 0, 2, 4, 5, 4, 2, 1, 0 } : new[] { 2, 4, 5, 4, 2, 1, 0, 1, 2, 4, 3, 2, 1, 2, 0, 0 };
            int[] bass = { 0, 0, 3, 3 };
            for (int i = 0; i < beats; i++)
            {
                float t = i * beat;
                Tone(buf, rate, t, beat * 0.9f, battle ? Wave.Triangle : Wave.Sine, scale[melody[i]], scale[melody[i]], 0.22f, ref seed);
                if (i % 4 == 0) Tone(buf, rate, t, beat * 3.6f, Wave.Sine, scale[bass[i / 4 % 4]] / 2, scale[bass[i / 4 % 4]] / 2, 0.18f, ref seed);
                if (battle && i % 2 == 1) Tone(buf, rate, t, beat * 0.25f, Wave.Noise, 0, 0, 0.06f, ref seed);
            }
            Normalize(buf, 0.6f);
            return buf;
        }

        /// <summary>Boss drum layer: same length as the battle loop (132 bpm × 16 beats) — kick on the beat, tom off it.</summary>
        public static float[] Drums(int rate)
        {
            float beat = 60f / 132f;
            var buf = new float[(int)Math.Round(beat * 16 * rate)];
            uint seed = 11u;
            for (int i = 0; i < 16; i++)
            {
                float t = i * beat;
                Tone(buf, rate, t, 0.2f, Wave.Sine, 130f, 45f, 0.5f, ref seed); // kick
                Tone(buf, rate, t + beat * 0.5f, 0.14f, Wave.Sine, 220f, 150f, i % 4 == 3 ? 0.32f : 0.18f, ref seed); // tom
                if (i % 4 == 3) Tone(buf, rate, t + beat * 0.75f, 0.1f, Wave.Noise, 0, 0, 0.12f, ref seed);
            }
            Normalize(buf, 0.55f);
            return buf;
        }

        /// <summary>Adds a note with linear pitch sweep and a 5 ms attack / 40%-of-length release envelope.</summary>
        static void Tone(float[] buf, int rate, float start, float dur, Wave w, float f0, float f1, float vol, ref uint seed)
        {
            int s0 = (int)(start * rate), n = (int)(dur * rate);
            double phase = 0;
            float attack = Math.Min(0.005f * rate, n * 0.2f);
            float release = n * 0.4f;
            for (int i = 0; i < n && s0 + i < buf.Length; i++)
            {
                float u = (float)i / n;
                float f = f0 + (f1 - f0) * u;
                phase += f / rate;
                float p = (float)(phase - Math.Floor(phase));
                float v;
                switch (w)
                {
                    case Wave.Square: v = p < 0.5f ? 1f : -1f; break;
                    case Wave.Triangle: v = 4f * Math.Abs(p - 0.5f) - 1f; break;
                    case Wave.Noise:
                        seed ^= seed << 13; seed ^= seed >> 17; seed ^= seed << 5;
                        v = (seed >> 8) * (2f / 16777216f) - 1f; break;
                    default: v = (float)Math.Sin(2 * Math.PI * p); break;
                }
                float env = Math.Min(1f, i / Math.Max(1f, attack)) * Math.Min(1f, (n - 1 - i) / Math.Max(1f, release));
                buf[s0 + i] += v * vol * env;
            }
        }

        static void Normalize(float[] buf, float peak)
        {
            float max = 0f;
            foreach (var v in buf) max = Math.Max(max, Math.Abs(v));
            if (max <= 0f) return;
            float k = Math.Min(1f, peak / max);
            for (int i = 0; i < buf.Length; i++) buf[i] *= k;
        }
    }
}
