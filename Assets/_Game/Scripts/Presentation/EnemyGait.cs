using UnityEngine;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// M45 (user: animate the other enemies): each kind moves its one picture in its own way: slimes squash and hop,
    /// walkers waddle, the turtle plods, the King stomps, the fish flops, the ice cube jiggles as it slides. The bat has
    /// its Flow frames and keeps the plain bob. Pure maths on the enemy's own gait clock: no allocation, no art.
    /// M46: enemies with Flow walk frames step through them on this clock (<see cref="WalkFrame"/>); the poses below
    /// remain for any enemy without frames.
    /// </summary>
    public static class EnemyGait
    {
        public struct Pose
        {
            /// <summary>Lift off the ground, as a share of the enemy's size.</summary>
            public float Bob;
            /// <summary>Degrees, positive = leaning back (counter-clockwise on screen).</summary>
            public float Tilt;
            public float ScaleX, ScaleY;

            public static Pose Rest => new Pose { ScaleX = 1f, ScaleY = 1f };
        }

        public enum Kind { None, Slime, Monkey, Chicken, Raccoon, Boar, Turtle, King, Fish, Ice }

        public static Kind KindOf(char code)
        {
            switch (code)
            {
                case 'B': case 'R': case 'P': case 'p': return Kind.Slime;
                case 'M': case 'm': return Kind.Monkey;
                case 'C': return Kind.Chicken;
                case 'Q': return Kind.Raccoon;
                case 'O': return Kind.Boar;
                case 'T': return Kind.Turtle;
                case 'K': return Kind.King;
                case 'F': return Kind.Fish;
                case 'I': return Kind.Ice;
                default: return Kind.None; // the bat (frames) and anything unknown
            }
        }

        /// <summary>
        /// Cycles per second of gait-clock time. M47 (user): battles run at 2x, where the legged walkers and the fish
        /// stepped too fast, so they run at about half their M46b rate; the slime is kept, the ice cube hops a little
        /// slower than the slime.
        /// </summary>
        public static float Rate(Kind k)
        {
            switch (k)
            {
                case Kind.Slime: return 1.6f;
                case Kind.Monkey: return 0.4688f; // M48: Flow-video loop, 12 frames/s at 2x
                case Kind.Chicken: return 0.5769f; // M48: 13-frame Flow-video loop, 15 frames/s at 2x (reviewed at 1.25x)
                case Kind.Raccoon: return 0.5f; // M48: Flow-video loop, 12 frames/s at 2x
                case Kind.Boar: return 0.6667f; // M48: Flow-video loop, 12 frames/s at 2x
                case Kind.Turtle: return 0.4286f; // M48: Flow-video loop, 12 frames/s at 2x
                case Kind.King: return 0.375f; // M48: Flow-video loop, 12 frames/s at 2x
                case Kind.Fish: return 0.6f; // M48: Flow-video loop, 12 frames/s at 2x
                case Kind.Ice: return 0.75f; // M48: Flow-video loop, 12 frames/s at 2x
                default: return 0f;
            }
        }

        /// <summary>
        /// M46: the walk frame (0..frames-1) <paramref name="clock"/> seconds into this enemy's gait: one whole walk loop per
        /// gait cycle (or per <paramref name="steps"/> cycles: a full left-right stride spans two steps), so a tied enemy
        /// stops mid-step and a slowed one steps slower.
        /// </summary>
        public static int WalkFrame(char code, float clock, int frames, int steps = 1)
        {
            float u = Mathf.Max(0f, clock) * Rate(KindOf(code)) * AnimationSpeeds.Walk(code) / Mathf.Max(1, steps); // M49: tool multiplier
            u -= Mathf.Floor(u);
            return Mathf.Min(frames - 1, (int)(u * frames));
        }

        /// <summary>The pose <paramref name="clock"/> seconds into this enemy's gait (its own clock: it stops when tied).</summary>
        public static Pose For(char code, float clock)
        {
            var k = KindOf(code);
            if (k == Kind.None) return Pose.Rest;
            float u = clock * Rate(k);
            u -= Mathf.Floor(u);                    // 0..1 through one cycle
            float s = Mathf.Sin(u * 2f * Mathf.PI); // one sway left-right per cycle
            float step = Mathf.Abs(s);              // two footfalls per cycle
            var p = Pose.Rest;
            switch (k)
            {
                case Kind.Slime:
                {
                    // One hop per cycle: squashed flat on the ground, stretched tall in the air.
                    float h = Mathf.Sin(u * Mathf.PI);
                    p.Bob = 0.09f * h;
                    float stretch = (h - 0.5f) * 2f; // -1 on the ground .. +1 at the top
                    p.ScaleY = 1f + 0.08f * stretch;
                    p.ScaleX = 1f - 0.07f * stretch;
                    break;
                }
                case Kind.Monkey: // bouncy, cheeky hop-step
                    p.Bob = 0.07f * step;
                    p.Tilt = 7f * s;
                    p.ScaleY = 1f + 0.04f * (step - 0.5f);
                    p.ScaleX = 1f - 0.03f * (step - 0.5f);
                    break;
                case Kind.Chicken: // quick waddle with a head-bob
                    p.Bob = 0.035f * step;
                    p.Tilt = 9f * s;
                    p.ScaleY = 1f - 0.05f * step;
                    p.ScaleX = 1f + 0.03f * step;
                    break;
                case Kind.Raccoon: // low, sneaky shuffle
                    p.Bob = 0.025f * step;
                    p.Tilt = 5f * s;
                    p.ScaleY = 1f - 0.04f * step;
                    p.ScaleX = 1f + 0.03f * step;
                    break;
                case Kind.Boar: // stocky trot
                    p.Bob = 0.04f * step;
                    p.Tilt = 4f * s;
                    p.ScaleY = 1f - 0.05f * (1f - step);
                    p.ScaleX = 1f + 0.04f * (1f - step);
                    break;
                case Kind.Turtle: // slow plod
                    p.Bob = 0.012f * step;
                    p.Tilt = 3f * s;
                    p.ScaleY = 1f - 0.03f * (1f - step);
                    p.ScaleX = 1f + 0.03f * (1f - step);
                    break;
                case Kind.King:
                {
                    // Heavy stomp: rises slowly, lands hard (squash on each footfall).
                    float land = Mathf.Pow(1f - step, 3f);
                    p.Bob = 0.045f * step;
                    p.Tilt = 3.5f * s;
                    p.ScaleY = 1f - 0.07f * land;
                    p.ScaleX = 1f + 0.06f * land;
                    break;
                }
                case Kind.Fish: // flops tail to head
                    p.Bob = 0.02f * step;
                    p.Tilt = 11f * s;
                    p.ScaleX = 1f + 0.04f * s;
                    p.ScaleY = 1f - 0.03f * s;
                    break;
                case Kind.Ice: // slides without steps, jiggling like jelly
                    p.Tilt = 2.5f * s;
                    p.ScaleY = 1f + 0.035f * Mathf.Sin(u * 4f * Mathf.PI);
                    p.ScaleX = 1f - 0.03f * Mathf.Sin(u * 4f * Mathf.PI);
                    break;
            }
            return p;
        }
    }
}
