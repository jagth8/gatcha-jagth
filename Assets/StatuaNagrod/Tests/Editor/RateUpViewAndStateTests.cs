using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace StatuaNagrod.Tests
{
    // Okno gracza mówi, co zmienił poziom Ognika i mnożnik ilości (tekst i wiersze tabeli).
    public class RateUpViewTests
    {
        private static PullConfig ConfigWith(PullModifiers modifiers, params AppliedRateUp[] rateUps)
        {
            return ConfigNamed(null, modifiers, rateUps);
        }

        private static PullConfig ConfigNamed(string levelName, PullModifiers modifiers, params AppliedRateUp[] rateUps)
        {
            return new PullConfig("statue_test", "Statua statue_test", "Pula statue_test", "A", 1, 10, GuaranteeRule.Off,
                new[] { TestData.Coin(), TestData.Candy(), TestData.Dye() }, modifiers, new List<AppliedRateUp>(rateUps), levelName);
        }

        private static StatueView ViewOf(PullConfig config)
        {
            return StatueView.Create(TestData.Funded(100), config);
        }

        [Test]
        public void Create_WithoutModifiers_HasNoRateUpTextAndNoBonuses()
        {
            StatueView view = ViewOf(TestData.Standard());

            Assert.AreEqual(0, view.OgnikLevel);
            Assert.AreEqual(1, view.QuantityMultiplier);
            Assert.AreEqual(0, view.RateUps.Count);
            Assert.AreEqual(string.Empty, view.RateUpText);
            foreach (StatueRowView row in view.Rows)
                Assert.AreEqual(0, row.RateUpBonusPercent);
        }

        [Test]
        public void Create_WithRateUpAndMultiplier_DescribesBoth()
        {
            PullConfig config = ConfigWith(new PullModifiers(2, 10),
                new AppliedRateUp("reward_rare_dye", "Nazwa reward_rare_dye", 40));

            StatueView view = ViewOf(config);

            Assert.AreEqual(2, view.OgnikLevel);
            Assert.AreEqual(10, view.QuantityMultiplier);
            Assert.AreEqual("Poziom 2: większa szansa na Nazwa reward_rare_dye (+40 %). Ilość nagród ×10.", view.RateUpText);
        }

        [Test]
        public void Create_WithLevelName_UsesTheAuthorsName()
        {
            PullConfig config = ConfigNamed("Ognik", new PullModifiers(2),
                new AppliedRateUp("reward_rare_dye", "Nazwa reward_rare_dye", 40));

            StatueView view = ViewOf(config);

            Assert.AreEqual("Ognik", view.LevelName);
            Assert.AreEqual("Ognik poz. 2", view.LevelCaption);
            Assert.AreEqual("Ognik poz. 2: większa szansa na Nazwa reward_rare_dye (+40 %).", view.RateUpText);
        }

        [Test]
        public void Create_WithoutLevelName_FallsBackToGenericCaption()
        {
            StatueView view = ViewOf(ConfigWith(new PullModifiers(4)));

            Assert.AreEqual(string.Empty, view.LevelName);
            Assert.AreEqual("Poziom 4", view.LevelCaption);
        }

        [Test]
        public void Create_OnlyMultiplier_DescribesOnlyTheQuantity()
        {
            StatueView view = ViewOf(ConfigWith(new PullModifiers(0, 10)));

            Assert.AreEqual("Ilość nagród ×10.", view.RateUpText);
        }

        [Test]
        public void Create_SeveralRateUps_AreListedInOrder()
        {
            PullConfig config = ConfigWith(new PullModifiers(3),
                new AppliedRateUp("reward_candy", "Nazwa reward_candy", 20),
                new AppliedRateUp("reward_rare_dye", "Nazwa reward_rare_dye", 100));

            StatueView view = ViewOf(config);

            Assert.AreEqual("Poziom 3: większa szansa na Nazwa reward_candy (+20 %), Nazwa reward_rare_dye (+100 %).",
                view.RateUpText);
        }

        [Test]
        public void Create_LevelWithoutAppliedRateUps_HasNoText()
        {
            // Poziom Ognika jest, ale statua nie ma reguł (albo są wyłączone): nie ma czego pokazywać.
            StatueView view = ViewOf(ConfigWith(new PullModifiers(5)));

            Assert.AreEqual(5, view.OgnikLevel);
            Assert.AreEqual(string.Empty, view.RateUpText);
        }

        [Test]
        public void Create_RowsOfBoostedRewards_CarryTheBonus()
        {
            PullConfig config = ConfigWith(new PullModifiers(2),
                new AppliedRateUp("reward_rare_dye", "Nazwa reward_rare_dye", 40));

            StatueView view = ViewOf(config);

            Assert.AreEqual(0, view.Rows[0].RateUpBonusPercent);
            Assert.AreEqual(0, view.Rows[1].RateUpBonusPercent);
            Assert.AreEqual(40, view.Rows[2].RateUpBonusPercent);
        }

        [Test]
        public void Create_RateUpDoesNotBreakTheGuaranteeText()
        {
            var config = new PullConfig("statue_test", "S", "P", "A", 1, 10, new GuaranteeRule(true, 10, Rarity.Rare),
                new[] { TestData.Coin(), TestData.Candy(), TestData.Dye() }, new PullModifiers(2, 10),
                new List<AppliedRateUp> { new AppliedRateUp("reward_rare_dye", "Nazwa reward_rare_dye", 40) });

            StatueView view = ViewOf(config);

            Assert.IsTrue(view.GuaranteeEnabled);
            Assert.IsNotEmpty(view.GuaranteeText);
            Assert.IsNotEmpty(view.RateUpText);
        }
    }

    // Poziom Ognika w stanie gracza: wartość domyślna, kopiowanie, naprawa i zapis.
    public class PlayerStateOgnikLevelTests
    {
        // Koperta z poprawną sumą kontrolną dla podanego tekstu stanu (tak jak robi to SaveCodec.Serialize).
        private static string Wrap(string stateJson)
        {
            return JsonUtility.ToJson(new SaveEnvelope
            {
                version = SaveCodec.CurrentVersion,
                checksum = SaveCodec.Checksum(stateJson),
                stateJson = stateJson
            });
        }

        [Test]
        public void NewState_HasLevelZero()
        {
            Assert.AreEqual(0, new PlayerState().ognikLevel);
        }

        [Test]
        public void Clone_CopiesTheLevel()
        {
            var state = new PlayerState { ognikLevel = 7 };

            Assert.AreEqual(7, state.Clone().ognikLevel);
        }

        [Test]
        public void CopyFrom_CopiesTheLevel()
        {
            var source = new PlayerState { ognikLevel = 4 };
            var target = new PlayerState { ognikLevel = 9 };

            target.CopyFrom(source);

            Assert.AreEqual(4, target.ognikLevel);
        }

        [Test]
        public void Sanitize_NegativeLevel_BecomesZero()
        {
            var state = new PlayerState { ognikLevel = -3 };

            state.Sanitize();

            Assert.AreEqual(0, state.ognikLevel);
        }

        [Test]
        public void Sanitize_PositiveLevel_IsKept()
        {
            var state = new PlayerState { ognikLevel = 6 };

            state.Sanitize();

            Assert.AreEqual(6, state.ognikLevel);
        }

        [Test]
        public void SaveRoundTrip_KeepsTheLevel()
        {
            var original = new PlayerState { tokens = 5, ognikLevel = 8 };

            PlayerState loaded;
            string error;
            bool ok = SaveCodec.TryDeserialize(SaveCodec.Serialize(original), out loaded, out error);

            Assert.IsTrue(ok, error);
            Assert.AreEqual(8, loaded.ognikLevel);
            Assert.AreEqual(5, loaded.tokens);
        }

        [Test]
        public void OldSaveWithoutTheField_LoadsWithLevelZero()
        {
            PlayerState loaded;
            string error;

            bool ok = SaveCodec.TryDeserialize(Wrap("{\"tokens\":12,\"totalPulls\":3}"), out loaded, out error);

            Assert.IsTrue(ok, error);
            Assert.AreEqual(12, loaded.tokens);
            Assert.AreEqual(0, loaded.ognikLevel);
        }

        [Test]
        public void SaveWithNegativeLevel_IsRepairedOnLoad()
        {
            PlayerState loaded;
            string error;

            bool ok = SaveCodec.TryDeserialize(Wrap("{\"tokens\":1,\"ognikLevel\":-4}"), out loaded, out error);

            Assert.IsTrue(ok, error);
            Assert.AreEqual(0, loaded.ognikLevel);
        }
    }
}
