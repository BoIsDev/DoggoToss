using System.Collections.Generic;
using UnityEngine;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// M49 (user): one speed multiplier per animation (1 = as tuned in code, 2 = twice as fast), kept in
    /// Resources/Tuning/AnimationSpeeds.asset and edited with DoggoToss ▸ Animation Speeds. A key that is missing plays at 1.
    /// </summary>
    public sealed class AnimationSpeeds : ScriptableObject
    {
        [System.Serializable]
        public struct Entry
        {
            public string key;
            public float speed;
        }

        public const string ResourcePath = "Tuning/AnimationSpeeds";
        public const float Min = 0.1f, Max = 4f;
        public List<Entry> entries = new List<Entry>();

        /// <summary>Every animation the tool lists: key and the name it shows.</summary>
        public static readonly (string key, string label)[] Known =
        {
            ("walk:B", "Blue Slime (walk)"), ("walk:R", "Red Slime (walk)"), ("walk:P", "Purple Slime (walk)"),
            ("walk:M", "Monkey (walk)"), ("walk:C", "Chicken (walk)"), ("walk:Q", "Raccoon (walk)"),
            ("walk:O", "Boar (walk)"), ("walk:T", "Turtle (walk)"), ("walk:K", "Gorilla King (walk)"),
            ("walk:F", "Fish (walk)"), ("walk:I", "Ice Cube (walk)"),
            ("bat:fly", "Bat (fly)"), ("bat:dash", "Bat (dash loop)"),
            ("doggo:idle", "Doggo (idle)"),
        };

        static float[] _walk; // by enemy code: the hot path does no string work
        static float _batFly = 1f, _batDash = 1f, _doggoIdle = 1f;
        static bool _loaded;

        public static string WalkKey(char code) => "walk:" + char.ToUpperInvariant(code); // summoned monkeys, split slimes

        /// <summary>The walk loop's multiplier for this enemy code.</summary>
        public static float Walk(char code)
        {
            Load();
            char c = char.ToUpperInvariant(code);
            return c < 128 ? _walk[c] : 1f;
        }

        public static float BatFly { get { Load(); return _batFly; } }
        public static float BatDash { get { Load(); return _batDash; } }
        public static float DoggoIdle { get { Load(); return _doggoIdle; } }

        public float Get(string key)
        {
            foreach (var e in entries) if (e.key == key) return e.speed;
            return 1f;
        }

        public void Set(string key, float speed)
        {
            speed = Mathf.Clamp(speed, Min, Max);
            for (int i = 0; i < entries.Count; i++)
                if (entries[i].key == key) { entries[i] = new Entry { key = key, speed = speed }; Apply(this); return; }
            entries.Add(new Entry { key = key, speed = speed });
            Apply(this);
        }

        static void Load()
        {
            if (_loaded) return;
            Apply(Resources.Load<AnimationSpeeds>(ResourcePath));
        }

        /// <summary>Uses these speeds from now on (the editor tool calls it on every change, so Play mode follows live).</summary>
        public static void Apply(AnimationSpeeds asset)
        {
            _loaded = true;
            _walk = new float[128];
            for (int i = 0; i < _walk.Length; i++) _walk[i] = 1f;
            _batFly = _batDash = _doggoIdle = 1f;
            if (asset == null) return;
            foreach (var e in asset.entries)
            {
                if (string.IsNullOrEmpty(e.key)) continue;
                float s = Mathf.Clamp(e.speed, Min, Max);
                if (e.key.StartsWith("walk:") && e.key.Length == 6 && e.key[5] < 128) _walk[e.key[5]] = s;
                else if (e.key == "bat:fly") _batFly = s;
                else if (e.key == "bat:dash") _batDash = s;
                else if (e.key == "doggo:idle") _doggoIdle = s;
            }
        }

        /// <summary>Tests: forget the cache so the next ask loads the asset again.</summary>
        public static void Reload() => _loaded = false;
    }
}
