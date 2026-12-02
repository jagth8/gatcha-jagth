using NUnit.Framework;

namespace StatuaNagrod.Tests
{
    // Losowanie z materiałów. Pula ze specyfikacji po skróceniu wag to 12 / 5 / 3 (suma 20):
    // rzuty 0-11 = moneta ×100, 12-16 = tęczowa gwiazda ×3, 17-19 = oko smoka ×1.
    public class MaterialEngineTests
    {
        private static string[] BothIds()
        {
            return MaterialTestData.Ids(MaterialTestData.LuskaId, MaterialTestData.KielId);
        }

        [Test]
        public void Use_TwoMaterials_ConsumesOneEachAndDrawsTwice()
        {
            PlayerState state = MaterialTestData.Stocked();
            var rng = new ScriptedRandom(0, 19);

            MaterialUseResult result = MaterialEngine.Use(state, MaterialTestData.Standard(), BothIds(), rng);

            Assert.IsTrue(result.Success, result.Message);
            Assert.AreEqual(2, result.Outcomes.Count);
            Assert.AreEqual("reward_coin", result.Outcomes[0].RewardId);
            Assert.AreEqual(100, result.Outcomes[0].Amount);
            Assert.AreEqual("reward_dragon_eye", result.Outcomes[1].RewardId);
            Assert.AreEqual(1, result.Outcomes[1].Amount);
            Assert.AreEqual(2, result.MaterialsUsed);
            Assert.AreEqual(4, state.GetMaterialAmount(MaterialTestData.LuskaId));
            Assert.AreEqual(4, state.GetMaterialAmount(MaterialTestData.KielId));
            Assert.AreEqual(2, rng.Calls);
            Assert.AreEqual(100, state.GetAmount("reward_coin"));
            Assert.AreEqual(1, state.GetAmount("reward_dragon_eye"));
        }

        [Test]
        public void Use_DrawsPerMaterialThree_DrawsSixTimes()
        {
            PlayerState state = MaterialTestData.Stocked();
            var rng = new ScriptedRandom();
            MaterialConfig config = MaterialTestData.Config(5, 3,
                new[] { MaterialTestData.LuskaSmoka(), MaterialTestData.KielWilka() });

            MaterialUseResult result = MaterialEngine.Use(state, config, BothIds(), rng);

            Assert.IsTrue(result.Success, result.Message);
            Assert.AreEqual(6, result.Outcomes.Count);
            Assert.AreEqual(6, rng.Calls);
            Assert.AreEqual(4, state.GetMaterialAmount(MaterialTestData.LuskaId));
        }

        [Test]
        public void Use_WritesHistoryAndTotalPulls()
        {
            PlayerState state = MaterialTestData.Stocked();

            MaterialEngine.Use(state, MaterialTestData.Standard(), BothIds(), new ScriptedRandom(0, 19));

            Assert.AreEqual(2, state.totalPulls);
            Assert.AreEqual(2, state.history.Count);
            PullRecord last = state.history[state.history.Count - 1];
            Assert.AreEqual(2, last.number);
            Assert.AreEqual(MaterialTestData.StatueId, last.statueId);
            Assert.AreEqual(string.Empty, last.seasonId);
            Assert.AreEqual("reward_dragon_eye", last.rewardId);
            Assert.IsFalse(last.guaranteed);
        }

        [Test]
        public void Use_DoesNotTouchTokensOrGuaranteeCounter()
        {
            PlayerState state = MaterialTestData.Stocked();
            state.tokens = 12;
            state.SetMisses(MaterialTestData.StatueId, 7);

            MaterialEngine.Use(state, MaterialTestData.Standard(), BothIds(), new ScriptedRandom(0, 0));

            Assert.AreEqual(12, state.tokens);
            Assert.AreEqual(7, state.GetMisses(MaterialTestData.StatueId));
        }

        [Test]
        public void Use_NotEnoughOfOneMaterial_ChangesNothing()
        {
            PlayerState state = MaterialTestData.Stocked(5, 0);
            PlayerState before = state.Clone();
            var rng = new ScriptedRandom();

            MaterialUseResult result = MaterialEngine.Use(state, MaterialTestData.Standard(), BothIds(), rng);

            Assert.IsFalse(result.Success);
            Assert.AreEqual(MaterialError.NotEnoughMaterial, result.Error);
            StringAssert.Contains("Kieł Wilka", result.Message);
            TestData.AssertSameState(before, state);
            Assert.AreEqual(0, rng.Calls);
        }

        [Test]
        public void Use_EmptyDropTable_ChangesNothing()
        {
            PlayerState state = MaterialTestData.Stocked();
            PlayerState before = state.Clone();
            MaterialConfig config = MaterialTestData.Config(5, 1, new[]
            {
                MaterialTestData.Mat(MaterialTestData.LuskaId, "Łuska Smoka"),
                MaterialTestData.KielWilka()
            });
            var rng = new ScriptedRandom();

            MaterialUseResult result = MaterialEngine.Use(state, config, BothIds(), rng);

            Assert.AreEqual(MaterialError.EmptyDropTable, result.Error);
            StringAssert.Contains("Łuska Smoka", result.Message);
            TestData.AssertSameState(before, state);
            Assert.AreEqual(0, rng.Calls);
        }

        [Test]
        public void Use_DropWithoutRewardId_ChangesNothing()
        {
            PlayerState state = MaterialTestData.Stocked();
            PlayerState before = state.Clone();
            MaterialConfig config = MaterialTestData.Config(5, 1, new[]
            {
                MaterialTestData.Mat(MaterialTestData.LuskaId, "Łuska Smoka",
                    MaterialTestData.Drop(string.Empty, Rarity.Common, 1, 5000)),
                MaterialTestData.KielWilka()
            });
            var rng = new ScriptedRandom();

            MaterialUseResult result = MaterialEngine.Use(state, config, BothIds(), rng);

            Assert.AreEqual(MaterialError.InvalidDrop, result.Error);
            StringAssert.Contains("Łuska Smoka", result.Message);
            TestData.AssertSameState(before, state);
            Assert.AreEqual(0, state.inventory.Count);
            Assert.AreEqual(0, rng.Calls);
        }

        [Test]
        public void Use_DuplicateSelection_ChangesNothing()
        {
            PlayerState state = MaterialTestData.Stocked();
            PlayerState before = state.Clone();
            var rng = new ScriptedRandom();

            MaterialUseResult result = MaterialEngine.Use(state, MaterialTestData.Standard(),
                MaterialTestData.Ids(MaterialTestData.LuskaId, MaterialTestData.LuskaId), rng);

            Assert.AreEqual(MaterialError.InvalidSelection, result.Error);
            TestData.AssertSameState(before, state);
            Assert.AreEqual(0, rng.Calls);
        }

        [Test]
        public void Use_UnknownMaterialLeftInPocket_ChangesNothing()
        {
            PlayerState state = MaterialTestData.Stocked();
            state.AddMaterial("material_stare", 3);
            PlayerState before = state.Clone();
            var rng = new ScriptedRandom();

            MaterialUseResult result = MaterialEngine.Use(state, MaterialTestData.Standard(),
                MaterialTestData.Ids("material_stare"), rng);

            Assert.AreEqual(MaterialError.UnknownMaterial, result.Error);
            TestData.AssertSameState(before, state);
            Assert.AreEqual(0, rng.Calls);
        }

        [Test]
        public void Use_SameSeedTwice_SameResult()
        {
            PlayerState first = MaterialTestData.Stocked();
            PlayerState second = MaterialTestData.Stocked();

            MaterialUseResult a = MaterialEngine.Use(first, MaterialTestData.Standard(), BothIds(), new SplitMix64Random(42));
            MaterialUseResult b = MaterialEngine.Use(second, MaterialTestData.Standard(), BothIds(), new SplitMix64Random(42));

            Assert.IsTrue(a.Success);
            Assert.IsTrue(b.Success);
            Assert.AreEqual(a.Outcomes[0].RewardId, b.Outcomes[0].RewardId);
            Assert.AreEqual(a.Outcomes[1].RewardId, b.Outcomes[1].RewardId);
            TestData.AssertSameState(first, second);
        }

        [Test]
        public void Use_ManualCombination_UsesManualTable()
        {
            MaterialConfig config = MaterialTestData.Config(5, 1,
                new[] { MaterialTestData.LuskaSmoka(), MaterialTestData.KielWilka() },
                new[]
                {
                    MaterialTestData.Combo(BothIds(),
                        MaterialTestData.Drop("reward_coin", Rarity.Common, 100, 1),
                        MaterialTestData.Drop("reward_dragon_eye", Rarity.Rare, 1, 3))
                });
            PlayerState state = MaterialTestData.Stocked();

            // Waga 1 i 3 (suma 4): rzut 3 = oko smoka, rzut 0 = moneta.
            MaterialUseResult result = MaterialEngine.Use(state, config, BothIds(), new ScriptedRandom(3, 0));

            Assert.IsTrue(result.Success, result.Message);
            Assert.AreEqual("reward_dragon_eye", result.Outcomes[0].RewardId);
            Assert.AreEqual("reward_coin", result.Outcomes[1].RewardId);
        }

        [Test]
        public void Use_SingleMaterial_OneOutcome()
        {
            PlayerState state = MaterialTestData.Stocked();

            // Tabela Łuski Smoka po skróceniu: oko 3, moneta 7 (suma 10). Rzut 0 = oko smoka.
            MaterialUseResult result = MaterialEngine.Use(state, MaterialTestData.Standard(),
                MaterialTestData.Ids(MaterialTestData.LuskaId), new ScriptedRandom(0));

            Assert.IsTrue(result.Success, result.Message);
            Assert.AreEqual(1, result.Outcomes.Count);
            Assert.AreEqual("reward_dragon_eye", result.Outcomes[0].RewardId);
            Assert.AreEqual(4, state.GetMaterialAmount(MaterialTestData.LuskaId));
            Assert.AreEqual(5, state.GetMaterialAmount(MaterialTestData.KielId));
        }

        // ---------------------------------------------------------------- ilości (stosy) materiałów

        private static MaterialStack[] Stacks(int luska, int kiel)
        {
            var list = new System.Collections.Generic.List<MaterialStack>();
            if (luska != 0)
                list.Add(new MaterialStack(MaterialTestData.LuskaId, luska));
            if (kiel != 0)
                list.Add(new MaterialStack(MaterialTestData.KielId, kiel));
            return list.ToArray();
        }

        [Test]
        public void Use_FiveOfOneMaterial_ConsumesFiveAndDrawsFive()
        {
            PlayerState state = MaterialTestData.Stocked();
            var rng = new ScriptedRandom();

            MaterialUseResult result = MaterialEngine.Use(state, MaterialTestData.Standard(), Stacks(5, 0), rng);

            Assert.IsTrue(result.Success, result.Message);
            Assert.AreEqual(5, result.Outcomes.Count);
            Assert.AreEqual(5, result.MaterialsUsed);
            Assert.AreEqual(5, rng.Calls);
            Assert.AreEqual(0, state.GetMaterialAmount(MaterialTestData.LuskaId));
            Assert.AreEqual(5, state.GetMaterialAmount(MaterialTestData.KielId));
            Assert.AreEqual(5, state.totalPulls);
        }

        [Test]
        public void Use_FiveOfEach_DrawsTenFromCombinedPool()
        {
            PlayerState state = MaterialTestData.Stocked();
            var rng = new ScriptedRandom();

            MaterialUseResult result = MaterialEngine.Use(state, MaterialTestData.Standard(), Stacks(5, 5), rng);

            Assert.IsTrue(result.Success, result.Message);
            Assert.AreEqual(10, result.Outcomes.Count);
            Assert.AreEqual(10, rng.Calls);
            Assert.AreEqual(0, state.GetMaterialAmount(MaterialTestData.LuskaId));
            Assert.AreEqual(0, state.GetMaterialAmount(MaterialTestData.KielId));
            // Rzut 0 w puli łączonej (12 / 5 / 3) to moneta ×100.
            Assert.AreEqual(1000, state.GetAmount("reward_coin"));
        }

        [Test]
        public void Use_DrawsPerMaterialTwoWithStack_MultipliesByPieces()
        {
            PlayerState state = MaterialTestData.Stocked();
            var rng = new ScriptedRandom();
            MaterialConfig config = MaterialTestData.Config(5, 2,
                new[] { MaterialTestData.LuskaSmoka(), MaterialTestData.KielWilka() });

            MaterialUseResult result = MaterialEngine.Use(state, config, Stacks(3, 0), rng);

            Assert.IsTrue(result.Success, result.Message);
            Assert.AreEqual(6, result.Outcomes.Count);
            Assert.AreEqual(2, state.GetMaterialAmount(MaterialTestData.LuskaId));
        }

        [Test]
        public void Use_StackLargerThanOwned_ChangesNothing()
        {
            PlayerState state = MaterialTestData.Stocked(3, 5);
            PlayerState before = state.Clone();
            var rng = new ScriptedRandom();

            MaterialUseResult result = MaterialEngine.Use(state, MaterialTestData.Standard(), Stacks(4, 0), rng);

            Assert.IsFalse(result.Success);
            Assert.AreEqual(MaterialError.NotEnoughMaterial, result.Error);
            StringAssert.Contains("potrzeba 4, masz 3", result.Message);
            Assert.AreEqual(0, rng.Calls);
            TestData.AssertSameState(before, state);
        }

        [Test]
        public void Use_MoreThanMaxPieces_FailsAndChangesNothing()
        {
            PlayerState state = MaterialTestData.Stocked(20, 20);
            PlayerState before = state.Clone();
            var rng = new ScriptedRandom();

            // Domyślny limit to 10 sztuk, a tu jest 6 + 5.
            MaterialUseResult result = MaterialEngine.Use(state, MaterialTestData.Standard(), Stacks(6, 5), rng);

            Assert.IsFalse(result.Success);
            Assert.AreEqual(MaterialError.InvalidSelection, result.Error);
            Assert.AreEqual(0, rng.Calls);
            TestData.AssertSameState(before, state);
        }

        [Test]
        public void Use_TenPiecesExactly_IsAllowed()
        {
            PlayerState state = MaterialTestData.Stocked(20, 20);

            MaterialUseResult result = MaterialEngine.Use(state, MaterialTestData.Standard(), Stacks(5, 5), new ScriptedRandom());

            Assert.IsTrue(result.Success, result.Message);
        }

        [Test]
        public void Use_StackCountBelowOne_Fails()
        {
            PlayerState state = MaterialTestData.Stocked();
            PlayerState before = state.Clone();
            var stacks = new[] { new MaterialStack(MaterialTestData.LuskaId, 0) };

            MaterialUseResult result = MaterialEngine.Use(state, MaterialTestData.Standard(), stacks, new ScriptedRandom());

            Assert.IsFalse(result.Success);
            Assert.AreEqual(MaterialError.InvalidSelection, result.Error);
            TestData.AssertSameState(before, state);
        }
    }
}
