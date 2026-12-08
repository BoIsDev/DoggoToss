using UnityEditor;
using UnityEditor.Build;

namespace DoggoToss.Editor
{
    /// <summary>Prompt §11 build settings, applied by code so a fresh checkout builds the same way.</summary>
    public static class BuildConfig
    {
        public const string AppId = "com.boisdev.doggotoss";

        [MenuItem("Doggo Toss/Apply Build Config")]
        public static void Apply()
        {
            foreach (var target in new[] { NamedBuildTarget.Android, NamedBuildTarget.iOS })
            {
                PlayerSettings.SetScriptingBackend(target, ScriptingImplementation.IL2CPP);
                PlayerSettings.SetManagedStrippingLevel(target, ManagedStrippingLevel.Medium);
                PlayerSettings.SetApplicationIdentifier(target, AppId);
            }
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
            EditorSettings.spritePackerMode = SpritePackerMode.SpriteAtlasV2;
            AssetDatabase.SaveAssets();
        }
    }
}
