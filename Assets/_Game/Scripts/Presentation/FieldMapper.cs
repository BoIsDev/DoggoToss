using DoggoToss.Core;
using UnityEngine;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// The demo's mapping (render.mjs): logical (x, y) → (x·W, y·H) of the arena rect, top-left origin, y down.
    /// Sizes follow the demo's formulas so the screen reads the same; gameplay distances stay logical in the sim.
    /// </summary>
    public readonly struct FieldMapper
    {
        public float Width { get; }
        public float Height { get; }

        public FieldMapper(float width, float arenaHeight)
        {
            Width = width;
            Height = arenaHeight;
        }

        /// <summary>
        /// M32 (review: enemies piled up half off the right edge): logical x is drawn at 4 % + 86 % of the width, so x = 1.0
        /// (where enemies become hittable) shows a whole enemy and the spawn point (1.08) is only just off-screen.
        /// </summary>
        public const float XStart = 0.04f, XSpan = 0.86f;

        public Vector2 ToLocal(Vec2 p) => new Vector2((XStart + p.X * XSpan) * Width, p.Y * Height);

        /// <summary>Nearer (larger y) is bigger: .90 + (y − .50)·.35.</summary>
        public float Depth(float y) => 0.90f + (y - 0.50f) * 0.35f;

        public float EnemyWidth(float y, bool boss) => Mathf.Min(Width * (boss ? 0.27f : 0.18f), Height * 0.39f) * Depth(y);

        public float HeroHeight(float y) => Mathf.Min(Width * 0.245f, Height * 0.48f) * Depth(y) * 1.25f;

        public float ProjectileSize(bool bone) => Width * (bone ? 0.10f : 0.08f);

        public float TrapSize => Width * 0.09f;
    }

    /// <summary>Turns variable frame time into fixed sim steps; the same total time always gives the same steps.</summary>
    public static class FixedStepper
    {
        /// <summary>Steps to run this frame. A stall beyond maxSteps is dropped (no fast-forward after a hitch).</summary>
        public static int Steps(ref double accumulator, float deltaTime, float speed, float step, int maxSteps)
        {
            accumulator += (double)deltaTime * speed;
            int n = 0;
            while (accumulator >= step - 1e-7 && n < maxSteps)
            {
                accumulator -= step;
                n++;
            }
            if (accumulator >= step) accumulator = 0;
            return n;
        }
    }
}
