using System.IO;
using System.Linq;
using DoggoToss.Editor;
using DoggoToss.Presentation;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.U2D;

namespace DoggoToss.Tests.Presentation
{
    /// <summary>Prompt §11: atlases per group, compressed, no mipmaps, no CPU copies.</summary>
    public class AtlasTests
    {
        [TestCase("Items")]
        [TestCase("Enemies")]
        [TestCase("Doggo")]
        [TestCase("Gui")]
        public void Group_IsPackedIntoItsAtlas(string group)
        {
            var atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(AtlasBuilder.AtlasPath(group));
            Assert.That(atlas, Is.Not.Null, $"atlas for {group}");
            var sprites = Resources.LoadAll<Sprite>("Kit/" + group);
            Assert.That(sprites.Length, Is.GreaterThan(0));
            foreach (var s in sprites) Assert.That(atlas.CanBindTo(s), Is.True, $"{group}/{s.name} is in the atlas");
        }

        [Test]
        public void KitTextures_NotReadable_NoMipmaps_Compressed()
        {
            foreach (var path in Directory.GetFiles("Assets/_Game/Resources/Kit", "*.png", SearchOption.AllDirectories))
            {
                var ti = (TextureImporter)AssetImporter.GetAtPath(path.Replace('\\', '/'));
                Assert.That(ti.isReadable, Is.False, $"{path}: no CPU copy (prompt §11)");
                Assert.That(ti.mipmapEnabled, Is.False, path);
                Assert.That(ti.textureCompression, Is.Not.EqualTo(TextureImporterCompression.Uncompressed), path);
            }
        }

        [Test]
        public void EnemyFlash_ComesFromPregeneratedSilhouettes()
        {
            foreach (var code in "BRMCTK")
            {
                var flash = KitArt.EnemyFlash(code);
                Assert.That(flash, Is.Not.Null, code.ToString());
                Assert.That(flash.name, Does.EndWith("-flash"), "imported silhouette, not built at runtime");
            }
        }
    }

    public class BuildConfigTests
    {
        [Test]
        public void BuildConfig_MatchesPrompt()
        {
            BuildConfig.Apply();
            var android = UnityEditor.Build.NamedBuildTarget.Android;
            var ios = UnityEditor.Build.NamedBuildTarget.iOS;
            Assert.That(PlayerSettings.GetScriptingBackend(android), Is.EqualTo(ScriptingImplementation.IL2CPP));
            Assert.That(PlayerSettings.GetScriptingBackend(ios), Is.EqualTo(ScriptingImplementation.IL2CPP));
            Assert.That(PlayerSettings.Android.targetArchitectures, Is.EqualTo(AndroidArchitecture.ARM64));
            Assert.That(PlayerSettings.GetManagedStrippingLevel(android), Is.EqualTo(ManagedStrippingLevel.Medium));
            Assert.That(PlayerSettings.GetManagedStrippingLevel(ios), Is.EqualTo(ManagedStrippingLevel.Medium));
            Assert.That(PlayerSettings.defaultInterfaceOrientation, Is.EqualTo(UIOrientation.Portrait));
            Assert.That(PlayerSettings.GetApplicationIdentifier(android), Is.EqualTo("com.boisdev.doggotoss"));
            Assert.That(EditorUserBuildSettings.androidBuildSubtarget, Is.EqualTo(MobileTextureSubtarget.ASTC));
            Assert.That(EditorSettings.spritePackerMode, Is.EqualTo(SpritePackerMode.SpriteAtlasV2));
        }

        [Test]
        public void BuildTool_HasBatchEntryPoints()
        {
            foreach (var name in new[] { "AndroidDev", "AndroidRelease", "ExportIos" })
                Assert.That(typeof(BuildTool).GetMethod(name), Is.Not.Null, name);
            Assert.That(BuildTool.OutputDir, Is.EqualTo("Builds"));
        }
    }
}
