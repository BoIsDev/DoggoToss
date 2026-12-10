using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace DoggoToss.Editor
{
    /// <summary>
    /// Import settings for the GD kit art in Resources/Kit (files come from tools/kit/import_kit.py):
    /// sprites, no mipmaps, 9-slice borders for the GUI frames, a repeating ground; nothing readable (hit-flash
    /// silhouettes are pre-made by the import script).
    /// </summary>
    public sealed class KitImporter : AssetPostprocessor
    {
        const string Root = "Assets/_Game/Resources/Kit/";

        /// <summary>9-slice borders (left, bottom, right, top) in pixels of the processed 512 px files.</summary>
        static readonly Dictionary<string, Vector4> Borders = new Dictionary<string, Vector4>
        {
            { "gameplay-backpack-panel", new Vector4(56, 56, 56, 56) },
            { "gameplay-supplies-panel", new Vector4(64, 70, 64, 60) },
            { "gameplay-button-primary", new Vector4(74, 70, 74, 70) },
            { "gameplay-button-secondary", new Vector4(120, 120, 120, 120) },
            { "gameplay-label-plaque", new Vector4(50, 48, 50, 48) },
            { "painted-cell", new Vector4(84, 84, 84, 84) },
            { "painted-hp-track", new Vector4(55, 52, 55, 52) },
            { "painted-hp-fill", new Vector4(58, 55, 58, 55) },
            { "painted-wallet", new Vector4(62, 60, 62, 60) },
            { "painted-wave-badge", new Vector4(90, 0, 90, 0) },
            // Google Flow popup kit (tools/kit/flow/process_flow.py): wooden body and the pill buttons.
            { "body", new Vector4(48, 176, 48, 176) },
            { "body-footer", new Vector4(48, 223, 48, 176) },
            { "button-green", new Vector4(94, 0, 94, 0) },
            { "button-orange", new Vector4(94, 0, 94, 0) },
            { "button-red", new Vector4(94, 0, 94, 0) },
            { "wave-frame", new Vector4(100, 100, 100, 100) },
            { "enemy-slot-bg", new Vector4(32, 32, 32, 32) },
            { "home-frame", new Vector4(60, 60, 60, 60) },
            { "home-bar", new Vector4(70, 60, 70, 60) },
            { "cream-pill", new Vector4(46, 40, 46, 40) },
            { "select-frame", new Vector4(48, 48, 48, 48) },
            { "col-detail", new Vector4(40, 40, 40, 40) },
        };

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Root)) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.spritePixelsPerUnit = 100f;
            ti.textureCompression = TextureImporterCompression.Compressed;
            ti.wrapMode = assetPath.EndsWith("meadow-ground.png") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            ti.isReadable = false; // hit-flash silhouettes are pre-made by tools/kit/import_kit.py (prompt §11: no CPU copies)
            ti.npotScale = TextureImporterNPOTScale.None;
            var settings = new TextureImporterSettings();
            ti.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect; // sliced/tiled Images need full-rect sprites
            ti.SetTextureSettings(settings);
            ti.spriteBorder = Borders.TryGetValue(Path.GetFileNameWithoutExtension(assetPath), out var b) ? b : Vector4.zero;
        }
    }
}
