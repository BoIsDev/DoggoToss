using System.IO;
using System.Linq;
using DoggoToss.Core;
using DoggoToss.Data;
using DoggoToss.Editor;
using NUnit.Framework;
using UnityEditor;

namespace DoggoToss.Tests.Data
{
    public class DataImporterTests
    {
        const string TempRoot = "Assets/_Game/Tests/_tmp_data_v1";

        [TearDown]
        public void TearDown() => AssetDatabase.DeleteAsset(TempRoot);

        [Test]
        public void Rebuild_ToTempRoot_DoesNotTouchCommittedAssets()
        {
            var before = Fingerprint(DataImporter.DataRoot);
            DataImporter.RebuildV1(TempRoot);
            Assert.That(Fingerprint(DataImporter.DataRoot), Is.EqualTo(before));
            Assert.That(AssetDatabase.LoadAssetAtPath<BalanceConfigSO>(DataImporter.ConfigPathFor(TempRoot)), Is.Not.Null);
        }

        [Test]
        public void Rebuild_RoundTrip_EqualsGdV1()
        {
            DataImporter.RebuildV1(TempRoot);
            var config = AssetDatabase.LoadAssetAtPath<BalanceConfigSO>(DataImporter.ConfigPathFor(TempRoot));
            AssertEqual(config.ToDef(), GdV1.Build());
        }

        [Test]
        public void Rebuild_Twice_IsIdempotent()
        {
            DataImporter.RebuildV1(TempRoot);
            var first = Fingerprint(TempRoot);
            DataImporter.RebuildV1(TempRoot);
            Assert.That(Fingerprint(TempRoot), Is.EqualTo(first));
        }

        /// <summary>Read-only: the committed v1 assets still equal the GD table. Drop once v1 is tuned in-asset.</summary>
        [Test]
        public void CommittedV1Assets_MatchGdV1()
        {
            var config = AssetDatabase.LoadAssetAtPath<BalanceConfigSO>(DataImporter.ConfigPath);
            Assert.That(config, Is.Not.Null);
            AssertEqual(config.ToDef(), GdV1.Build());
        }

        static string Fingerprint(string root)
        {
            var files = Directory.GetFiles(root, "*.asset*", SearchOption.AllDirectories).OrderBy(f => f);
            return string.Join("\n", files.Select(f => f + ":" + File.ReadAllText(f).GetHashCode()));
        }
        static void AssertEqual(BalanceDef actual, BalanceDef expected)
        {
            Assert.That(actual.Version, Is.EqualTo(expected.Version));
            Assert.That(actual.Items.Count, Is.EqualTo(expected.Items.Count));
            for (int i = 0; i < expected.Items.Count; i++)
            {
                var a = actual.Items[i];
                var e = expected.Items[i];
                Assert.That(a.Id, Is.EqualTo(e.Id));
                Assert.That(a.Name, Is.EqualTo(e.Name));
                Assert.That(a.Kind, Is.EqualTo(e.Kind));
                Assert.That(a.Footprint.Cells, Is.EqualTo(e.Footprint.Cells), e.Id);
                Assert.That(a.Price, Is.EqualTo(e.Price));
                Assert.That(a.BaseDamage, Is.EqualTo(e.BaseDamage));
                Assert.That(a.Cooldown, Is.EqualTo(e.Cooldown));
                Assert.That(a.Range, Is.EqualTo(e.Range));
                Assert.That(a.Targets, Is.EqualTo(e.Targets));
                Assert.That(a.LevelStats.Keys, Is.EquivalentTo(e.LevelStats.Keys), e.Id);
                foreach (var key in e.LevelStats.Keys)
                    Assert.That(a.LevelStats[key], Is.EqualTo(e.LevelStats[key]), $"{e.Id}.{key}");
            }

            Assert.That(actual.Enemies.Count, Is.EqualTo(expected.Enemies.Count));
            for (int i = 0; i < expected.Enemies.Count; i++)
            {
                var a = actual.Enemies[i];
                var e = expected.Enemies[i];
                Assert.That((a.Id, a.Code, a.Name, a.HpFactor, a.FixedHp, a.SpeedFactor, a.Armor, a.LeakDamage, a.FromWave, a.Flying, a.Skills, a.IsSummon),
                    Is.EqualTo((e.Id, e.Code, e.Name, e.HpFactor, e.FixedHp, e.SpeedFactor, e.Armor, e.LeakDamage, e.FromWave, e.Flying, e.Skills, e.IsSummon)));
            }

            Assert.That(actual.Waves.Select(w => (w.Number, w.SpawnCodes)),
                Is.EqualTo(expected.Waves.Select(w => (w.Number, w.SpawnCodes))));

            var ae = actual.Economy;
            var ee = expected.Economy;
            Assert.That((ae.StartCoins, ae.StartHp, ae.SellRatio, ae.RerollBase),
                Is.EqualTo((ee.StartCoins, ee.StartHp, ee.SellRatio, ee.RerollBase)));
            Assert.That(ae.WaveRewards, Is.EqualTo(ee.WaveRewards));

            Assert.That(actual.Shop.FirstShop, Is.EqualTo(expected.Shop.FirstShop));
            Assert.That(actual.Shop.UnlockWave, Is.EquivalentTo(expected.Shop.UnlockWave));
            Assert.That((actual.Shop.CardCount, actual.Shop.AntiAirGuaranteeWave, actual.Shop.AntiAirGuaranteeItem, actual.Shop.AntiAirGuaranteeSlot),
                Is.EqualTo((expected.Shop.CardCount, expected.Shop.AntiAirGuaranteeWave, expected.Shop.AntiAirGuaranteeItem, expected.Shop.AntiAirGuaranteeSlot)));

            foreach (var f in typeof(CombatDef).GetFields())
            {
                var av = f.GetValue(actual.Combat);
                var ev = f.GetValue(expected.Combat);
                if (ev is float[] arr) Assert.That((float[])av, Is.EqualTo(arr), f.Name);
                else Assert.That(av, Is.EqualTo(ev), f.Name);
            }
        }
    }
}
