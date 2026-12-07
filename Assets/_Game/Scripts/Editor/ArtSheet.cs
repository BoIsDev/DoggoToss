using System.IO;
using System.Linq;
using DoggoToss.Core;
using DoggoToss.Presentation;
using UnityEngine;

namespace DoggoToss.Editor
{
    /// <summary>Writes every generated sprite into one PNG for a visual check. -executeMethod DoggoToss.Editor.ArtSheet.Write</summary>
    public static class ArtSheet
    {
        public static void Write()
        {
            var b = GdV1.Build();
            var sprites = b.Enemies.Select(e => ProceduralArt.Enemy(e.Code))
                .Concat(b.Items.Select(i => ProceduralArt.Item(i.Id)))
                .Concat(new[] { ProceduralArt.Doggo(0), ProceduralArt.Doggo(1), ProceduralArt.Doggo(2) }).ToList();
            const int cell = 200, cols = 7;
            int rows = (sprites.Count + cols - 1) / cols;
            var sheet = new Texture2D(cols * cell, rows * cell, TextureFormat.RGBA32, false);
            var bg = Enumerable.Repeat(new Color32(0xF6, 0xEF, 0xE3, 0xFF), sheet.width * sheet.height).ToArray();
            sheet.SetPixels32(bg);
            for (int i = 0; i < sprites.Count; i++)
            {
                var t = sprites[i].texture;
                int ox = (i % cols) * cell + (cell - t.width) / 2;
                int oy = (rows - 1 - i / cols) * cell + (cell - t.height) / 2;
                for (int y = 0; y < t.height; y++)
                    for (int x = 0; x < t.width; x++)
                    {
                        var c = t.GetPixel(x, y);
                        var d = sheet.GetPixel(ox + x, oy + y);
                        sheet.SetPixel(ox + x, oy + y, Color.Lerp(d, c, c.a));
                    }
            }
            Directory.CreateDirectory("docs/superpowers/evidence");
            File.WriteAllBytes("docs/superpowers/evidence/m4a-art-sheet.png", sheet.EncodeToPNG());
            Debug.Log("[ArtSheet] wrote docs/superpowers/evidence/m4a-art-sheet.png");
        }
    }
}
