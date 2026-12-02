using NUnit.Framework;

namespace StatuaNagrod.Tests
{
    // Widok materiałów: co pokazuje okno gracza przy danym stanie kieszeni i wyborze.
    public class MaterialViewTests
    {
        private const double Tolerance = 1e-9;

        private static MaterialSlotView Slot(MaterialView view, string materialId)
        {
            foreach (MaterialSlotView slot in view.Slots)
            {
                if (slot.MaterialId == materialId)
                    return slot;
            }
            Assert.Fail("Brak slotu " + materialId);
            return null;
        }

        [Test]
        public void Create_SlotsShowOwnedAndToggleability()
        {
            PlayerState state = MaterialTestData.Stocked(2, 0);

            MaterialView view = MaterialView.Create(state, MaterialTestData.Standard(), MaterialTestData.Ids());

            Assert.AreEqual(2, view.Slots.Count);
            Assert.AreEqual(MaterialTestData.LuskaId, view.Slots[0].MaterialId);
            Assert.AreEqual(2, Slot(view, MaterialTestData.LuskaId).Owned);
            Assert.AreEqual(0, Slot(view, MaterialTestData.KielId).Owned);
            Assert.IsTrue(Slot(view, MaterialTestData.LuskaId).CanToggle);
            Assert.IsFalse(Slot(view, MaterialTestData.KielId).CanToggle);
        }

        [Test]
        public void Create_AtMaxSelected_UnselectedSlotsCannotToggle()
        {
            MaterialConfig config = MaterialTestData.Config(1, 1,
                new[] { MaterialTestData.LuskaSmoka(), MaterialTestData.KielWilka() });

            MaterialView view = MaterialView.Create(MaterialTestData.Stocked(), config,
                MaterialTestData.Ids(MaterialTestData.LuskaId));

            Assert.AreEqual(1, view.SelectedCount);
            Assert.AreEqual(1, view.MaxMaterials);
            Assert.IsTrue(Slot(view, MaterialTestData.LuskaId).Selected);
            Assert.IsTrue(Slot(view, MaterialTestData.LuskaId).CanToggle);
            Assert.IsFalse(Slot(view, MaterialTestData.KielId).Selected);
            Assert.IsFalse(Slot(view, MaterialTestData.KielId).CanToggle);
        }

        [Test]
        public void Create_TwoSelected_ShowsSpecExamplePool()
        {
            MaterialView view = MaterialView.Create(MaterialTestData.Stocked(), MaterialTestData.Standard(),
                MaterialTestData.Ids(MaterialTestData.KielId, MaterialTestData.LuskaId));

            Assert.IsTrue(view.PoolValid);
            Assert.IsFalse(view.IsManualPool);
            Assert.AreEqual(2, view.SelectedCount);
            Assert.AreEqual(2, view.Draws);
            Assert.IsTrue(view.CanUse);
            Assert.AreEqual(string.Empty, view.UseBlockedReason);
            Assert.AreEqual(3, view.PoolRows.Count);
            Assert.AreEqual("Nazwa reward_coin", view.PoolRows[0].RewardName);
            Assert.AreEqual(100, view.PoolRows[0].Amount);
            Assert.AreEqual(60.0, view.PoolRows[0].Percent, Tolerance);
            Assert.AreEqual(PoolChances.FormatPercent(60.0), view.PoolRows[0].PercentText);
            Assert.AreEqual(25.0, view.PoolRows[1].Percent, Tolerance);
            Assert.AreEqual(PoolChances.FormatPercent(25.0), view.PoolRows[1].PercentText);
            Assert.AreEqual(15.0, view.PoolRows[2].Percent, Tolerance);
            Assert.AreEqual(Rarity.Rare, view.PoolRows[2].Rarity);
        }

        [Test]
        public void Create_ManualCombination_FlagsManualPool()
        {
            MaterialConfig config = MaterialTestData.Config(5, 1,
                new[] { MaterialTestData.LuskaSmoka(), MaterialTestData.KielWilka() },
                new[]
                {
                    MaterialTestData.Combo(MaterialTestData.Ids(MaterialTestData.LuskaId, MaterialTestData.KielId),
                        MaterialTestData.Drop("reward_rainbow_star", Rarity.Legendary, 3, 1000),
                        MaterialTestData.Drop("reward_coin", Rarity.Common, 100, 3000))
                });

            MaterialView view = MaterialView.Create(MaterialTestData.Stocked(), config,
                MaterialTestData.Ids(MaterialTestData.LuskaId, MaterialTestData.KielId));

            Assert.IsTrue(view.PoolValid);
            Assert.IsTrue(view.IsManualPool);
            Assert.AreEqual(2, view.PoolRows.Count);
            Assert.AreEqual(25.0, view.PoolRows[0].Percent, Tolerance);
            Assert.AreEqual(75.0, view.PoolRows[1].Percent, Tolerance);
        }

        [Test]
        public void Create_NothingSelected_ShowsHint()
        {
            MaterialView view = MaterialView.Create(MaterialTestData.Stocked(), MaterialTestData.Standard(),
                MaterialTestData.Ids());

            Assert.IsFalse(view.PoolValid);
            Assert.AreEqual("Włóż materiały, a statua policzy pulę.", view.PoolMessage);
            Assert.AreEqual(0, view.PoolRows.Count);
            Assert.AreEqual(0, view.Draws);
            Assert.IsFalse(view.CanUse);
            Assert.AreEqual(view.PoolMessage, view.UseBlockedReason);
        }

        [Test]
        public void Create_UnknownSelectedId_IsIgnored()
        {
            PlayerState state = MaterialTestData.Stocked();
            state.AddMaterial("stare_id", 3);

            MaterialView view = null;
            Assert.DoesNotThrow(() => view = MaterialView.Create(state, MaterialTestData.Standard(),
                MaterialTestData.Ids("stare_id")));

            Assert.AreEqual(0, view.SelectedCount);
            Assert.AreEqual(2, view.Slots.Count);
            Assert.IsFalse(view.CanUse);
            foreach (MaterialSlotView slot in view.Slots)
            {
                Assert.AreNotEqual("stare_id", slot.MaterialId);
                Assert.IsFalse(slot.Selected);
            }
        }

        [Test]
        public void Create_SelectedNotOwned_CannotUse()
        {
            MaterialView view = MaterialView.Create(MaterialTestData.Stocked(5, 0), MaterialTestData.Standard(),
                MaterialTestData.Ids(MaterialTestData.LuskaId, MaterialTestData.KielId));

            Assert.IsTrue(view.PoolValid);
            Assert.IsFalse(view.CanUse);
            StringAssert.Contains("Kieł Wilka", view.UseBlockedReason);
            Assert.AreEqual(3, view.PoolRows.Count);
        }

        [Test]
        public void Create_EmptyDropTable_PoolInvalidWithMessage()
        {
            MaterialConfig config = MaterialTestData.Config(5, 1, new[]
            {
                MaterialTestData.Mat("material_pusty", "Pusty Kamień",
                    MaterialTestData.Drop("reward_coin", Rarity.Common, 10, 0))
            });
            PlayerState state = new PlayerState();
            state.AddMaterial("material_pusty", 1);

            MaterialView view = MaterialView.Create(state, config, MaterialTestData.Ids("material_pusty"));

            Assert.IsFalse(view.PoolValid);
            Assert.IsFalse(view.CanUse);
            StringAssert.Contains("Pusty Kamień", view.PoolMessage);
            Assert.AreEqual(view.PoolMessage, view.UseBlockedReason);
            Assert.AreEqual(0, view.PoolRows.Count);
        }

        // ---------------------------------------------------------------- ilości (stosy) materiałów

        [Test]
        public void Create_Stacks_CountsPiecesDrawsAndSelectionText()
        {
            var selection = new[]
            {
                new MaterialStack(MaterialTestData.LuskaId, 3),
                new MaterialStack(MaterialTestData.KielId, 2)
            };

            MaterialView view = MaterialView.Create(MaterialTestData.Stocked(), MaterialTestData.Standard(), selection);

            Assert.AreEqual(2, view.SelectedCount);
            Assert.AreEqual(5, view.TotalPieces);
            Assert.AreEqual(10, view.MaxPieces);
            Assert.AreEqual(5, view.Draws);
            Assert.AreEqual(3, Slot(view, MaterialTestData.LuskaId).Count);
            Assert.AreEqual("Łuska Smoka ×3, Kieł Wilka ×2", view.SelectionText);
            Assert.IsTrue(view.CanUse, view.UseBlockedReason);
        }

        [Test]
        public void Create_Stacks_IncreaseStopsAtOwnedAndDecreaseNeedsSelection()
        {
            var selection = new[] { new MaterialStack(MaterialTestData.LuskaId, 2) };

            MaterialView view = MaterialView.Create(MaterialTestData.Stocked(2, 5), MaterialTestData.Standard(), selection);

            MaterialSlotView luska = Slot(view, MaterialTestData.LuskaId);
            Assert.IsFalse(luska.CanIncrease);
            Assert.IsTrue(luska.CanDecrease);
            MaterialSlotView kiel = Slot(view, MaterialTestData.KielId);
            Assert.IsTrue(kiel.CanIncrease);
            Assert.IsFalse(kiel.CanDecrease);
        }

        [Test]
        public void Create_Stacks_AtMaxPieces_NoSlotCanIncrease()
        {
            var selection = new[] { new MaterialStack(MaterialTestData.LuskaId, 10) };

            MaterialView view = MaterialView.Create(MaterialTestData.Stocked(20, 20), MaterialTestData.Standard(), selection);

            Assert.AreEqual(10, view.TotalPieces);
            Assert.IsFalse(Slot(view, MaterialTestData.LuskaId).CanIncrease);
            Assert.IsFalse(Slot(view, MaterialTestData.KielId).CanIncrease);
            Assert.IsTrue(view.CanUse, view.UseBlockedReason);
        }

        [Test]
        public void Create_Stacks_MoreThanOwned_BlocksUseWithReason()
        {
            var selection = new[] { new MaterialStack(MaterialTestData.LuskaId, 4) };

            MaterialView view = MaterialView.Create(MaterialTestData.Stocked(3, 5), MaterialTestData.Standard(), selection);

            Assert.IsTrue(view.PoolValid);
            Assert.IsFalse(view.CanUse);
            StringAssert.Contains("potrzeba 4, masz 3", view.UseBlockedReason);
        }

        [Test]
        public void Create_Stacks_OverMaxPieces_BlocksUse()
        {
            var selection = new[]
            {
                new MaterialStack(MaterialTestData.LuskaId, 6),
                new MaterialStack(MaterialTestData.KielId, 5)
            };

            MaterialView view = MaterialView.Create(MaterialTestData.Stocked(20, 20), MaterialTestData.Standard(), selection);

            Assert.IsFalse(view.CanUse);
            StringAssert.Contains("Za dużo sztuk", view.UseBlockedReason);
        }

        [Test]
        public void Create_Stacks_IgnoresUnknownDuplicateAndZeroCount()
        {
            var selection = new[]
            {
                new MaterialStack("material_nieznany", 3),
                new MaterialStack(MaterialTestData.LuskaId, 2),
                new MaterialStack(MaterialTestData.LuskaId, 4),
                new MaterialStack(MaterialTestData.KielId, 0)
            };

            MaterialView view = MaterialView.Create(MaterialTestData.Stocked(), MaterialTestData.Standard(), selection);

            Assert.AreEqual(1, view.SelectedCount);
            Assert.AreEqual(2, view.TotalPieces);
            Assert.AreEqual(2, Slot(view, MaterialTestData.LuskaId).Count);
        }
    }
}
