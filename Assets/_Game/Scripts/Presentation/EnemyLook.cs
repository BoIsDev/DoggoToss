using DoggoToss.Core;
using UnityEngine;

namespace DoggoToss.Presentation
{
    /// <summary>Placeholder look per enemy (colour, size) and the status rim shown on top (rough M3a visuals).</summary>
    public static class EnemyLook
    {
        public static readonly Color ControlRim = new Color32(0xFF, 0xD2, 0x2E, 0xFF);
        public static readonly Color WeakenRim = new Color32(0xA0, 0x5C, 0xE0, 0xFF);
        public static readonly Color DotRim = new Color32(0x7A, 0x52, 0x30, 0xFF);
        public static readonly Color SlowRim = new Color32(0x3C, 0xA8, 0xFF, 0xFF);

        public static Color ColorFor(char code)
        {
            switch (code)
            {
                case 'B': return new Color32(0x4A, 0x90, 0xE2, 0xFF);
                case 'R': return new Color32(0xE0, 0x4F, 0x4F, 0xFF);
                case 'M': return new Color32(0x9A, 0x6A, 0x3A, 0xFF);
                case 'C': return new Color32(0xF2, 0xC1, 0x4E, 0xFF);
                case 'Q': return new Color32(0x6E, 0x6E, 0x7A, 0xFF);
                case 'A': return new Color32(0x3A, 0x2E, 0x55, 0xFF);
                case 'T': return new Color32(0x3E, 0x8E, 0x4E, 0xFF);
                case 'O': return new Color32(0x8C, 0x4A, 0x2A, 0xFF);
                case 'F': return new Color32(0x28, 0xB4, 0xB0, 0xFF);
                case 'P': return new Color32(0x9B, 0x4D, 0xCA, 0xFF);
                case 'I': return new Color32(0xA8, 0xE6, 0xF5, 0xFF);
                case 'K': return new Color32(0x30, 0x30, 0x30, 0xFF);
                case 'p': return new Color32(0xC9, 0x8C, 0xF0, 0xFF);
                case 'm': return new Color32(0xC4, 0x92, 0x5E, 0xFF);
                default: return new Color32(0x70, 0x70, 0x80, 0xFF);
            }
        }

        /// <summary>
        /// Which way the shown art looks: +1 right, −1 left, 0 straight at the camera. Kit enemies are drawn facing right
        /// (the gorilla faces front; the Flow bat and ice cube look right too — user playtest); of the procedural stand-ins the fish faces left and the turtle right.
        /// </summary>
        public static int NativeFacing(char code)
        {
            if (KitArt.Enemy(code) != null) return code == 'K' ? 0 : 1;
            switch (code)
            {
                case 'F': return -1;
                case 'T': return 1;
                default: return 0;
            }
        }

        /// <summary>Mirror only art that looks right, so every enemy faces Doggo on the left (demo: scale(-1, 1)).</summary>
        public static bool Mirror(char code) => NativeFacing(code) > 0;

        /// <summary>Boss 1.6×, armoured/big 1.15×, summoned children 0.7×.</summary>
        public static float SizeFactor(EnemyDef def)
        {
            if ((def.Skills & EnemySkill.Boss) != 0) return 1.6f;
            if (def.IsSummon && def.Code == 'p') return 0.7f;
            if (def.LeakDamage >= 40) return 1.15f;
            return 1f;
        }

        public enum Status { None, Control, Weaken, Dot, Slow }

        /// <summary>Most important active status, same order as the rim (M7 C2 badge).</summary>
        public static Status StatusOf(in EnemyState e, float time)
        {
            if (time < e.ControlUntil) return Status.Control;
            if (time < e.WeakenUntil) return Status.Weaken;
            if (e.DotDamage > 0f) return Status.Dot;
            if (time < e.SlowUntil) return Status.Slow;
            return Status.None;
        }

        public static Color StatusColor(Status s)
        {
            switch (s)
            {
                case Status.Control: return ControlRim;
                case Status.Weaken: return WeakenRim;
                case Status.Dot: return new Color32(0xE0, 0x6A, 0x2A, 0xFF);
                case Status.Slow: return SlowRim;
                default: return Color.clear;
            }
        }

        /// <summary>Most important active status: control, then weaken, then DoT, then slow.</summary>
        public static Color? StatusRim(in EnemyState e, float time)
        {
            if (time < e.ControlUntil) return ControlRim;
            if (time < e.WeakenUntil) return WeakenRim;
            if (e.DotDamage > 0f) return DotRim;
            if (time < e.SlowUntil) return SlowRim;
            return null;
        }
    }
}
