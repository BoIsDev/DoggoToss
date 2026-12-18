using UnityEngine;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// M51 (user: "chớp chớp choé choé" — tune the side-effect colours): the colours and strengths of the battle's status
    /// glows, hit flashes and toy rings, kept in Resources/Tuning/EffectColors.asset and edited with
    /// DoggoToss ▸ Effect Colours. Without the asset the defaults below are used.
    /// </summary>
    public sealed class EffectColors : ScriptableObject
    {
        public const string ResourcePath = "Tuning/EffectColors";

        [Header("Status glow behind an enemy (and its badge)")]
        public Color control = new Color32(0xFF, 0xD2, 0x2E, 0xFF);
        public Color weaken = new Color32(0xA0, 0x5C, 0xE0, 0xFF);
        public Color dot = new Color32(0xE0, 0x6A, 0x2A, 0xFF);
        public Color slow = new Color32(0x3C, 0xA8, 0xFF, 0xFF);
        [Range(0f, 1f)] public float glowStrength = 0.5f;
        [Tooltip("Seconds a glow takes to change colour or fade (0 = at once: the old blinking).")]
        [Range(0f, 1f)] public float glowFade = 0.25f;

        [Header("Hits")]
        [Range(0f, 1f)] public float hitFlash = 0.4f;
        [Tooltip("Shortest time between two white hit flashes on one enemy.")]
        [Range(0f, 0.5f)] public float hitFlashGap = 0.18f;
        public Color hitSpark = new Color32(0xFF, 0xE0, 0x70, 0xFF);
        public Color critSpark = new Color32(0xFF, 0x9A, 0x20, 0xFF);
        [Tooltip("A crit also flashes the whole field (it strobes when crits come fast).")]
        public bool critFlashesScreen = false;
        [Range(0f, 1f)] public float screenFlash = 0.18f;

        [Header("Enemy shadow")]
        [Tooltip("How dark the shadow is under an enemy standing on the ground.")]
        [Range(0f, 1f)] public float shadowStrength = 0.6f;
        [Tooltip("How much smaller (and fainter) the shadow gets at the top of a hop.")]
        [Range(0f, 0.9f)] public float shadowHopShrink = 0.55f;

        [Header("Red slime enraged (below half HP)")]
        public Color enrage = new Color(1f, 0.55f, 0.5f, 1f);
        [Range(0f, 1f)] public float enragePulse = 0.25f;

        [Header("Toy rings on the ground")]
        public Color waterRing = new Color32(0x6F, 0xC8, 0xF0, 0xB0);
        public Color chickenRing = new Color32(0xFF, 0xD3, 0x4A, 0xB0);
        public Color mudRing = new Color32(0x7A, 0x52, 0x2E, 0xB0);

        static EffectColors _current;
        static bool _loaded;

        /// <summary>The colours in use (the asset, or the defaults).</summary>
        public static EffectColors Current
        {
            get
            {
                if (!_loaded)
                {
                    _loaded = true;
                    _current = Resources.Load<EffectColors>(ResourcePath);
                    if (_current == null) { _current = CreateInstance<EffectColors>(); _current.hideFlags = HideFlags.DontSave; }
                }
                return _current;
            }
        }

        /// <summary>Uses these colours from now on (the editor tool calls it on every change, so Play mode follows live).</summary>
        public static void Apply(EffectColors asset)
        {
            _loaded = asset != null;
            _current = asset;
            Changed?.Invoke();
        }

        /// <summary>Raised when the tool changes a colour (the status badges are re-painted).</summary>
        public static event System.Action Changed;

        /// <summary>Tests: forget the cache so the next ask loads the asset again.</summary>
        public static void Reload() { _loaded = false; _current = null; }
    }
}
