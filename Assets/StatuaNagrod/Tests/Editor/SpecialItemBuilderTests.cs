using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace StatuaNagrod.EditorTools.Tests
{
    public class SpecialItemBuilderTests
    {
        private readonly List<Object> created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in created)
            {
                if (o != null)
                    Object.DestroyImmediate(o);
            }
            created.Clear();
        }

        private RewardDefinition Reward(string id, Rarity rarity)
        {
            var reward = ScriptableObject.CreateInstance<RewardDefinition>();
            created.Add(reward);
            BannerBuilder.FillReward(reward, id, id, null, rarity);
            return reward;
        }

        private T Make<T>() where T : ScriptableObject
        {
            T asset = ScriptableObject.CreateInstance<T>();
            created.Add(asset);
            return asset;
        }

        [Test]
        public void FillChestPool_WagiOdwzorowujaProcentyRzadkosci()
        {
            var pool = Make<RewardPool>();
            var rewards = new List<RewardDefinition>
            {
                Reward("a", Rarity.Common), Reward("b", Rarity.Common), Reward("c", Rarity.Legendary)
            };
            string error;
            Assert.IsTrue(SpecialItemBuilder.FillChestPool(pool, "Skrzynka", rewards, new double[] { 90, 0, 0, 10 }, out error), error);

            var snapshots = new List<PoolEntrySnapshot>();
            foreach (PoolEntry entry in pool.Entries)
                snapshots.Add(new PoolEntrySnapshot(entry.reward.Id, entry.reward.DisplayName, entry.reward.Rarity, entry.amount, entry.weight));
            double[] shares = RarityShares.Compute(snapshots);
            Assert.AreEqual(90, shares[0], 1e-9);
            Assert.AreEqual(10, shares[3], 1e-9);
            Assert.AreEqual(3, pool.Entries.Count);
        }

        [Test]
        public void FillChestPool_OdrzucaProcentDlaRzadkosciBezNagrod()
        {
            var pool = Make<RewardPool>();
            string error;
            Assert.IsFalse(SpecialItemBuilder.FillChestPool(pool, "S", new List<RewardDefinition> { Reward("a", Rarity.Common) },
                new double[] { 80, 0, 0, 20 }, out error));
            Assert.IsNotEmpty(error);
            Assert.AreEqual(0, pool.Entries.Count);
        }

        [Test]
        public void FillItem_ZapisujePolaIDomyslnieWszystkieStatuy()
        {
            var item = Make<SpecialItemDefinition>();
            var pool = Make<RewardPool>();
            SpecialItemBuilder.FillItem(item, "zloty_klucz", "Złoty klucz", "Opis", null, pool, 2, null);
            Assert.AreEqual("zloty_klucz", item.Id);
            Assert.AreEqual("Złoty klucz", item.DisplayName);
            Assert.AreEqual(2, item.ConsumePerUse);
            Assert.AreSame(pool, item.Pool);
            Assert.IsTrue(item.AcceptsStatue(null));
        }

        [Test]
        public void Validator_WykrywaBrakIdDuplikatIPustaSkrzynke()
        {
            var noId = Make<SpecialItemDefinition>();
            SpecialItemBuilder.FillItem(noId, "", "Bez id", "", null, null, 1, null);
            var a = Make<SpecialItemDefinition>();
            var b = Make<SpecialItemDefinition>();
            var emptyPool = Make<RewardPool>();
            SpecialItemBuilder.FillItem(a, "x", "A", "", null, emptyPool, 1, null);
            SpecialItemBuilder.FillItem(b, "X", "B", "", null, emptyPool, 1, null);

            List<ProjectIssue> issues = SpecialItemValidator.Validate(new[] { noId, a, b });

            Assert.IsTrue(issues.Exists(i => i.Issue.Code == IssueCode.SpecialItemMissingId));
            Assert.IsTrue(issues.Exists(i => i.Issue.Code == IssueCode.SpecialItemDuplicateId));
            Assert.IsTrue(issues.Exists(i => i.Issue.Code == IssueCode.SpecialItemNoChest));
            Assert.IsTrue(issues.Exists(i => i.Issue.Code == IssueCode.SpecialItemChestInvalid));
        }
    }
}
