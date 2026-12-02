using NUnit.Framework;

namespace StatuaNagrod.Tests
{
    // Naprawa stanu wczytanego z pliku, który ktoś zmienił ręcznie albo który się uszkodził.
    public class PlayerStateSanitizeTests
    {
        [Test]
        public void NegativeTokensAndPulls_AreZeroed()
        {
            var state = new PlayerState { tokens = -3, totalPulls = -8 };

            state.Sanitize();

            Assert.AreEqual(0, state.tokens);
            Assert.AreEqual(0L, state.totalPulls);
        }

        [Test]
        public void ValidState_IsLeftAlone()
        {
            var state = new PlayerState { tokens = 50, totalPulls = 4 };
            state.AddReward("a", 2);
            state.AddMaterial("m", 3);
            state.SetMisses("s", 5);

            state.Sanitize();

            Assert.AreEqual(50, state.tokens);
            Assert.AreEqual(4L, state.totalPulls);
            Assert.AreEqual(2, state.GetAmount("a"));
            Assert.AreEqual(3, state.GetMaterialAmount("m"));
            Assert.AreEqual(5, state.GetMisses("s"));
        }

        [Test]
        public void Inventory_DropsEmptyBadAndMergesDuplicates()
        {
            var state = new PlayerState();
            state.inventory.Add(null);
            state.inventory.Add(new InventoryEntry { rewardId = "", amount = 3 });
            state.inventory.Add(new InventoryEntry { rewardId = null, amount = 3 });
            state.inventory.Add(new InventoryEntry { rewardId = "a", amount = 0 });
            state.inventory.Add(new InventoryEntry { rewardId = "b", amount = -2 });
            state.inventory.Add(new InventoryEntry { rewardId = "c", amount = 2 });
            state.inventory.Add(new InventoryEntry { rewardId = "c", amount = 3 });

            state.Sanitize();

            Assert.AreEqual(1, state.inventory.Count);
            Assert.AreEqual("c", state.inventory[0].rewardId);
            Assert.AreEqual(5, state.inventory[0].amount);
        }

        [Test]
        public void Materials_DropsEmptyBadAndMergesDuplicates()
        {
            var state = new PlayerState();
            state.materials.Add(null);
            state.materials.Add(new MaterialEntry { materialId = "", amount = 3 });
            state.materials.Add(new MaterialEntry { materialId = "x", amount = -1 });
            state.materials.Add(new MaterialEntry { materialId = "y", amount = 1 });
            state.materials.Add(new MaterialEntry { materialId = "y", amount = 4 });

            state.Sanitize();

            Assert.AreEqual(1, state.materials.Count);
            Assert.AreEqual(5, state.GetMaterialAmount("y"));
        }

        [Test]
        public void Progress_KeepsFirstDuplicateAndClampsNegative()
        {
            var state = new PlayerState();
            state.progress.Add(null);
            state.progress.Add(new StatueProgress { statueId = "", missesSinceRare = 4 });
            state.progress.Add(new StatueProgress { statueId = "s", missesSinceRare = 7 });
            state.progress.Add(new StatueProgress { statueId = "s", missesSinceRare = 99 });
            state.progress.Add(new StatueProgress { statueId = "t", missesSinceRare = -6 });

            state.Sanitize();

            Assert.AreEqual(2, state.progress.Count);
            Assert.AreEqual(7, state.GetMisses("s"));
            Assert.AreEqual(0, state.GetMisses("t"));
        }

        [Test]
        public void History_IsTrimmedToTheNewestEntries()
        {
            var state = new PlayerState();
            for (int i = 1; i <= PlayerState.MaxHistory + 10; i++)
                state.history.Add(new PullRecord { number = i, rewardId = "a", amount = 1 });

            state.Sanitize();

            Assert.AreEqual(PlayerState.MaxHistory, state.history.Count);
            Assert.AreEqual(11L, state.history[0].number);
            Assert.AreEqual((long)(PlayerState.MaxHistory + 10), state.history[state.history.Count - 1].number);
        }

        [Test]
        public void History_DropsNullAndFixesUnknownRarityAndNegativeAmount()
        {
            var state = new PlayerState();
            state.history.Add(null);
            state.history.Add(new PullRecord { number = 1, rarity = (Rarity)99, amount = -4 });

            state.Sanitize();

            Assert.AreEqual(1, state.history.Count);
            Assert.AreEqual(Rarity.Common, state.history[0].rarity);
            Assert.AreEqual(0, state.history[0].amount);
        }

        [Test]
        public void NullLists_BecomeEmptyLists()
        {
            var state = new PlayerState
            {
                inventory = null,
                materials = null,
                progress = null,
                history = null
            };

            state.Sanitize();

            Assert.IsNotNull(state.inventory);
            Assert.IsNotNull(state.materials);
            Assert.IsNotNull(state.progress);
            Assert.IsNotNull(state.history);
            Assert.AreEqual(0, state.history.Count);
        }
    }
}
