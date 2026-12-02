using System;
using System.Collections.Generic;
using System.Text;
using NUnit.Framework;

namespace StatuaNagrod.Tests
{
    // Źródło liczb losowych "z góry zaprogramowane": zwraca kolejne rzuty z listy, a gdy się skończą, zawsze 0.
    // Rzut 0 wybiera pierwszy wpis puli, więc łatwo odtworzyć dokładny scenariusz.
    internal sealed class ScriptedRandom : IRandomSource
    {
        private readonly Queue<long> rolls;

        public ScriptedRandom(params long[] rolls)
        {
            this.rolls = new Queue<long>(rolls);
        }

        // Ile razy losowanie poprosiło o liczbę. Przy odrzuconej operacji ma zostać 0.
        public int Calls { get; private set; }

        public long NextBelow(long exclusiveMax)
        {
            Calls++;
            long value = rolls.Count > 0 ? rolls.Dequeue() : 0;
            if (value < 0 || value >= exclusiveMax)
                throw new InvalidOperationException("Zaprogramowany rzut " + value + " jest poza zakresem 0.." + (exclusiveMax - 1) + ".");
            return value;
        }
    }

    internal static class TestData
    {
        // guaranteeWeight: -1 = bez własnej wagi gwarancji (jak w starych testach).
        public static PoolEntrySnapshot Entry(string id, Rarity rarity, int amount, int weight, int guaranteeWeight = -1)
        {
            return new PoolEntrySnapshot(id, "Nazwa " + id, rarity, amount, weight, guaranteeWeight);
        }

        // Przykładowa pula: 5 monet (70), 1 cukierek (25), 1 rzadki barwnik (5).
        public static PoolEntrySnapshot Coin(int weight = 70)
        {
            return Entry("reward_coin", Rarity.Common, 5, weight);
        }

        public static PoolEntrySnapshot Candy(int weight = 25)
        {
            return Entry("reward_candy", Rarity.Uncommon, 1, weight);
        }

        public static PoolEntrySnapshot Dye(int weight = 5)
        {
            return Entry("reward_rare_dye", Rarity.Rare, 1, weight);
        }

        public static PullConfig MakeInSeason(string statueId, string seasonId, GuaranteeRule rule, params PoolEntrySnapshot[] entries)
        {
            return new PullConfig(statueId, "Statua " + statueId, "Pula " + statueId, seasonId, 1, 10, rule, entries);
        }

        public static PullConfig Make(string statueId, GuaranteeRule rule, params PoolEntrySnapshot[] entries)
        {
            return MakeInSeason(statueId, "A", rule, entries);
        }

        public static PullConfig Standard()
        {
            return Make("statue_test", GuaranteeRule.Off, Coin(), Candy(), Dye());
        }

        // Pula do testów gwarancji: wpis 0 to zwykła nagroda (rzut 0 zawsze ją wybiera), wpis 1 to rzadka.
        public static PullConfig Guarded(string statueId, int threshold, string seasonId = "A",
            string commonId = "reward_common", string rareId = "reward_rare")
        {
            return MakeInSeason(statueId, seasonId, new GuaranteeRule(true, threshold, Rarity.Rare),
                Entry(commonId, Rarity.Common, 1, 100),
                Entry(rareId, Rarity.Rare, 1, 1));
        }

        public static PlayerState Funded(int tokens)
        {
            return new PlayerState { tokens = tokens };
        }

        public static bool Has(IEnumerable<ValidationIssue> issues, IssueCode code, IssueSeverity severity)
        {
            foreach (var issue in issues)
            {
                if (issue.Code == code && issue.Severity == severity)
                    return true;
            }
            return false;
        }

        public static ValidationIssue Find(IEnumerable<ValidationIssue> issues, IssueCode code)
        {
            foreach (var issue in issues)
            {
                if (issue.Code == code)
                    return issue;
            }
            return null;
        }

        // Porównuje cały stan gracza: żetony, ekwipunek, liczniki gwarancji i historię.
        public static void AssertSameState(PlayerState expected, PlayerState actual)
        {
            Assert.AreEqual(expected.tokens, actual.tokens, "żetony");
            Assert.AreEqual(expected.totalPulls, actual.totalPulls, "liczba prób");
            Assert.AreEqual(Dump(expected), Dump(actual));
        }

        private static string Dump(PlayerState state)
        {
            var inventory = new List<string>();
            foreach (var entry in state.inventory)
                inventory.Add(entry.rewardId + "=" + entry.amount);
            inventory.Sort(StringComparer.Ordinal);

            var progress = new List<string>();
            foreach (var entry in state.progress)
                progress.Add(entry.statueId + "=" + entry.missesSinceRare);
            progress.Sort(StringComparer.Ordinal);

            var materials = new List<string>();
            foreach (var entry in state.materials)
                materials.Add(entry.materialId + "=" + entry.amount);
            materials.Sort(StringComparer.Ordinal);

            var text = new StringBuilder();
            text.Append("ekwipunek: ").AppendLine(string.Join(", ", inventory));
            text.Append("liczniki: ").AppendLine(string.Join(", ", progress));
            text.Append("materiały: ").AppendLine(string.Join(", ", materials));
            text.AppendLine("historia:");
            foreach (var record in state.history)
                text.AppendLine(record.number + " " + record.statueId + " " + record.seasonId + " " +
                                record.rewardId + " x" + record.amount + " " + record.rarity + " " + record.guaranteed);
            return text.ToString();
        }
    }
}
