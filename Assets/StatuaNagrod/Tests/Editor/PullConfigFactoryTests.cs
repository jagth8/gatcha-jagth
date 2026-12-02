using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace StatuaNagrod.Tests
{
    // Sprawdza zamianę prawdziwych obiektów ScriptableObject na migawkę PullConfig.
    public class PullConfigFactoryTests
    {
        private readonly List<UnityEngine.Object> created = new List<UnityEngine.Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (UnityEngine.Object item in created)
            {
                if (item != null)
                    UnityEngine.Object.DestroyImmediate(item);
            }
            created.Clear();
        }

        [Test]
        public void FromStatue_UsesBasePool_WhenSeasonSlotIsEmpty()
        {
            RewardPool basePool = MakePool("Pula bazowa", new[] { MakeReward("reward_a", Rarity.Common), MakeReward("reward_b", Rarity.Rare) },
                new[] { 5, 1 }, new[] { 70, 30 });
            StatueDefinition statue = MakeStatue("statue_x", basePool, null);

            PullConfig config = PullConfigFactory.FromStatue(statue, "A");

            Assert.AreEqual("statue_x", config.StatueId);
            Assert.AreEqual("Pula bazowa", config.PoolName);
            Assert.AreEqual("A", config.SeasonId);
            Assert.AreEqual(2, config.Entries.Count);
            Assert.AreEqual("reward_a", config.Entries[0].RewardId);
            Assert.AreEqual(5, config.Entries[0].Amount);
            Assert.AreEqual(70, config.Entries[0].Weight);
            Assert.AreEqual(Rarity.Rare, config.Entries[1].Rarity);
        }

        [Test]
        public void FromStatue_UsesSeasonPool_WhenItIsSet_AndBasePoolForOtherSeasons()
        {
            RewardPool basePool = MakePool("Pula bazowa", new[] { MakeReward("reward_base", Rarity.Common) },
                new[] { 1 }, new[] { 10 });
            RewardPool seasonPool = MakePool("Pula pory A", new[] { MakeReward("reward_season", Rarity.Uncommon) },
                new[] { 2 }, new[] { 20 });
            StatueDefinition statue = MakeStatue("statue_x", basePool, seasonPool);

            PullConfig seasonA = PullConfigFactory.FromStatue(statue, "A");
            PullConfig seasonB = PullConfigFactory.FromStatue(statue, "B");

            Assert.AreEqual("Pula pory A", seasonA.PoolName);
            Assert.AreEqual("reward_season", seasonA.Entries[0].RewardId);
            Assert.AreEqual("Pula bazowa", seasonB.PoolName);
            Assert.AreEqual("reward_base", seasonB.Entries[0].RewardId);
        }

        [Test]
        public void FromStatue_EntryWithoutReward_IsReportedByValidator()
        {
            RewardPool basePool = MakePool("Pula z dziurą", new RewardDefinition[] { null }, new[] { 1 }, new[] { 10 });
            StatueDefinition statue = MakeStatue("statue_x", basePool, null);

            PullConfig config = PullConfigFactory.FromStatue(statue, null);
            var issues = PoolValidator.Validate(config);

            Assert.IsTrue(TestData.Has(issues, IssueCode.MissingRewardId, IssueSeverity.Error));
        }

        private RewardDefinition MakeReward(string id, Rarity rarity)
        {
            var reward = ScriptableObject.CreateInstance<RewardDefinition>();
            created.Add(reward);

            var so = new SerializedObject(reward);
            so.FindProperty("id").stringValue = id;
            so.FindProperty("displayName").stringValue = "Nazwa " + id;
            so.FindProperty("rarity").enumValueIndex = (int)rarity;
            so.ApplyModifiedPropertiesWithoutUndo();
            return reward;
        }

        private RewardPool MakePool(string displayName, RewardDefinition[] rewards, int[] amounts, int[] weights)
        {
            var pool = ScriptableObject.CreateInstance<RewardPool>();
            created.Add(pool);

            var so = new SerializedObject(pool);
            so.FindProperty("displayName").stringValue = displayName;
            SerializedProperty entries = so.FindProperty("entries");
            entries.arraySize = rewards.Length;
            for (int i = 0; i < rewards.Length; i++)
            {
                SerializedProperty entry = entries.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("reward").objectReferenceValue = rewards[i];
                entry.FindPropertyRelative("amount").intValue = amounts[i];
                entry.FindPropertyRelative("weight").intValue = weights[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            return pool;
        }

        private StatueDefinition MakeStatue(string id, RewardPool basePool, RewardPool seasonAPool)
        {
            var statue = ScriptableObject.CreateInstance<StatueDefinition>();
            created.Add(statue);
            statue.EnsureSeasonSlots();

            var so = new SerializedObject(statue);
            so.FindProperty("id").stringValue = id;
            so.FindProperty("displayName").stringValue = "Statua " + id;
            so.FindProperty("basePool").objectReferenceValue = basePool;
            so.FindProperty("seasonPools").GetArrayElementAtIndex(0).FindPropertyRelative("pool").objectReferenceValue = seasonAPool;
            so.ApplyModifiedPropertiesWithoutUndo();
            return statue;
        }
    }
}
