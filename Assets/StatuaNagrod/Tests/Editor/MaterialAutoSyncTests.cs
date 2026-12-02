using System.Collections.Generic;
using NUnit.Framework;
using StatuaNagrod.EditorTools;
using UnityEditor;

namespace StatuaNagrod.Tests
{
    // Automatyczna lista materiałów statuy („Przyjmuj wszystkie materiały z projektu”).
    public class MaterialAutoSyncTests
    {
        private readonly TestAssets assets = new TestAssets();

        [TearDown]
        public void TearDown()
        {
            assets.DestroyAll();
        }

        private StatueDefinition NewStatue()
        {
            RewardDefinition coin = assets.Reward("reward_coin", Rarity.Common, "Moneta");
            return assets.Statue("statue_a", "Statua A", assets.Pool("Pula", assets.Entry(coin, 1, 1)));
        }

        [Test]
        public void SyncStatue_AutoOn_AddsEveryMaterialWithIdSortedByName()
        {
            StatueDefinition statue = NewStatue();
            var all = new List<MaterialDefinition>
            {
                assets.Material("material_b", "Bolt", "Golem"),
                assets.Material("material_a", "Amber", "Smok"),
                assets.Material("", "Bez ID", "Nikt")
            };

            bool changed = MaterialAutoSync.SyncStatue(statue, all);

            Assert.IsTrue(changed);
            Assert.AreEqual(2, statue.AcceptedMaterials.Count);
            Assert.AreEqual("Amber", statue.AcceptedMaterials[0].DisplayName);
            Assert.AreEqual("Bolt", statue.AcceptedMaterials[1].DisplayName);
            Assert.IsTrue(statue.AcceptsMaterials);
        }

        [Test]
        public void SyncStatue_SecondCall_ChangesNothing()
        {
            StatueDefinition statue = NewStatue();
            var all = new List<MaterialDefinition> { assets.Material("material_a", "Amber", "Smok") };

            MaterialAutoSync.SyncStatue(statue, all);

            Assert.IsFalse(MaterialAutoSync.SyncStatue(statue, all));
        }

        [Test]
        public void SyncStatue_AutoOff_LeavesManualListAlone()
        {
            StatueDefinition statue = NewStatue();
            var all = new List<MaterialDefinition> { assets.Material("material_a", "Amber", "Smok") };
            var so = new SerializedObject(statue);
            so.FindProperty("acceptAllMaterials").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();

            bool changed = MaterialAutoSync.SyncStatue(statue, all);

            Assert.IsFalse(changed);
            Assert.AreEqual(0, statue.AcceptedMaterials.Count);
        }

        [Test]
        public void SyncStatue_MaterialRemovedFromProject_IsDroppedFromStatue()
        {
            StatueDefinition statue = NewStatue();
            MaterialDefinition stay = assets.Material("material_a", "Amber", "Smok");
            MaterialDefinition gone = assets.Material("material_b", "Bolt", "Golem");
            MaterialAutoSync.SyncStatue(statue, new List<MaterialDefinition> { stay, gone });

            bool changed = MaterialAutoSync.SyncStatue(statue, new List<MaterialDefinition> { stay });

            Assert.IsTrue(changed);
            Assert.AreEqual(1, statue.AcceptedMaterials.Count);
            Assert.AreSame(stay, statue.AcceptedMaterials[0]);
        }

        [Test]
        public void SyncStatue_EmptyProjectList_KeepsExistingList()
        {
            StatueDefinition statue = NewStatue();
            MaterialDefinition material = assets.Material("material_a", "Amber", "Smok");
            MaterialAutoSync.SyncStatue(statue, new List<MaterialDefinition> { material });

            bool changed = MaterialAutoSync.SyncStatue(statue, new List<MaterialDefinition>());

            Assert.IsFalse(changed);
            Assert.AreEqual(1, statue.AcceptedMaterials.Count);
        }
    }
}
