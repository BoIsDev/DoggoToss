using System;
using UnityEngine;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// Scene audio: pooled voices for synthesized sfx (pitch ±5%, short per-sound cooldown so 8 pellets do not
    /// machine-gun) and one looping music source. Static Play() is a no-op when no player exists (tests).
    /// </summary>
    public sealed class AudioPlayer : MonoBehaviour
    {
        public const int Voices = 8;
        const int Rate = 44100;
        const float Cooldown = 0.04f;

        static AudioPlayer _instance;
        AudioClip[] _clips;
        AudioClip _prepareMusic, _battleMusic;
        AudioSource[] _voices;
        AudioSource _music, _drums;
        bool _drumsOn;

        /// <summary>M7 D3: a drum layer joins the battle loop while the boss is on the field.</summary>
        public static bool BossDrums => _instance != null && _instance._drumsOn;

        public static void SetBossDrums(bool on) { if (_instance != null) _instance.Drums(on); }

        void Drums(bool on)
        {
            if (on == _drumsOn) return;
            if (on && _music.clip != _battleMusic) return; // only over the battle loop
            _drumsOn = on;
            if (!on) { _drums.Stop(); return; }
            _drums.volume = MusicVolume;
            _drums.timeSamples = _music.timeSamples % _drums.clip.samples; // same length and rate: on the beat
            _drums.Play();
        }
        float[] _lastPlayed;
        int _next;
        uint _rng = 12345;

        public static float SfxVolume = 0.7f;
        public static float MusicVolume = 0.25f;

        /// <summary>Applies a changed MusicVolume to the loop that is already playing.</summary>
        public static void RefreshMusicVolume()
        {
            if (_instance != null && _instance._music != null) { _instance._music.volume = MusicVolume; _instance._drums.volume = MusicVolume; }
        }

        public int PlayingCount
        {
            get { int n = 0; foreach (var v in _voices) if (v.isPlaying) n++; return n; }
        }

        void Awake()
        {
            _instance = this;
            var values = (Sfx[])Enum.GetValues(typeof(Sfx));
            _clips = new AudioClip[values.Length];
            _lastPlayed = new float[values.Length];
            foreach (var s in values)
            {
                var data = SfxSynth.Samples(s, Rate);
                var clip = AudioClip.Create(s.ToString(), data.Length, 1, Rate, false);
                clip.SetData(data, 0);
                _clips[(int)s] = clip;
                _lastPlayed[(int)s] = -1f;
            }
            _prepareMusic = MakeMusic(false);
            _battleMusic = MakeMusic(true);
            _voices = new AudioSource[Voices];
            for (int i = 0; i < Voices; i++)
            {
                _voices[i] = gameObject.AddComponent<AudioSource>();
                _voices[i].playOnAwake = false;
            }
            _music = gameObject.AddComponent<AudioSource>();
            _music.loop = true;
            _music.playOnAwake = false;
            _drums = gameObject.AddComponent<AudioSource>();
            _drums.loop = true;
            _drums.playOnAwake = false;
            var drumData = SfxSynth.Drums(22050);
            _drums.clip = AudioClip.Create("BossDrums", drumData.Length, 1, 22050, false);
            _drums.clip.SetData(drumData, 0);
        }

        static AudioClip MakeMusic(bool battle)
        {
            var data = SfxSynth.Music(battle, 22050);
            var clip = AudioClip.Create(battle ? "BattleMusic" : "PrepareMusic", data.Length, 1, 22050, false);
            clip.SetData(data, 0);
            return clip;
        }

        void OnDestroy() { if (_instance == this) _instance = null; }

        public static void Play(Sfx s) { if (_instance != null) _instance.PlayInternal(s, 1f); }

        /// <summary>Same, at a pitch factor (per-toy voices, kill streaks rising: M7 B/D1).</summary>
        public static void Play(Sfx s, float pitch) { if (_instance != null) _instance.PlayInternal(s, pitch); }

        /// <summary>Pitch factor of the last voice started (tests).</summary>
        public static float LastPitch { get; private set; } = 1f;

        public static void PlayMusic(bool battle) { if (_instance != null) _instance.SwitchMusic(battle); }

        void PlayInternal(Sfx s, float pitch)
        {
            float now = Time.unscaledTime;
            if (now - _lastPlayed[(int)s] < Cooldown) return;
            _lastPlayed[(int)s] = now;
            var v = _voices[_next];
            _next = (_next + 1) % Voices;
            _rng ^= _rng << 13; _rng ^= _rng >> 17; _rng ^= _rng << 5;
            v.pitch = pitch * (0.95f + (_rng >> 8) * (0.1f / 16777216f));
            LastPitch = pitch;
            v.volume = SfxVolume;
            v.clip = _clips[(int)s];
            v.Play();
        }

        void SwitchMusic(bool battle)
        {
            if (!battle) Drums(false);
            var clip = battle ? _battleMusic : _prepareMusic;
            if (_music.clip == clip && _music.isPlaying) return;
            _music.clip = clip;
            _music.volume = MusicVolume;
            _music.Play();
        }
    }
}
