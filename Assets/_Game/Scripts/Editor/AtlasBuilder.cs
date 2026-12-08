using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

namespace DoggoToss.Editor
{
    /// <summary>
    /// Prompt §11: one Sprite Atlas (V2) per kit group so the UI batches — Items, Enemies, Doggo, Gui. The meadow
    /// backdrop stays its own texture (one full-screen image). Run: -executeMethod DoggoToss.Editor.AtlasBuilder.Build
    /// </summary>
    public static class AtlasBuilder
    {
        public static readonly string[] Groups = { "Items", "Enemies", "Doggo", "Gui" };
        const string Folder = "Assets/_Game/Art/Atlases";

        public static string AtlasPath(string group) => $"{Folder}/{group}.spriteatlasv2";

        [MenuItem("Doggo Toss/Build Sprite Atlases")]
        public static void Build()
        {
            EditorSettings.spritePackerMode = SpritePackerMode.SpriteAtlasV2;
            // Re-run KitImporter on every kit texture so its current settings (non-readable, compressed) apply.
            AssetDatabase.ImportAsset("Assets/_Game/Resources/Kit", ImportAssetOptions.ForceUpdate | ImportAssetOptions.ImportRecursive);
            if (!AssetDatabase.IsValidFolder("Assets/_Game/Art")) AssetDatabase.CreateFolder("Assets/_Game", "Art");
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/_Game/Art", "Atlases");
            foreach (var group in Groups)
            {
                string path = AtlasPath(group);
                var folder = AssetDatabase.LoadAssetAtPath<Object>("Assets/_Game/Resources/Kit/" + group);
                var asset = new SpriteAtlasAsset();
                asset.Add(new[] { folder });
                SpriteAtlasAsset.Save(asset, path);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                var importer = (SpriteAtlasImporter)AssetImporter.GetAtPath(path);
                importer.includeInBuild = true;
                // Sliced/tiled UI images need full rects: no tight packing, no rotation; padding stops bleeding.
                importer.packingSettings = new SpriteAtlasPackingSettings { enableRotation = false, enableTightPacking = false, padding = 4 };
                importer.textureSettings = new SpriteAtlasTextureSettings
                {
                    generateMipMaps = false, filterMode = FilterMode.Bilinear, sRGB = true, readable = false,
                };
                foreach (var platform in new[] { "Android", "iPhone" })
                {
                    var ps = importer.GetPlatformSettings(platform);
                    ps.overridden = true;
                    ps.maxTextureSize = 2048;
                    ps.format = TextureImporterFormat.ASTC_6x6;
                    importer.SetPlatformSettings(ps);
                }
                importer.SaveAndReimport();
            }
            AssetDatabase.SaveAssets();
            SpriteAtlasUtility.PackAllAtlases(EditorUserBuildSettings.activeBuildTarget);
        }
    }
}
