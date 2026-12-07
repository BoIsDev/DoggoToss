using System.Collections.Generic;
using System.Linq;

namespace DoggoToss.Core
{
    /// <summary>Cells an item occupies, relative to its anchor (top-left of the bounding box). Never rotates.</summary>
    public sealed class Footprint
    {
        public IReadOnlyList<Cell> Cells { get; }
        public int Width { get; }
        public int Height { get; }

        public Footprint(IEnumerable<Cell> cells)
        {
            Cells = cells.ToArray();
            Width = Cells.Max(c => c.X) + 1;
            Height = Cells.Max(c => c.Y) + 1;
        }

        /// <summary>Solid rectangle, width × height.</summary>
        public static Footprint Rect(int width, int height)
        {
            var cells = new List<Cell>(width * height);
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    cells.Add(new Cell(x, y));
            return new Footprint(cells);
        }

        /// <summary>Bone Boomerang L shape: (0,0),(1,0),(0,1); (1,1) is a free gap.</summary>
        public static Footprint L3 { get; } = new Footprint(new[] { new Cell(0, 0), new Cell(1, 0), new Cell(0, 1) });
    }
}
