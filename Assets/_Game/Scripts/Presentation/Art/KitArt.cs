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
            foreach (var c in "BRMmCTKAQOFIPp") { LoadEnemy(c); HasEnemyFrames(c); }
        }

        // M46 (user): every enemy but the bat walks frame by frame (Flow). M48: the legged walkers, fish and ice cube loop a
        // clip cut from a Flow video (tools/kit/flow/process_walk_videos.py); walkers no longer attack (only the bat does).
        // All of one enemy's frames share one box; the table says where the body stands in it, so the view can draw the body at the size
        // and spot of the enemy's single picture.

        /// <summary>One enemy's frame box: pixels, then the body's centre x and ground line y (0..1, y down) and its usual size.</summary>
        public readonly struct FrameBox
        {
            public readonly char Code;
            public readonly int W, H, Walk, Steps;
            public readonly float CenterX, Ground, BodyW, BodyH;

            public FrameBox(char code, int w, int h, int walk, int steps, float centerX, float ground, float bodyW, float bodyH)
            {
                Code = code; W = w; H = h; Walk = walk; Steps = steps; CenterX = centerX; Ground = ground; BodyW = bodyW; BodyH = bodyH;
            }
        }

        // Printed by process_enemies.py: box w/h, walk frames, steps per walk loop (2: a full left-right stride), body centre x, ground y, median walk body width and height.
        static readonly FrameBox[] FrameBoxes =
        {
            new FrameBox('B', 320, 220, 6, 1, 0.4592f, 0.9864f, 0.6023f, 0.7319f),
            new FrameBox('R', 320, 223, 6, 1, 0.5318f, 0.9873f, 0.5598f, 0.6693f),
            new FrameBox('P', 320, 199, 6, 1, 0.5053f, 0.9850f, 0.5315f, 0.7347f),
            new FrameBox('M', 320, 353, 16, 1, 0.5690f, 0.9898f, 0.8734f, 0.9541f), // M48: walk cut from a Flow video (process_walk_videos.py)
            new FrameBox('C', 320, 381, 13, 1, 0.5418f, 0.9889f, 0.9471f, 0.9500f), // M48: walk cut from a Flow video (process_walk_videos.py)
            new FrameBox('Q', 320, 285, 12, 1, 0.5919f, 0.9838f, 0.9400f, 0.9461f), // M48: walk cut from a Flow video (process_walk_videos.py)
            new FrameBox('O', 320, 228, 9, 1, 0.5543f, 0.9836f, 0.9552f, 0.9481f), // M48: walk cut from a Flow video (process_walk_videos.py)
            new FrameBox('T', 320, 218, 14, 1, 0.4900f, 0.9818f, 0.9526f, 0.9394f), // M48: walk cut from a Flow video (process_walk_videos.py)
            new FrameBox('K', 320, 300, 16, 1, 0.5252f, 0.9843f, 0.8100f, 0.9359f), // M48: walk cut from a Flow video (process_walk_videos.py)
            new FrameBox('F', 320, 322, 10, 1, 0.5634f, 0.9859f, 0.9104f, 0.8169f), // M48: walk cut from a Flow video (process_walk_videos.py)
            new FrameBox('I', 320, 268, 8, 1, 0.5085f, 0.9877f, 0.7775f, 0.7100f), // M48: walk cut from a Flow video (process_walk_videos.py)
        };

        static readonly Sprite[][] EnemyFrames = new Sprite[128][], EnemyFrameFlashes = new Sprite[128][];
        static readonly bool[] EnemyFramesLoaded = new bool[128];

        /// <summary>Summoned monkeys and split slimes walk with their parent's frames.</summary>
        static char FrameParent(char code) => code == 'm' || code == 'p' ? char.ToUpperInvariant(code) : code;

        /// <summary>True when this enemy has all its walk frames (loaded on first ask; prewarmed).</summary>
        public static bool HasEnemyFrames(char code)
        {
            code = FrameParent(code);
            if (code >= 128) return false;
            if (!EnemyFramesLoaded[code])
            {
                EnemyFramesLoaded[code] = true;
                var file = EnemyFile(code);
                if (file == null || code == 'A' || !TryFrameBox(code, out var box)) return false;
                int walk = box.Walk, count = walk; // M48 (user): walk frames only; the bat alone keeps an attack
                var frames = new Sprite[count];
                var flashes = new Sprite[count];
                for (int i = 0; i < count; i++)
                {
                    string name = "Kit/Enemies/" + file + "-walk-" + (i + 1);
                    frames[i] = Resources.Load<Sprite>(name);
                    flashes[i] = Resources.Load<Sprite>(name + "-flash");
                    if (frames[i] == null || flashes[i] == null) return false;
                }
                EnemyFrames[code] = frames;
                EnemyFrameFlashes[code] = flashes;
            }
            return EnemyFrames[code] != null;
        }

        public static bool TryFrameBox(char code, out FrameBox box)
        {
            code = FrameParent(code);
            for (int i = 0; i < FrameBoxes.Length; i++)
                if (FrameBoxes[i].Code == code) { box = FrameBoxes[i]; return true; }
            box = default;
            return false;
        }

        /// <summary>Walk frames of this enemy (0 without frames); its attack frames follow them.</summary>
        public static int WalkFrameCount(char code) => HasEnemyFrames(code) && TryFrameBox(code, out var b) ? b.Walk : 0;
        /// <summary>Gait steps one walk loop spans: 2 for a full stride (left leg, then right), else 1.</summary>
        /// <summary>
        /// M51: how far each walk frame's body is off the ground, as a fraction of the frame box height (measured from the
        /// frames' lowest opaque row against the box's ground line). Only the hoppers leave the ground; the rest stand on it.
        /// </summary>
        static readonly float[][] WalkLifts = new float[128][];

        static KitArt()
        {
            WalkLifts['B'] = new[] { 0f, 0f, 0.173f, 0.041f, 0f, 0f };
            WalkLifts['R'] = new[] { 0f, 0f, 0.175f, 0.049f, 0f, 0f }; // measured on the body alone: its flying drips sit lower than its feet
            WalkLifts['P'] = new[] { 0f, 0f, 0.156f, 0.030f, 0f, 0f };
            WalkLifts['I'] = new[] { 0.246f, 0.182f, 0.037f, 0f, 0.003f, 0.052f, 0.190f, 0.238f };
        }

        /// <summary>Body lift of walk frame <paramref name="frame"/> (fraction of the frame box height; 0 on the ground).</summary>
        public static float WalkLift(char code, int frame)
        {
            code = FrameParent(code);
            if (code >= 128 || frame < 0) return 0f;
            var l = WalkLifts[code];
            return l != null && frame < l.Length ? l[frame] : 0f;
        }

        public static int WalkSteps(char code) => TryFrameBox(code, out var b) ? b.Steps : 1;
        public static int EnemyFrameCount(char code) => HasEnemyFrames(code) ? EnemyFrames[FrameParent(code)].Length : 0;

        /// <summary>Walk frame <paramref name="i"/>; null without frames.</summary>
        public static Sprite EnemyFrame(char code, int i) => HasEnemyFrames(code) ? EnemyFrames[FrameParent(code)][i] : null;
        public static Sprite EnemyFrameFlash(char code, int i) => HasEnemyFrames(code) ? EnemyFrameFlashes[FrameParent(code)][i] : null;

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
                    return u < BatLaunchTime ? BatLaunch : BatDash + (int)((u - BatLaunchTime) * AnimationSpeeds.BatDash / BatDashFrameTime) % BatDashFrames;
                default: return (int)(t * BatFps * AnimationSpeeds.BatFly + id * 3.3f) % BatFlyFrames;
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
        public static int IdleFrame(float seconds) => (int)Mathf.Floor(Mathf.Max(0f, seconds) * Fps * AnimationSpeeds.DoggoIdle) % IdleFrameCount;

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

        /// <summary>M51 (user, Google Flow): the side-view battle field — sky, a flat grass lane, then a soil cross-section.</summary>
        public static Sprite BattleField => _field != null ? _field : (_field = Resources.Load<Sprite>("Kit/Map/battle-field"));
        static Sprite _field;

        public static Sprite Ground => _ground != null ? _ground : (_ground = Resources.Load<Sprite>("Kit/Map/meadow-ground"));
    }
}
