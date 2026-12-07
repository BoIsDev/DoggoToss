using System.IO;
using System.Linq;
using DoggoToss.Core;
using DoggoToss.Data;
using UnityEditor;
using UnityEngine;

namespace DoggoToss.Editor
{
    /// <summary>
    /// Writes the GD v1 table (Core/Data/GdV1.cs) into ScriptableObject assets. Existing assets are updated in
    /// place so GUIDs and references survive; running it twice changes nothing.
    /// Run: menu DoggoToss/Data/Rebuild v1 from GD, or -executeMethod DoggoToss.Editor.DataImporter.RebuildV1
    /// </summary>
    public static class DataImporter
    {
        public const string DataRoot = "Assets/_Game/Data/v1";
        public const string ConfigPath = DataRoot + "/BalanceConfig_v1.asset";

        public static string ConfigPathFor(string root) => root + "/BalanceConfig_v1.asset";

        /// <summary>Overwrites the committed v1 assets with the GD table (hand edits to them are lost).</summary>
        [MenuItem("DoggoToss/Data/Rebuild v1 from GD")]
        public static void RebuildV1() => RebuildV1(DataRoot);

        /// <summary>Writes the GD v1 assets under root (tests use a temporary root).</summary>
        public static void RebuildV1(string root)
        {
            var def = GdV1.Build();

            var items = def.Items.Select(d => Upsert<ItemSO>($"{root}/Items/{d.Id}.asset", so => so.FromDef(d))).ToArray();
            var enemies = def.Enemies.Select(d => Upsert<EnemySO>($"{root}/Enemies/{d.Id}.asset", so => so.FromDef(d))).ToArray();
            var waves = def.Waves.Select(d => Upsert<WaveSO>($"{root}/Waves/wave-{d.Number}.asset", so => so.FromDef(d))).ToArray();
            var economy = Upsert<EconomySO>($"{root}/Economy.asset", so => so.FromDef(def.Economy));
            var combat = Upsert<CombatSO>($"{root}/Combat.asset", so => so.FromDef(def.Combat));
            var shop = Upsert<ShopSO>($"{root}/Shop.asset", so => so.FromDef(def.Shop));

            Upsert<BalanceConfigSO>(ConfigPathFor(root), so =>
            {
                so.version = def.Version;
                so.items = items;
                so.enemies = enemies;
                so.waves = waves;
                so.economy = economy;
                so.combat = combat;
                so.shop = shop;
            });

            AssetDatabase.SaveAssets();
        }

        static T Upsert<T>(string path, System.Action<T> fill) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                asset = ScriptableObject.CreateInstance<T>();
                fill(asset);
                AssetDatabase.CreateAsset(asset, path);
            }
            else
            {
                fill(asset);
                EditorUtility.SetDirty(asset);
            }
            return asset;
        }
    }
}
