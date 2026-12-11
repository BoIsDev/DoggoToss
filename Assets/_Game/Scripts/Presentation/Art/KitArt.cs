using System.Collections.Generic;
using UnityEngine;

namespace DoggoToss.Presentation
{
    public enum KitGui
    {
        BackpackPanel, SuppliesPanel, ButtonPrimary, ButtonSecondary, Plaque, Cell,
        HpTrack, HpFill, Wallet, WaveBadge, PawCoin, Reroll, Close, Pause, Control, Help, Play,
    }

    /// <summary>
    /// The team's art kit (Resources/Kit, made by tools/kit/import_kit.py). Every getter returns null when the
    /// kit has no picture for that thing, so callers fall back to <see cref="ProceduralArt"/>. Lookups are cached
    /// by id/char/index: nothing builds strings while the game runs.
    /// </summary>
    public static class KitArt
    {
        public const int IdleFrameCount = 52;   // 0..26 then 25..1 (the kit's ping-pong loop)
        public const int ThrowFrameCount = 46;
        public const int ThrowReleaseFrame = 30; // the kit's "release" event
        const int IdleUnique = 27;
        const float Fps = 24f;

        static readonly Dictionary<string, Sprite[]> Items = new Dictionary<string, Sprite[]>();
        static readonly Sprite[] Enemies = new Sprite[128], Flashes = new Sprite[128];
        static readonly bool[] EnemyLoaded = new bool[128];
        static Sprite[] _idle, _throw, _gui;
        static Sprite _ground;

        static readonly string[] KitItemIds =
        {
            "tennis-ball", "bone-boomerang", "frisbee", "fish-toy", "banana-peel", "water-balloon", "bone-biscuit",
            "rubber-chicken", "kibble-bag", "mud-ball", "rope-knot", "treat-jar", // M13: Google Flow (tools/kit/flow/process_sheets.py)
        };

        static readonly string[] GuiFiles =
        {
            "gameplay-backpack-panel", "gameplay-supplies-panel", "gameplay-button-primary", "gameplay-button-secondary",
            "gameplay-label-plaque", "painted-cell", "painted-hp-track", "painted-hp-fill", "painted-wallet",
            "painted-wave-badge", "painted-pawcoin", "painted-reroll", "painted-close", "painted-pause",
            "painted-control-button", "painted-help", "painted-play",
        };

        public static bool IsSliced(KitGui g) => g <= KitGui.WaveBadge;

        public static bool HasItem(string id) => ItemRanks(id) != null;

        /// <summary>Rank art for level 1–4 (clamped), or null if the kit has no art for this toy.</summary>
        public static Sprite Item(string id, int level)
        {
            var ranks = ItemRanks(id);
            return ranks?[Mathf.Clamp(level, 1, 4) - 1];
        }

        static Sprite[] ItemRanks(string id)
        {
            if (id == null) return null;
            if (Items.TryGetValue(id, out var ranks)) return ranks;
            ranks = null;
            if (System.Array.IndexOf(KitItemIds, id) >= 0)
            {
                ranks = new Sprite[4];
                for (int l = 1; l <= 4; l++)
                    ranks[l - 1] = Resources.Load<Sprite>(l == 1 ? $"Kit/Items/{id}" : $"Kit/Items/{id}-star-{l}");
                if (System.Array.IndexOf(ranks, null) >= 0) ranks = null; // incomplete import: use procedural art
            }
            Items[id] = ranks;
            return ranks;
        }

        static string EnemyFile(char code)
        {
            switch (code)
            {
                case 'B': return "slime-blue";
                case 'R': return "slime-red";
                case 'M': case 'm': return "monkey";
                case 'C': return "chicken";
                case 'T': return "turtle";
                case 'K': return "gorilla";
                case 'A': return "bat";          // M13 Google Flow art from here on
                case 'Q': return "raccoon";
                case 'O': return "boar";
                case 'F': return "fish";
                case 'I': return "ice-cube";
                case 'P': case 'p': return "slime-purple";
                default: return null;
            }
        }

        public static bool IsEnemyLoaded(char code) => code < 128 && EnemyLoaded[code];

        /// <summary>Loads every kit enemy (and builds its flash) up front, so nothing stalls mid-battle.</summary>
        public static void PrewarmEnemies()
        {
            foreach (var c in "BRMmCTKAQOFIPp") LoadEnemy(c);
        }

        public static Sprite Enemy(char code)
        {
            LoadEnemy(code);
            return code < 128 ? Enemies[code] : null;
        }

        // M39 (user): the bat's frame-by-frame art (Flow; tools/kit/flow/process_bat.py). One shared box per frame; the
        // body fills BatBodyX0..X1 of its width (drawn mirrored: the dash trail streams out behind, to the right).
        public const float BatBodyX0 = 0.2945f, BatBodyX1 = 0.9602f;
        // M41 (user: smoother): 12 flight frames, a 3-frame wind-up, a launch frame, then a 3-frame dash loop until it hits.
        public const float BatFps = 20f, BatWindupFrameTime = 0.15f, BatLaunchTime = 0.08f, BatDashFrameTime = 0.07f;
        static Sprite[] _bat, _batFlash;
        static readonly string[] BatNames =
        {
            "fly-1", "fly-1b", "fly-2", "fly-2b", "fly-3", "fly-3b", "fly-4", "fly-4b", "fly-5", "fly-5b", "fly-6", "fly-6b",
            "windup-a", "windup", "windup-b", "dash-launch", "dash-1", "dash-full", "dash-2",
        };
        public const int BatFlyFrames = 12, BatWindup = 12, BatWindupFrames = 3, BatLaunch = 15, BatDash = 16, BatDashFrames = 3;

        public static bool HasBatFrames
        {
            get
            {
                if (_bat == null)
                {
                    _bat = new Sprite[BatNames.Length];
                    _batFlash = new Sprite[BatNames.Length];
                    for (int i = 0; i < BatNames.Length; i++)
                    {
                        _bat[i] = Resources.Load<Sprite>("Kit/Enemies/bat-" + BatNames[i]);
                        _batFlash[i] = Resources.Load<Sprite>("Kit/Enemies/bat-" + BatNames[i] + "-flash");
                    }
                }
                foreach (var s in _bat) if (s == null) return false;
                return true;
            }
        }

        /// <summary>The bat's frame for its dash phase, <paramref name="t"/> s of sim time (each bat flaps out of step).</summary>
        public static int BatFrameIndex(DoggoToss.Core.DashPhase phase, float t, float phaseStart, int id)
        {
            float u = t - phaseStart;
            switch (phase)
            {
                case DoggoToss.Core.DashPhase.Windup: return BatWindup + Mathf.Min(BatWindupFrames - 1, (int)(u / BatWindupFrameTime));
                case DoggoToss.Core.DashPhase.Dash:
                case DoggoToss.Core.DashPhase.Brake:
                    return u < BatLaunchTime ? BatLaunch : BatDash + (int)((u - BatLaunchTime) / BatDashFrameTime) % BatDashFrames;
                default: return (int)(t * BatFps + id * 3.3f) % BatFlyFrames;
            }
        }

        public static Sprite BatFrame(int i) => HasBatFrames ? _bat[i] : null;
        public static Sprite BatFlash(int i) => HasBatFrames ? _batFlash[i] : null;

        /// <summary>White silhouette of the kit enemy (hit flash), or null.</summary>
        public static Sprite EnemyFlash(char code)
        {
            LoadEnemy(code);
            return code < 128 ? Flashes[code] : null;
        }

        static void LoadEnemy(char code)
        {
            if (code >= 128 || EnemyLoaded[code]) return;
            EnemyLoaded[code] = true;
            var file = EnemyFile(code);
            if (file == null) return;
            if (code == 'm' || code == 'p')
            {
                char parent = char.ToUpperInvariant(code); // summoned monkeys and split slimes share their parent's art
                LoadEnemy(parent);
                Enemies[code] = Enemies[parent];
                Flashes[code] = Flashes[parent];
                return;
            }
            var s = Resources.Load<Sprite>("Kit/Enemies/" + file);
            Enemies[code] = s;
            if (s != null) Flashes[code] = Resources.Load<Sprite>("Kit/Enemies/" + file + "-flash");
        }

        public static Sprite DoggoIdle(int frame)
        {
            _idle ??= LoadFrames("animation-idle", IdleUnique);
            if (_idle == null) return null;
            int i = ((frame % IdleFrameCount) + IdleFrameCount) % IdleFrameCount;
            return _idle[i < IdleUnique ? i : IdleFrameCount - i];
        }

        public static Sprite DoggoThrow(int frame)
        {
            _throw ??= LoadFrames("animation-throw", ThrowFrameCount);
            return _throw?[Mathf.Clamp(frame, 0, ThrowFrameCount - 1)];
        }

        static Sprite[] LoadFrames(string prefix, int count)
        {
            var frames = new Sprite[count];
            for (int i = 0; i < count; i++)
            {
                frames[i] = Resources.Load<Sprite>($"Kit/Doggo/{prefix}-{i:000}");
                if (frames[i] == null) return null;
            }
            return frames;
        }

        /// <summary>Idle loop index (0..51) after <paramref name="seconds"/> at the kit's 24 fps.</summary>
        public static int IdleFrame(float seconds) => (int)Mathf.Floor(Mathf.Max(0f, seconds) * Fps) % IdleFrameCount;

        /// <summary>
        /// Throw frame for the sim's motion clock: the kit's wind-up (0..30) is squeezed into the sim's release time
        /// so the toy leaves the paw on frame 30 exactly when the sim launches it; the follow-through (30..45) fills
        /// the rest of the motion.
        /// </summary>
        public static int ThrowFrame(float motionTime, float release, float motion)
        {
            if (motionTime < release)
                return Mathf.Clamp((int)(ThrowReleaseFrame * Mathf.Max(0f, motionTime) / release), 0, ThrowReleaseFrame - 1);
            float u = motion > release ? (motionTime - release) / (motion - release) : 1f;
            return Mathf.Clamp(ThrowReleaseFrame + Mathf.RoundToInt(u * (ThrowFrameCount - 1 - ThrowReleaseFrame)), ThrowReleaseFrame, ThrowFrameCount - 1);
        }

        public static Sprite Gui(KitGui g)
        {
            if (_gui == null)
            {
                _gui = new Sprite[GuiFiles.Length];
                for (int i = 0; i < GuiFiles.Length; i++) _gui[i] = Resources.Load<Sprite>("Kit/Gui/" + GuiFiles[i]);
            }
            return _gui[(int)g];
        }

        static Sprite _meadow;

        /// <summary>The demo's full-screen meadow (sky, hills, grass) behind the arena.</summary>
        static readonly Dictionary<string, Sprite> PopupSprites = new Dictionary<string, Sprite>();

        /// <summary>Popup kit piece from Resources/Kit/Popup (Google Flow art): header-victory, body, button-green, star…</summary>
        /// <summary>Tests: behave as if the popup kit were missing (fallback titles).</summary>
        public static bool HidePopupArt;

        public static Sprite Popup(string name)
        {
            if (HidePopupArt) return null;
            if (!PopupSprites.TryGetValue(name, out var s)) PopupSprites[name] = s = Resources.Load<Sprite>("Kit/Popup/" + name);
            return s;
        }

        public static Sprite Meadow => _meadow != null ? _meadow : (_meadow = Resources.Load<Sprite>("Kit/Map/meadow-map"));

        public static Sprite Ground => _ground != null ? _ground : (_ground = Resources.Load<Sprite>("Kit/Map/meadow-ground"));
    }
}
