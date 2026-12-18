using DoggoToss.Core;
using UnityEngine;

namespace DoggoToss.Presentation
{
    /// <summary>Placeholder colours per item and the shared UI colours of the rough M1 screen.</summary>
    public static class ItemPalette
    {
        public static readonly Color Background = new Color32(0xF6, 0xEF, 0xE3, 0xFF);
        public static readonly Color Panel = new Color32(0xE4, 0xD6, 0xC0, 0xFF);
        public static readonly Color CellEmpty = new Color32(0xFF, 0xFB, 0xF4, 0xFF);
        public static readonly Color Ink = new Color32(0x3B, 0x2F, 0x2A, 0xFF);
        public static readonly Color Valid = new Color32(0x7B, 0xD3, 0x89, 0xFF);
        public static readonly Color Invalid = new Color32(0xF2, 0x7C, 0x7C, 0xFF);
        public static readonly Color Merge = new Color32(0xF6, 0xC9, 0x4E, 0xFF);
        public static readonly Color Buff = new Color32(0xFF, 0xD8, 0x3A, 0xFF);
        /// <summary>M50 (user): the buffed toy's outline: neon yellow, bright on the green cells and the parchment.</summary>
        public static readonly Color BuffNeon = new Color32(0xF4, 0xFF, 0x2E, 0xFF);
        public static readonly Color Sell = new Color32(0xF0, 0xA5, 0x5A, 0xFF);

        public static Color For(string id)
        {
            switch (id)
            {
                case "tennis-ball": return new Color32(0xC8, 0xE0, 0x4A, 0xFF);
                case "bone-boomerang": return new Color32(0xE8, 0xDF, 0xCB, 0xFF);
                case "frisbee": return new Color32(0x5A, 0xB4, 0xF0, 0xFF);
                case "fish-toy": return new Color32(0xF0, 0x8A, 0x5A, 0xFF);
                case "water-balloon": return new Color32(0x6E, 0xD0, 0xE0, 0xFF);
                case "banana-peel": return new Color32(0xF5, 0xDC, 0x4A, 0xFF);
                case "rubber-chicken": return new Color32(0xF5, 0xB0, 0x3C, 0xFF);
                case "kibble-bag": return new Color32(0xB0, 0x7A, 0x4E, 0xFF);
                case "mud-ball": return new Color32(0x8A, 0x6A, 0x4A, 0xFF);
                case "rope-knot": return new Color32(0xC9, 0x9A, 0x6B, 0xFF);
                case "bone-biscuit": return new Color32(0xD9, 0xA4, 0x7A, 0xFF);
                case "treat-jar": return new Color32(0xC6, 0x8B, 0xD9, 0xFF);
                default: return Color.gray;
            }
        }

        /// <summary>Darker border shade: higher level = darker, thicker frame (no stars, per GD).</summary>
        public static Color Border(Color baseColor, int level) => Color.Lerp(baseColor, Ink, 0.25f + 0.15f * level);

        public static float BorderWidth(int level) => 2f * level;

        /// <summary>One-word label that is unique per item ("Bone Biscuit" → "Biscuit", not "Bone").</summary>
        public static string ShortName(ItemDef def)
        {
            switch (def.Id)
            {
                case "bone-biscuit": return "Biscuit";
                case "rubber-chicken": return "Chicken";
                case "treat-jar": return "Jar";
                default:
                    int space = def.Name.IndexOf(' ');
                    return space > 0 ? def.Name.Substring(0, space) : def.Name;
            }
        }

        public static string Percent(float value) => Mathf.RoundToInt(value * 100f) + "%";
    }
}
