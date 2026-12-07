using DoggoToss.Core;
using UnityEngine;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// Logical field (CombatDef Field Min/Max) → local pixels of the battle rect (top-left origin, y down).
    /// Uniform scale, centred, so on-screen distances match the logical ranges/radii.
    /// </summary>
    public readonly struct FieldMapper
    {
        readonly CombatDef _c;
        readonly float _offsetX, _offsetY;
        public float Scale { get; }

        public FieldMapper(CombatDef c, Rect rect)
        {
            _c = c;
            float w = c.FieldMaxX - c.FieldMinX, h = c.FieldMaxY - c.FieldMinY;
            Scale = Mathf.Min(rect.width / w, rect.height / h);
            _offsetX = rect.x + (rect.width - w * Scale) / 2f;
            _offsetY = rect.y + (rect.height - h * Scale) / 2f;
        }

        public Vector2 ToLocal(Vec2 p) =>
            new Vector2(_offsetX + (p.X - _c.FieldMinX) * Scale, _offsetY + (p.Y - _c.FieldMinY) * Scale);

        /// <summary>Far lane (small y) drawn at 0.85×, near lane at 1× (fake depth).</summary>
        public float DepthScale(float y)
        {
            float far = _c.LaneY[0], near = _c.LaneY[_c.LaneY.Length - 1];
            return Mathf.Lerp(0.85f, 1f, Mathf.InverseLerp(far, near, y));
        }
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
