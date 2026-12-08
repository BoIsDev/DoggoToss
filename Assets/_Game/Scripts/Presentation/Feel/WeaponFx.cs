using UnityEngine;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// How one toy looks and sounds when it hits (M7 group B): spark tint and size, debris bits, an optional word, and a
    /// pitch for its throw/hit sounds. Pure data; a switch on the id so a hit allocates nothing.
    /// </summary>
    public readonly struct FxSet
    {
        public readonly Color Spark, Bits;
        public readonly float SparkScale, BitSpeed, Pitch;
        public readonly int BitCount;
        /// <summary>Shown when the toy's signature moment happens (squeak, slip); empty for none.</summary>
        public readonly string Word;

        public FxSet(Color spark, float sparkScale, Color bits, int bitCount, float bitSpeed, float pitch, string word = "")
        {
            Spark = spark; SparkScale = sparkScale; Bits = bits; BitCount = bitCount; BitSpeed = bitSpeed; Pitch = pitch; Word = word;
        }
    }

    public static class WeaponFx
    {
        public const string Squeak = "SQUEAK!", Slip = "SLIP!", Tied = "TIED!";

        static readonly FxSet Tennis = new FxSet(new Color32(0xE6, 0xFF, 0x4A, 0xFF), 0.7f, new Color32(0xD8, 0xF0, 0x3C, 0xFF), 3, 180f, 1.15f);
        static readonly FxSet Boomerang = new FxSet(new Color32(0xFF, 0xF8, 0xE8, 0xFF), 0.95f, new Color32(0xF2, 0xE6, 0xCC, 0xFF), 4, 260f, 0.9f);
        static readonly FxSet Frisbee = new FxSet(new Color32(0x6E, 0xE6, 0xFF, 0xFF), 0.8f, new Color32(0xFF, 0x7A, 0x5A, 0xFF), 3, 220f, 1.25f);
        static readonly FxSet Fish = new FxSet(new Color32(0x8C, 0xD8, 0xFF, 0xFF), 0.75f, new Color32(0x5C, 0xB8, 0xFF, 0xFF), 5, 240f, 1.05f);
        static readonly FxSet Balloon = new FxSet(new Color32(0x9C, 0xE0, 0xFF, 0xFF), 0.85f, new Color32(0x4D, 0xA6, 0xFF, 0xFF), 8, 320f, 0.85f);
        static readonly FxSet Banana = new FxSet(new Color32(0xFF, 0xE6, 0x4A, 0xFF), 0.7f, new Color32(0xFF, 0xD8, 0x2E, 0xFF), 4, 200f, 1.1f, Slip);
        static readonly FxSet Chicken = new FxSet(new Color32(0xFF, 0xC8, 0x3C, 0xFF), 0.8f, new Color32(0xFF, 0x9C, 0x3C, 0xFF), 5, 280f, 1.4f, Squeak);
        static readonly FxSet Kibble = new FxSet(new Color32(0xFF, 0xD0, 0x90, 0xFF), 0.5f, new Color32(0xA8, 0x6A, 0x32, 0xFF), 4, 300f, 1.2f);
        static readonly FxSet Mud = new FxSet(new Color32(0xC8, 0x9A, 0x60, 0xFF), 0.75f, new Color32(0x6E, 0x48, 0x26, 0xFF), 7, 240f, 0.75f);
        static readonly FxSet Rope = new FxSet(new Color32(0xF0, 0xD2, 0x9C, 0xFF), 0.8f, new Color32(0xC8, 0x9C, 0x5C, 0xFF), 4, 160f, 0.8f, Tied);
        static readonly FxSet Biscuit = new FxSet(new Color32(0xFF, 0xE0, 0x70, 0xFF), 0.7f, new Color32(0xFF, 0xD0, 0x60, 0xFF), 3, 180f, 1f);
        static readonly FxSet Jar = new FxSet(new Color32(0xFF, 0x9C, 0xB8, 0xFF), 0.7f, new Color32(0x7C, 0xE8, 0x6A, 0xFF), 4, 200f, 1f);
        static readonly FxSet Plain = new FxSet(new Color32(0xFF, 0xE0, 0x70, 0xFF), 0.7f, new Color32(0xFF, 0xE0, 0x70, 0xFF), 3, 200f, 1f);

        /// <summary>The toy's set; an unknown id (a new toy without art yet) gets a plain gold one.</summary>
        public static FxSet For(string id) => TryFor(id, out var fx) ? fx : Plain;

        /// <summary>False for an id with no set of its own.</summary>
        public static bool TryFor(string id, out FxSet fx)
        {
            fx = Plain;
            switch (id)
            {
                case "tennis-ball": fx = Tennis; return true;
                case "bone-boomerang": fx = Boomerang; return true;
                case "frisbee": fx = Frisbee; return true;
                case "fish-toy": fx = Fish; return true;
                case "water-balloon": fx = Balloon; return true;
                case "banana-peel": fx = Banana; return true;
                case "rubber-chicken": fx = Chicken; return true;
                case "kibble-bag": fx = Kibble; return true;
                case "mud-ball": fx = Mud; return true;
                case "rope-knot": fx = Rope; return true;
                case "bone-biscuit": fx = Biscuit; return true;
                case "treat-jar": fx = Jar; return true;
                default: return false;
            }
        }
    }
}
