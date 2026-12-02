using System.Collections.Generic;
using NUnit.Framework;
using StatuaNagrod.EditorTools;

namespace StatuaNagrod.Tests
{
    // Głos rodzaju zależny od liczby sztuk oraz dropy z warunkiem („tylko w mieszance”, „tylko razem z”).
    public class MaterialMixTests
    {
        private const double Tolerance = 1e-6;
        private const string A = "m_a";
        private const string B = "m_b";
        private const string C = "m_c";

        private static MaterialStack[] Stacks(int luska, int kiel)
        {
            return new[]
            {
                new MaterialStack(MaterialTestData.LuskaId, luska),
                new MaterialStack(MaterialTestData.KielId, kiel)
            };
        }

        private static MaterialPool BuildOk(MaterialConfig config, params MaterialStack[] stacks)
        {
            MaterialPoolResult result = MaterialPoolBuilder.BuildWeighted(config, stacks);
            Assert.IsTrue(result.Success, result.Message);
            return result.Pool;
        }

        private static double PercentOf(MaterialPool pool, string rewardId)
        {
            for (int i = 0; i < pool.Entries.Count; i++)
            {
                if (pool.Entries[i].RewardId == rewardId)
                    return pool.Percentages[i];
            }
            Assert.Fail("Brak nagrody " + rewardId + " w puli.");
            return 0;
        }

        private static bool MixOf(MaterialPool pool, string rewardId)
        {
            for (int i = 0; i < pool.Entries.Count; i++)
            {
                if (pool.Entries[i].RewardId == rewardId)
                    return pool.MixEntries[i];
            }
            Assert.Fail("Brak nagrody " + rewardId + " w puli.");
            return false;
        }

        // ---------------------------------------------------------------- głos zależny od liczby sztuk

        [Test]
        public void Weighted_EqualPieces_KeepsTheSpecExample()
        {
            MaterialPool pool = BuildOk(MaterialTestData.Standard(), Stacks(1, 1)[0], Stacks(1, 1)[1]);

            Assert.AreEqual(60.0, PercentOf(pool, "reward_coin"), Tolerance);
            Assert.AreEqual(25.0, PercentOf(pool, "reward_rainbow_star"), Tolerance);
            Assert.AreEqual(15.0, PercentOf(pool, "reward_dragon_eye"), Tolerance);
        }

        [Test]
        public void Weighted_FiveAndFive_SameAsOneAndOne()
        {
            MaterialPool pool = BuildOk(MaterialTestData.Standard(), Stacks(5, 5)[0], Stacks(5, 5)[1]);

            Assert.AreEqual(60.0, PercentOf(pool, "reward_coin"), Tolerance);
            Assert.AreEqual(25.0, PercentOf(pool, "reward_rainbow_star"), Tolerance);
            Assert.AreEqual(15.0, PercentOf(pool, "reward_dragon_eye"), Tolerance);
        }

        [Test]
        public void Weighted_NineLuskaOneKiel_IsNinetyTenMix()
        {
            MaterialPool pool = BuildOk(MaterialTestData.Standard(), Stacks(9, 1)[0], Stacks(9, 1)[1]);

            // Oko: 0,9 × 30 = 27. Gwiazda: 0,1 × 50 = 5. Moneta: 0,9 × 70 + 0,1 × 50 = 68.
            Assert.AreEqual(27.0, PercentOf(pool, "reward_dragon_eye"), Tolerance);
            Assert.AreEqual(5.0, PercentOf(pool, "reward_rainbow_star"), Tolerance);
            Assert.AreEqual(68.0, PercentOf(pool, "reward_coin"), Tolerance);
        }

        [Test]
        public void Weighted_NineLuskaOneKiel_KeepsExpectedEyesSameAsSeparateUse()
        {
            MaterialPool pool = BuildOk(MaterialTestData.Standard(), Stacks(9, 1)[0], Stacks(9, 1)[1]);

            // 10 losowań z puli łączonej dają średnio tyle oka, ile 9 losowań samej Łuski (9 × 30 % = 2,7).
            double expectedEyes = 10 * PercentOf(pool, "reward_dragon_eye") / 100.0;
            Assert.AreEqual(2.7, expectedEyes, Tolerance);
        }

        [Test]
        public void Weighted_OneLuskaNineKiel_FlipsTheProportions()
        {
            MaterialPool pool = BuildOk(MaterialTestData.Standard(), Stacks(1, 9)[0], Stacks(1, 9)[1]);

            Assert.AreEqual(3.0, PercentOf(pool, "reward_dragon_eye"), Tolerance);
            Assert.AreEqual(45.0, PercentOf(pool, "reward_rainbow_star"), Tolerance);
            Assert.AreEqual(52.0, PercentOf(pool, "reward_coin"), Tolerance);
        }

        [Test]
        public void Weighted_SingleMaterialAnyCount_DoesNotChangeThePool()
        {
            MaterialPool one = BuildOk(MaterialTestData.Standard(), new MaterialStack(MaterialTestData.LuskaId, 1));
            MaterialPool ten = BuildOk(MaterialTestData.Standard(), new MaterialStack(MaterialTestData.LuskaId, 10));

            Assert.AreEqual(30.0, PercentOf(one, "reward_dragon_eye"), Tolerance);
            Assert.AreEqual(30.0, PercentOf(ten, "reward_dragon_eye"), Tolerance);
            Assert.AreEqual(70.0, PercentOf(ten, "reward_coin"), Tolerance);
        }

        [Test]
        public void Build_IdsOverload_MatchesWeightedWithOnePieceEach()
        {
            MaterialConfig config = MaterialTestData.Standard();
            MaterialPoolResult byIds = MaterialPoolBuilder.Build(config,
                MaterialTestData.Ids(MaterialTestData.LuskaId, MaterialTestData.KielId));
            MaterialPool weighted = BuildOk(config, Stacks(1, 1)[0], Stacks(1, 1)[1]);

            Assert.IsTrue(byIds.Success);
            Assert.AreEqual(weighted.Entries.Count, byIds.Pool.Entries.Count);
            for (int i = 0; i < weighted.Percentages.Count; i++)
                Assert.AreEqual(weighted.Percentages[i], byIds.Pool.Percentages[i], Tolerance);
        }

        [Test]
        public void Weighted_HugeCounts_DoNotOverflowAndKeepProportions()
        {
            var stacks = new[]
            {
                new MaterialStack(MaterialTestData.LuskaId, int.MaxValue),
                new MaterialStack(MaterialTestData.KielId, 1)
            };

            MaterialPool pool = BuildOk(MaterialTestData.Standard(), stacks);

            foreach (int weight in pool.Weights)
                Assert.GreaterOrEqual(weight, 1);
            Assert.AreEqual(30.0, PercentOf(pool, "reward_dragon_eye"), 0.01);
        }

        // ---------------------------------------------------------------- dropy tylko w mieszance

        private static readonly DropRule MixOnly = new DropRule(true, null);

        private static MaterialConfig MixConfig()
        {
            MaterialSnapshot a = MaterialTestData.MatR(A, "A", new[] { DropRule.None, MixOnly },
                MaterialTestData.Drop("reward_x", Rarity.Common, 1, 5000),
                MaterialTestData.Drop("reward_bonus", Rarity.Rare, 1, 5000));
            MaterialSnapshot b = MaterialTestData.Mat(B, "B", MaterialTestData.Drop("reward_y", Rarity.Common, 1, 10000));
            return MaterialTestData.Config(5, 1, new[] { a, b });
        }

        [Test]
        public void MixOnlyDrop_AloneIsHidden()
        {
            MaterialPool pool = BuildOk(MixConfig(), new MaterialStack(A, 3));

            Assert.AreEqual(1, pool.Entries.Count);
            Assert.AreEqual("reward_x", pool.Entries[0].RewardId);
            Assert.AreEqual(100.0, pool.Percentages[0], Tolerance);
            Assert.IsFalse(pool.MixEntries[0]);
        }

        [Test]
        public void MixOnlyDrop_WithAnotherKind_JoinsThePoolAndIsMarked()
        {
            MaterialPool pool = BuildOk(MixConfig(), new MaterialStack(A, 1), new MaterialStack(B, 1));

            Assert.AreEqual(3, pool.Entries.Count);
            Assert.AreEqual(25.0, PercentOf(pool, "reward_x"), Tolerance);
            Assert.AreEqual(25.0, PercentOf(pool, "reward_bonus"), Tolerance);
            Assert.AreEqual(50.0, PercentOf(pool, "reward_y"), Tolerance);
            Assert.IsTrue(MixOf(pool, "reward_bonus"));
            Assert.IsFalse(MixOf(pool, "reward_x"));
            Assert.IsFalse(MixOf(pool, "reward_y"));
        }

        [Test]
        public void MixOnlyDrop_SeveralPiecesOfOneKind_StillCountsAsAlone()
        {
            MaterialPool pool = BuildOk(MixConfig(), new MaterialStack(A, 10));

            Assert.AreEqual(1, pool.Entries.Count);
        }

        [Test]
        public void MixOnlyMaterial_AloneFailsWithHelpfulMessage()
        {
            MaterialSnapshot only = MaterialTestData.MatR("m_d", "D", new[] { MixOnly },
                MaterialTestData.Drop("reward_z", Rarity.Rare, 1, 10000));
            MaterialSnapshot b = MaterialTestData.Mat(B, "B", MaterialTestData.Drop("reward_y", Rarity.Common, 1, 10000));
            MaterialConfig config = MaterialTestData.Config(5, 1, new[] { only, b });

            MaterialPoolResult alone = MaterialPoolBuilder.BuildWeighted(config, new[] { new MaterialStack("m_d", 1) });
            MaterialPoolResult together = MaterialPoolBuilder.BuildWeighted(config,
                new[] { new MaterialStack("m_d", 1), new MaterialStack(B, 1) });

            Assert.IsFalse(alone.Success);
            Assert.AreEqual(MaterialError.EmptyDropTable, alone.Error);
            StringAssert.Contains("w mieszance", alone.Message);
            Assert.IsTrue(together.Success, together.Message);
            Assert.AreEqual(50.0, PercentOf(together.Pool, "reward_z"), Tolerance);
        }

        [Test]
        public void MixedDropMergedWithPlainDrop_IsNotMarked()
        {
            MaterialSnapshot a = MaterialTestData.MatR(A, "A", new[] { DropRule.None, MixOnly },
                MaterialTestData.Drop("reward_x", Rarity.Common, 1, 5000),
                MaterialTestData.Drop("reward_x", Rarity.Common, 1, 5000));
            MaterialSnapshot b = MaterialTestData.Mat(B, "B", MaterialTestData.Drop("reward_y", Rarity.Common, 1, 10000));
            MaterialConfig config = MaterialTestData.Config(5, 1, new[] { a, b });

            MaterialPool pool = BuildOk(config, new MaterialStack(A, 1), new MaterialStack(B, 1));

            Assert.AreEqual(2, pool.Entries.Count);
            Assert.AreEqual(50.0, PercentOf(pool, "reward_x"), Tolerance);
            Assert.IsFalse(MixOf(pool, "reward_x"));
        }

        // ---------------------------------------------------------------- dropy „tylko razem z”

        private static MaterialConfig OnlyWithConfig()
        {
            var needsB = new DropRule(false, new[] { B });
            MaterialSnapshot a = MaterialTestData.MatR(A, "A", new[] { DropRule.None, needsB },
                MaterialTestData.Drop("reward_x", Rarity.Common, 1, 5000),
                MaterialTestData.Drop("reward_bonus", Rarity.Rare, 1, 5000));
            MaterialSnapshot b = MaterialTestData.Mat(B, "B", MaterialTestData.Drop("reward_y", Rarity.Common, 1, 10000));
            MaterialSnapshot c = MaterialTestData.Mat(C, "C", MaterialTestData.Drop("reward_z", Rarity.Common, 1, 10000));
            return MaterialTestData.Config(5, 1, new[] { a, b, c });
        }

        [Test]
        public void OnlyWith_WrongPartner_KeepsDropLocked()
        {
            MaterialPool pool = BuildOk(OnlyWithConfig(), new MaterialStack(A, 1), new MaterialStack(C, 1));

            Assert.AreEqual(2, pool.Entries.Count);
            foreach (PoolEntrySnapshot entry in pool.Entries)
                Assert.AreNotEqual("reward_bonus", entry.RewardId);
        }

        [Test]
        public void OnlyWith_RightPartner_UnlocksDrop()
        {
            MaterialPool pool = BuildOk(OnlyWithConfig(), new MaterialStack(A, 1), new MaterialStack(B, 1));

            Assert.AreEqual(25.0, PercentOf(pool, "reward_bonus"), Tolerance);
            Assert.IsTrue(MixOf(pool, "reward_bonus"));
        }

        [Test]
        public void OnlyWith_ThreeKinds_StillUnlocksWhenPartnerIsPresent()
        {
            MaterialPool pool = BuildOk(OnlyWithConfig(),
                new MaterialStack(A, 1), new MaterialStack(B, 1), new MaterialStack(C, 1));

            Assert.IsTrue(PercentOf(pool, "reward_bonus") > 0);
        }

        [Test]
        public void OnlyWith_DropWithZeroStrength_NeverCounts()
        {
            var needsB = new DropRule(false, new[] { B });
            MaterialSnapshot a = MaterialTestData.MatR(A, "A", new[] { DropRule.None, needsB },
                MaterialTestData.Drop("reward_x", Rarity.Common, 1, 5000),
                MaterialTestData.Drop("reward_bonus", Rarity.Rare, 1, 0));
            MaterialSnapshot b = MaterialTestData.Mat(B, "B", MaterialTestData.Drop("reward_y", Rarity.Common, 1, 10000));
            MaterialConfig config = MaterialTestData.Config(5, 1, new[] { a, b });

            MaterialPool pool = BuildOk(config, new MaterialStack(A, 1), new MaterialStack(B, 1));

            Assert.AreEqual(2, pool.Entries.Count);
        }

        // ---------------------------------------------------------------- silnik i widok

        [Test]
        public void Engine_MixedUse_CanDropTheMixOnlyReward()
        {
            PlayerState state = new PlayerState();
            state.AddMaterial(A, 1);
            state.AddMaterial(B, 1);

            // Wagi po skróceniu: reward_x 1, reward_bonus 1, reward_y 2. Rzut 1 = reward_bonus.
            MaterialUseResult result = MaterialEngine.Use(state, MixConfig(),
                new[] { new MaterialStack(A, 1), new MaterialStack(B, 1) }, new ScriptedRandom(1, 3));

            Assert.IsTrue(result.Success, result.Message);
            Assert.AreEqual("reward_bonus", result.Outcomes[0].RewardId);
            Assert.AreEqual("reward_y", result.Outcomes[1].RewardId);
        }

        [Test]
        public void Engine_AloneNeverDropsTheMixOnlyReward()
        {
            PlayerState state = new PlayerState();
            state.AddMaterial(A, 5);

            MaterialUseResult result = MaterialEngine.Use(state, MixConfig(),
                new[] { new MaterialStack(A, 5) }, new SplitMix64Random(7));

            Assert.IsTrue(result.Success, result.Message);
            foreach (PullOutcome outcome in result.Outcomes)
                Assert.AreEqual("reward_x", outcome.RewardId);
        }

        [Test]
        public void Engine_PiecesWeightThePool()
        {
            PlayerState state = new PlayerState();
            state.AddMaterial(MaterialTestData.LuskaId, 9);
            state.AddMaterial(MaterialTestData.KielId, 1);

            // Pula 9+1: moneta 68, gwiazda 5, oko 27 (wpisy: moneta, gwiazda, oko; po skróceniu 68 / 5 / 27, suma 100).
            // Rzut 67 = ostatnia moneta, 68 = gwiazda, 73 = oko.
            MaterialUseResult result = MaterialEngine.Use(state, MaterialTestData.Standard(), Stacks(9, 1),
                new ScriptedRandom(67, 68, 73, 0, 0, 0, 0, 0, 0, 0));

            Assert.IsTrue(result.Success, result.Message);
            Assert.AreEqual("reward_coin", result.Outcomes[0].RewardId);
            Assert.AreEqual("reward_rainbow_star", result.Outcomes[1].RewardId);
            Assert.AreEqual("reward_dragon_eye", result.Outcomes[2].RewardId);
        }

        [Test]
        public void View_MarksMixOnlyRows()
        {
            PlayerState state = new PlayerState();
            state.AddMaterial(A, 2);
            state.AddMaterial(B, 2);

            MaterialView mixed = MaterialView.Create(state, MixConfig(),
                new[] { new MaterialStack(A, 1), new MaterialStack(B, 1) });
            MaterialView alone = MaterialView.Create(state, MixConfig(), new[] { new MaterialStack(A, 1) });

            Assert.IsTrue(mixed.PoolValid, mixed.PoolMessage);
            int marked = 0;
            foreach (MaterialPoolRowView row in mixed.PoolRows)
            {
                if (row.IsMixBonus)
                    marked++;
            }
            Assert.AreEqual(1, marked);

            Assert.IsTrue(alone.PoolValid, alone.PoolMessage);
            foreach (MaterialPoolRowView row in alone.PoolRows)
                Assert.IsFalse(row.IsMixBonus);
        }

        // ---------------------------------------------------------------- assety: fabryka i kontrola projektu

        private readonly TestAssets assets = new TestAssets();

        [TearDown]
        public void TearDown()
        {
            assets.DestroyAll();
        }

        private StatueDefinition NewStatue()
        {
            RewardDefinition coin = assets.Reward("reward_coin", Rarity.Common, "Moneta");
            RewardPool pool = assets.Pool("Pula", assets.Entry(coin, 5, 10));
            return assets.Statue("statue_materialy", "Statua materiałów", pool);
        }

        [Test]
        public void Factory_MapsMixOnlyAndOnlyWithToRules()
        {
            StatueDefinition statue = NewStatue();
            RewardDefinition x = assets.Reward("reward_x", Rarity.Common, "X");
            RewardDefinition bonus = assets.Reward("reward_bonus", Rarity.Rare, "Bonus");
            MaterialDefinition other = assets.Material("material_b", "B", "Potwór B", assets.Drop(x, 1, 100));
            MaterialDefinition main = assets.Material("material_a", "A", "Potwór A",
                assets.Drop(x, 1, 100),
                assets.ConditionalDrop(bonus, 1, 100, true),
                assets.ConditionalDrop(bonus, 2, 100, false, other));
            assets.SetMaterials(statue, new[] { main, other }, 5, 1);

            MaterialConfig config = MaterialConfigFactory.FromStatue(statue);

            MaterialSnapshot material = config.Find("material_a");
            Assert.AreEqual(3, material.Rules.Count);
            Assert.IsFalse(material.Rules[0].IsConditional);
            Assert.IsTrue(material.Rules[1].MixOnly);
            Assert.IsFalse(material.Rules[2].MixOnly);
            Assert.AreEqual(1, material.Rules[2].OnlyWith.Count);
            Assert.AreEqual("material_b", material.Rules[2].OnlyWith[0]);
        }

        [Test]
        public void Validator_MixOnlyOnStatueWithOneKind_WarnsUnreachable()
        {
            StatueDefinition statue = NewStatue();
            RewardDefinition bonus = assets.Reward("reward_bonus", Rarity.Rare, "Bonus");
            MaterialDefinition main = assets.Material("material_a", "A", "Potwór A",
                assets.ConditionalDrop(bonus, 1, 100, true));
            assets.SetMaterials(statue, new[] { main }, 5, 1);

            List<ProjectIssue> issues = MaterialValidator.Validate(new[] { main }, new[] { statue });

            int count = 0;
            foreach (ProjectIssue issue in issues)
            {
                if (issue.Issue.Code == IssueCode.DropConditionUnreachable)
                {
                    count++;
                    Assert.AreEqual(IssueSeverity.Warning, issue.Issue.Severity);
                }
            }
            Assert.AreEqual(1, count);
        }

        [Test]
        public void Validator_OnlyWithNotAcceptedByStatue_Warns()
        {
            StatueDefinition statue = NewStatue();
            RewardDefinition bonus = assets.Reward("reward_bonus", Rarity.Rare, "Bonus");
            MaterialDefinition outsider = assets.Material("material_c", "C", "Potwór C", assets.Drop(bonus, 1, 100));
            MaterialDefinition partner = assets.Material("material_b", "B", "Potwór B", assets.Drop(bonus, 1, 100));
            MaterialDefinition main = assets.Material("material_a", "A", "Potwór A",
                assets.ConditionalDrop(bonus, 1, 100, false, outsider));
            assets.SetMaterials(statue, new[] { main, partner }, 5, 1);

            List<ProjectIssue> issues = MaterialValidator.Validate(new[] { main, partner, outsider }, new[] { statue });

            bool found = false;
            foreach (ProjectIssue issue in issues)
            {
                if (issue.Issue.Code == IssueCode.DropConditionUnreachable)
                {
                    found = true;
                    StringAssert.Contains("nie przyjmuje", issue.Issue.Message);
                }
            }
            Assert.IsTrue(found);
        }

        [Test]
        public void Validator_ReachableMixDrop_NoWarning()
        {
            StatueDefinition statue = NewStatue();
            RewardDefinition bonus = assets.Reward("reward_bonus", Rarity.Rare, "Bonus");
            MaterialDefinition partner = assets.Material("material_b", "B", "Potwór B", assets.Drop(bonus, 1, 100));
            MaterialDefinition main = assets.Material("material_a", "A", "Potwór A",
                assets.ConditionalDrop(bonus, 1, 100, true));
            assets.SetMaterials(statue, new[] { main, partner }, 5, 1);

            List<ProjectIssue> issues = MaterialValidator.Validate(new[] { main, partner }, new[] { statue });

            foreach (ProjectIssue issue in issues)
                Assert.AreNotEqual(IssueCode.DropConditionUnreachable, issue.Issue.Code);
        }
    }
}
