using NUnit.Framework;

namespace StatuaNagrod.Tests
{
    // Zapis sesji symulatora: wynik zapisu i odczytu jest taki sam, zły plik daje czytelny błąd, a porównanie widzi zmiany w puli.
    public class SimulationSessionTests
    {
        private static PullConfig Config(int rareWeight, int commonWeight, bool extraEntry = false)
        {
            var entries = new System.Collections.Generic.List<PoolEntrySnapshot>
            {
                TestData.Entry("reward_rare", Rarity.Rare, 1, rareWeight),
                TestData.Entry("reward_common", Rarity.Common, 1, commonWeight)
            };
            if (extraEntry)
                entries.Add(TestData.Entry("reward_extra", Rarity.Uncommon, 2, 5));

            return new PullConfig("statue_s", "Statua s", "Pula s", "A", 5, 10, GuaranteeRule.Off, entries, null, null, null, null);
        }

        private static SimulationReport Run(PullConfig config, int trials = 2000, int seed = 7)
        {
            SimulationResult result = SimulationRunner.Run(config, trials, seed);
            Assert.IsTrue(result.Success);
            return result.Report;
        }

        private static SimulationSession Session(SimulationReport report)
        {
            return SimulationSession.FromReport(report, "banner_x", 3, 10, "2026-12-02 09:00:00 UTC");
        }

        [Test]
        public void FromReport_CopiesSettingsAndResult()
        {
            SimulationReport report = Run(Config(1, 9));
            SimulationSession session = Session(report);

            Assert.AreEqual("statue_s", session.statueId);
            Assert.AreEqual("A", session.seasonId);
            Assert.AreEqual("banner_x", session.bannerId);
            Assert.AreEqual(3, session.ognikLevel);
            Assert.AreEqual(10, session.quantityMultiplier);
            Assert.AreEqual(2000, session.completedTrials);
            Assert.AreEqual(7, session.seed);
            Assert.AreEqual(2, session.rows.Count);
            Assert.AreEqual(report.RareOrBetterPercent, session.rareOrBetterPercent, 1e-12);
            Assert.AreEqual(report.ToText(), session.reportText);
        }

        [Test]
        public void EncodeThenDecode_GivesTheSameSession()
        {
            SimulationSession original = Session(Run(Config(1, 9)));

            SimulationSession decoded;
            string error;
            Assert.IsTrue(SimulationSessionCodec.TryDecode(SimulationSessionCodec.Encode(original), out decoded, out error), error);

            Assert.AreEqual(original.statueId, decoded.statueId);
            Assert.AreEqual(original.bannerId, decoded.bannerId);
            Assert.AreEqual(original.seed, decoded.seed);
            Assert.AreEqual(original.completedTrials, decoded.completedTrials);
            Assert.AreEqual(original.rareOrBetterPercent, decoded.rareOrBetterPercent, 1e-12);
            Assert.AreEqual(original.reportText, decoded.reportText);
            Assert.AreEqual(original.rows.Count, decoded.rows.Count);
            for (int i = 0; i < original.rows.Count; i++)
            {
                Assert.AreEqual(original.rows[i].rewardId, decoded.rows[i].rewardId);
                Assert.AreEqual(original.rows[i].hits, decoded.rows[i].hits);
                Assert.AreEqual(original.rows[i].observedPercent, decoded.rows[i].observedPercent, 1e-12);
            }
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        public void Decode_EmptyText_Fails(string json)
        {
            SimulationSession session;
            string error;

            Assert.IsFalse(SimulationSessionCodec.TryDecode(json, out session, out error));
            Assert.IsNull(session);
            Assert.IsNotEmpty(error);
        }

        [TestCase("to nie jest json")]
        [TestCase("{}")]
        [TestCase("{\"format\":\"InnyProgram\",\"version\":1}")]
        public void Decode_ForeignOrBrokenFile_FailsWithMessage(string json)
        {
            SimulationSession session;
            string error;

            Assert.IsFalse(SimulationSessionCodec.TryDecode(json, out session, out error));
            Assert.IsNull(session);
            Assert.IsNotEmpty(error);
        }

        [Test]
        public void Decode_NewerVersion_IsRejectedAndMentionsTheVersion()
        {
            string json = SimulationSessionCodec.Encode(Session(Run(Config(1, 9)))).Replace("\"version\": 1", "\"version\": 99");

            SimulationSession session;
            string error;

            Assert.IsFalse(SimulationSessionCodec.TryDecode(json, out session, out error));
            StringAssert.Contains("99", error);
        }

        [Test]
        public void Decode_RarityOutOfRange_IsRejected()
        {
            SimulationSession original = Session(Run(Config(1, 9)));
            original.rows[0].rarity = 42;

            SimulationSession session;
            string error;

            Assert.IsFalse(SimulationSessionCodec.TryDecode(SimulationSessionCodec.Encode(original), out session, out error));
            Assert.IsNotEmpty(error);
        }

        // --- Porównanie ---

        [Test]
        public void Compare_SameReport_HasNoDifferences()
        {
            SimulationReport report = Run(Config(1, 9));
            SessionComparison comparison = SessionComparison.Compare(Session(report), report, "banner_x", 3, 10);

            Assert.IsTrue(comparison.SameSetup);
            Assert.AreEqual(0.0, comparison.RareOrBetterDelta, 1e-12);
            foreach (SessionRowComparison row in comparison.Rows)
                Assert.AreEqual(0.0, row.Delta.Value, 1e-12);
        }

        [Test]
        public void Compare_AfterChangingWeights_ShowsHigherRareShare()
        {
            SimulationSession saved = Session(Run(Config(1, 9)));
            SimulationReport now = Run(Config(5, 5));

            SessionComparison comparison = SessionComparison.Compare(saved, now, "banner_x", 3, 10);

            Assert.IsTrue(comparison.RareOrBetterDelta > 20.0, "oczekiwano ok. +40 pkt proc.");
            SessionRowComparison rare = null;
            foreach (SessionRowComparison row in comparison.Rows)
            {
                if (row.Rarity == Rarity.Rare)
                    rare = row;
            }
            Assert.IsNotNull(rare);
            Assert.IsTrue(rare.Delta.Value > 20.0);
        }

        [Test]
        public void Compare_EntryOnlyOnOneSide_HasNoDelta()
        {
            SimulationSession saved = Session(Run(Config(1, 9)));
            SimulationReport now = Run(Config(1, 9, true));

            SessionComparison comparison = SessionComparison.Compare(saved, now, "banner_x", 3, 10);

            SessionRowComparison extra = null;
            foreach (SessionRowComparison row in comparison.Rows)
            {
                if (row.Rarity == Rarity.Uncommon)
                    extra = row;
            }
            Assert.IsNotNull(extra);
            Assert.IsFalse(extra.SavedPercent.HasValue);
            Assert.IsTrue(extra.CurrentPercent.HasValue);
            Assert.IsFalse(extra.Delta.HasValue);
        }

        [Test]
        public void Compare_DifferentSetup_IsFlagged()
        {
            SimulationReport report = Run(Config(1, 9));
            SimulationSession saved = Session(report);

            Assert.IsFalse(SessionComparison.Compare(saved, report, string.Empty, 3, 10).SameBanner);
            Assert.IsFalse(SessionComparison.Compare(saved, report, "banner_x", 0, 10).SameModifiers);
            Assert.IsFalse(SessionComparison.Compare(saved, report, "banner_x", 3, 1).SameSetup);
        }
    }
}
