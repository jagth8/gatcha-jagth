using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace StatuaNagrod.Tests
{
    // Mapa powiązań: gdzie występują nagrody i co zostało bez połączenia.
    public class LinkMapTests
    {
        private static LinkInput Sample()
        {
            var input = new LinkInput();
            input.Rewards.Add(new LinkReward("r_coin", "Moneta", Rarity.Common));
            input.Rewards.Add(new LinkReward("r_eye", "Oko smoka", Rarity.Rare));
            input.Rewards.Add(new LinkReward("r_star", "Tęczowa gwiazda", Rarity.Legendary));
            input.Rewards.Add(new LinkReward("r_orphan", "Sierota", Rarity.Common));

            input.Pools.Add(new LinkPool("p_base", "Pula główna", new[] { "r_coin", "r_eye", "r_coin" }));
            input.Pools.Add(new LinkPool("p_a", "Pula wiosny", new[] { "r_coin", "r_nieznana" }));
            input.Pools.Add(new LinkPool("p_unused", "Pula luzem", new[] { "r_star" }));

            input.Statues.Add(new LinkStatue("s_1", "Statua pierwsza",
                new[] { new LinkPoolUse("p_base", string.Empty), new LinkPoolUse("p_a", "A") },
                new[] { "m_luska" },
                new[] { "r_star" }));

            input.Materials.Add(new LinkMaterial("m_luska", "Łuska Smoka", "Smok", new[] { "r_eye", "r_coin" }));
            input.Materials.Add(new LinkMaterial("m_kiel", "Kieł Wilka", "  ", new string[0]));
            input.Materials.Add(new LinkMaterial("m_free", "Wolny", "Wilk", new[] { "r_coin" }));
            return input;
        }

        private static int Count(LinkMapResult result, LinkProblemKind kind)
        {
            int count = 0;
            foreach (LinkProblem problem in result.Problems)
            {
                if (problem.Kind == kind)
                    count++;
            }
            return count;
        }

        private static bool HasProblem(LinkMapResult result, LinkProblemKind kind, string key)
        {
            foreach (LinkProblem problem in result.Problems)
            {
                if (problem.Kind == kind && problem.Key == key)
                    return true;
            }
            return false;
        }

        [Test]
        public void RewardUsages_ListPoolsMaterialDropsAndCombinations()
        {
            LinkMapResult result = LinkMap.Build(Sample());

            // Moneta: pula główna, pula wiosny (raz mimo powtórzenia w puli), dwa dropy materiałów.
            Assert.AreEqual(4, result.UsagesOf("r_coin").Count);
            Assert.AreEqual(2, result.UsagesOf("r_eye").Count);

            // Gwiazda: pula luzem i ręczna kombinacja.
            IReadOnlyList<LinkUsage> star = result.UsagesOf("r_star");
            Assert.AreEqual(2, star.Count);
            Assert.IsTrue(star.Exists(LinkUsageKind.Combination));
            Assert.IsTrue(star.Exists(LinkUsageKind.Pool));
        }

        [Test]
        public void PoolUsage_TextMentionsStatueAndSeason()
        {
            LinkMapResult result = LinkMap.Build(Sample());

            string text = null;
            foreach (LinkUsage usage in result.UsagesOf("r_coin"))
            {
                if (usage.SourceKey == "p_a")
                    text = usage.Text;
            }

            StringAssert.Contains("Statua pierwsza", text);
            StringAssert.Contains("pora A", text);
        }

        [Test]
        public void Problems_FindEveryKindOfLooseEnd()
        {
            LinkMapResult result = LinkMap.Build(Sample());

            Assert.IsTrue(HasProblem(result, LinkProblemKind.RewardUnused, "r_orphan"));
            Assert.IsTrue(HasProblem(result, LinkProblemKind.PoolUnused, "p_unused"));
            Assert.IsTrue(HasProblem(result, LinkProblemKind.MaterialNotAccepted, "m_kiel"));
            Assert.IsTrue(HasProblem(result, LinkProblemKind.MaterialNotAccepted, "m_free"));
            Assert.IsTrue(HasProblem(result, LinkProblemKind.MaterialNoMonster, "m_kiel"));
            Assert.IsTrue(HasProblem(result, LinkProblemKind.MaterialNoDrops, "m_kiel"));
            Assert.AreEqual(6, result.Problems.Count);
        }

        [Test]
        public void ConnectedProject_HasNoProblems()
        {
            var input = new LinkInput();
            input.Rewards.Add(new LinkReward("r_coin", "Moneta", Rarity.Common));
            input.Pools.Add(new LinkPool("p_base", "Pula", new[] { "r_coin" }));
            input.Statues.Add(new LinkStatue("s_1", "Statua", new[] { new LinkPoolUse("p_base", string.Empty) },
                new[] { "m_1" }, null));
            input.Materials.Add(new LinkMaterial("m_1", "Materiał", "Smok", new[] { "r_coin" }));

            Assert.AreEqual(0, LinkMap.Build(input).Problems.Count);
        }

        [Test]
        public void StatueWithoutPools_IsReported()
        {
            var input = new LinkInput();
            input.Statues.Add(new LinkStatue("s_1", "Pusta statua", null, null, null));

            LinkMapResult result = LinkMap.Build(input);

            Assert.AreEqual(1, Count(result, LinkProblemKind.StatueNoPool));
        }

        [Test]
        public void Monsters_AreGroupedAndMaterialsWithoutMonsterGoLast()
        {
            LinkMapResult result = LinkMap.Build(Sample());

            Assert.AreEqual(3, result.Monsters.Count);
            Assert.AreEqual("Smok", result.Monsters[0].MonsterName);
            Assert.AreEqual("Wilk", result.Monsters[1].MonsterName);
            Assert.AreEqual(string.Empty, result.Monsters[2].MonsterName);
            Assert.AreEqual("m_kiel", result.Monsters[2].Materials[0].Key);
        }

        [Test]
        public void UnknownRewardKey_HasNoUsagesAndDoesNotThrow()
        {
            LinkMapResult result = LinkMap.Build(Sample());

            Assert.AreEqual(0, result.UsagesOf("r_nieznana").Count);
            Assert.AreEqual(0, result.UsagesOf(null).Count);
        }

        [Test]
        public void NullInput_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => LinkMap.Build(null));
        }
    }

    internal static class LinkUsageListExtensions
    {
        public static bool Exists(this IReadOnlyList<LinkUsage> usages, LinkUsageKind kind)
        {
            foreach (LinkUsage usage in usages)
            {
                if (usage.Kind == kind)
                    return true;
            }
            return false;
        }
    }
}
