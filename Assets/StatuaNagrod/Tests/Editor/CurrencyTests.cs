using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using StatuaNagrod.EditorTools;

namespace StatuaNagrod.Tests
{
    // Własna waluta zamiast żetonów: nazwa w trzech formach, komunikaty „Za mało …” i przypisanie waluty w statui.
    // Saldo gracza nadal leży w PlayerState.tokens, więc mechanika losowania się nie zmienia.
    public class CurrencyTests
    {
        private readonly TestAssets assets = new TestAssets();
        private readonly List<Object> created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            assets.DestroyAll();
            foreach (Object item in created)
            {
                if (item != null)
                    Object.DestroyImmediate(item);
            }
            created.Clear();
        }

        private static CurrencyName Crystals()
        {
            return new CurrencyName("kryształ", "kryształy", "kryształów");
        }

        private static PullConfig ConfigWith(CurrencyName currency)
        {
            return new PullConfig("statue_test", "Statua", "Pula", "A", 1, 10, GuaranteeRule.Off,
                new[] { TestData.Coin(), TestData.Candy(), TestData.Dye() }, currency: currency);
        }

        private CurrencyDefinition NewCurrency(string one, string few, string many)
        {
            var currency = ScriptableObject.CreateInstance<CurrencyDefinition>();
            created.Add(currency);
            BannerBuilder.FillCurrency(currency, one, few, many, null);
            return currency;
        }

        private static void AssignCurrency(StatueDefinition statue, CurrencyDefinition currency)
        {
            var so = new SerializedObject(statue);
            so.FindProperty("currency").objectReferenceValue = currency;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // --- CurrencyName ---

        [Test]
        public void Tokens_AreTheDefaultCurrency()
        {
            CurrencyName tokens = CurrencyName.Tokens;

            Assert.AreEqual("żeton", tokens.One);
            Assert.AreEqual("żetony", tokens.Few);
            Assert.AreEqual("żetonów", tokens.Many);
            Assert.AreEqual("Żetony", tokens.Title);
            Assert.AreEqual("1 żeton", tokens.Format(1));
            Assert.AreEqual("2 żetony", tokens.Format(2));
            Assert.AreEqual("5 żetonów", tokens.Format(5));
            Assert.AreEqual("12 żetonów", tokens.Format(12));
            Assert.AreEqual("22 żetony", tokens.Format(22));
        }

        [Test]
        public void Format_UsesAllThreeFormsOfACustomCurrency()
        {
            CurrencyName crystals = Crystals();

            Assert.AreEqual("1 kryształ", crystals.Format(1));
            Assert.AreEqual("3 kryształy", crystals.Format(3));
            Assert.AreEqual("5 kryształów", crystals.Format(5));
            Assert.AreEqual("0 kryształów", crystals.Format(0));
            Assert.AreEqual("24 kryształy", crystals.Format(24));
            Assert.AreEqual("Kryształy", crystals.Title);
        }

        [Test]
        public void BlankForms_FallBackToTheOnesThatAreFilled()
        {
            var empty = new CurrencyName(string.Empty, string.Empty, string.Empty);
            Assert.AreEqual("żeton", empty.One);
            Assert.AreEqual("żeton", empty.Few);
            Assert.AreEqual("żeton", empty.Many);

            var onlyOne = new CurrencyName("moneta", null, null);
            Assert.AreEqual("moneta", onlyOne.Few);
            Assert.AreEqual("moneta", onlyOne.Many);

            var noMany = new CurrencyName("moneta", "monety", "  ");
            Assert.AreEqual("monety", noMany.Many);
        }

        [Test]
        public void Forms_AreTrimmed()
        {
            var name = new CurrencyName("  gem ", " gems", "gems  ");

            Assert.AreEqual("gem", name.One);
            Assert.AreEqual("gems", name.Few);
            Assert.AreEqual("gems", name.Many);
        }

        // --- konfiguracja losowania ---

        [Test]
        public void PullConfig_WithoutCurrency_UsesTokens()
        {
            Assert.AreSame(CurrencyName.Tokens, TestData.Standard().Currency);
        }

        [Test]
        public void PullConfig_KeepsTheGivenCurrency()
        {
            CurrencyName crystals = Crystals();

            Assert.AreSame(crystals, ConfigWith(crystals).Currency);
        }

        // --- komunikaty ---

        [Test]
        public void StatueView_NotEnough_NamesTheCustomCurrency()
        {
            StatueView view = StatueView.Create(TestData.Funded(0), ConfigWith(Crystals()));

            Assert.That(view.SingleBlockedReason, Does.Contain("Za mało kryształów"));
            Assert.That(view.MultiBlockedReason, Does.Contain("Za mało kryształów"));
            Assert.AreEqual("kryształów", view.Currency.Many);
        }

        [Test]
        public void StatueView_NotEnough_WithoutCurrency_StillSaysTokens()
        {
            StatueView view = StatueView.Create(TestData.Funded(0), TestData.Standard());

            Assert.That(view.SingleBlockedReason, Does.Contain("Za mało żetonów"));
        }

        [Test]
        public void Session_NotEnough_MessageNamesTheCustomCurrency()
        {
            PlayerState state = TestData.Funded(0);
            var session = new StatueSession(state, ConfigWith(Crystals()), new ScriptedRandom(), null, new PullGate(0.5));

            SessionPullResult result = session.PullSingle(10.0);

            Assert.AreEqual(PullStatus.NotEnoughTokens, result.Status);
            Assert.That(result.Message, Does.Contain("Za mało kryształów"));
            Assert.AreEqual(0, state.tokens);
        }

        [Test]
        public void CustomCurrency_DoesNotChangeTheMechanics_BalanceIsStillTokens()
        {
            PlayerState state = TestData.Funded(3);
            var session = new StatueSession(state, ConfigWith(Crystals()), new ScriptedRandom(), null, new PullGate(0.5));

            SessionPullResult result = session.PullSingle(10.0);

            Assert.AreEqual(PullStatus.Ok, result.Status);
            Assert.AreEqual(2, state.tokens);
        }

        // --- asset i statua ---

        [Test]
        public void CurrencyDefinition_NewAsset_DefaultsToTokens()
        {
            var currency = ScriptableObject.CreateInstance<CurrencyDefinition>();
            created.Add(currency);

            Assert.AreEqual("żeton", currency.Names.One);
            Assert.AreEqual("żetony", currency.Names.Few);
            Assert.AreEqual("żetonów", currency.Names.Many);
            Assert.IsNull(currency.Icon);
        }

        [Test]
        public void CurrencyDefinition_NamesFollowTheEditedFields()
        {
            CurrencyDefinition currency = NewCurrency("kryształ", "kryształy", "kryształów");

            Assert.AreEqual("5 kryształów", currency.Names.Format(5));
        }

        [Test]
        public void Statue_WithoutCurrency_UsesTokens()
        {
            StatueDefinition statue = assets.Statue("s", "Statua", null);

            Assert.IsNull(statue.Currency);
            Assert.AreEqual("żetonów", statue.CurrencyNames.Many);
        }

        [Test]
        public void Statue_WithCurrency_ExposesItsNames()
        {
            StatueDefinition statue = assets.Statue("s", "Statua", null);
            AssignCurrency(statue, NewCurrency("kryształ", "kryształy", "kryształów"));

            Assert.AreEqual("kryształów", statue.CurrencyNames.Many);
        }

        [Test]
        public void Factory_PassesTheStatueCurrencyToTheConfig()
        {
            RewardDefinition coin = assets.Reward("coin", Rarity.Common, "Moneta");
            RewardPool pool = assets.Pool("Pula", assets.Entry(coin, 1, 1));
            StatueDefinition statue = assets.Statue("statue_x", "Statua", pool);

            Assert.AreEqual("żetonów", PullConfigFactory.FromStatue(statue, "A").Currency.Many);

            AssignCurrency(statue, NewCurrency("kryształ", "kryształy", "kryształów"));

            Assert.AreEqual("kryształów", PullConfigFactory.FromStatue(statue, "A").Currency.Many);
        }

        [Test]
        public void ArtSlots_StatueWithCurrency_HasACurrencyIconSlot()
        {
            StatueDefinition statue = assets.Statue("s", "Statua", null);

            Assert.AreEqual(0, StudioArtSlots.Collect(statue, null, null).FindAll(slot => slot.Group == ArtGroup.Currency).Count);

            CurrencyDefinition currency = NewCurrency("kryształ", "kryształy", "kryształów");
            AssignCurrency(statue, currency);
            List<ArtSlot> slots = StudioArtSlots.Collect(statue, null, null);

            ArtSlot slot = slots.Find(item => item.Group == ArtGroup.Currency);
            Assert.IsNotNull(slot);
            Assert.AreSame(currency, slot.Owner);
            Assert.AreEqual("icon", slot.Property);
            Assert.AreEqual("Kryształy", slot.Label);
        }
    }
}
