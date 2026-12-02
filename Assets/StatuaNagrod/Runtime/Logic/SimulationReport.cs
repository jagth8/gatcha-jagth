using System.Collections.Generic;
using System.Text;

namespace StatuaNagrod
{
    // Jeden wiersz raportu: jeden wpis puli i to, ile razy wypadł w symulacji.
    public sealed class SimulationRow
    {
        public SimulationRow(int entryIndex, string rewardId, string rewardName, Rarity rarity, int amount, int weight,
            double normalChancePercent, double guaranteedChancePercent, long hits, long guaranteedHits, long trials)
        {
            EntryIndex = entryIndex;
            RewardId = rewardId;
            RewardName = rewardName;
            Rarity = rarity;
            Amount = amount;
            Weight = weight;
            NormalChancePercent = normalChancePercent;
            GuaranteedChancePercent = guaranteedChancePercent;
            Hits = hits;
            GuaranteedHits = guaranteedHits;
            ObservedPercent = trials > 0 ? hits * 100.0 / trials : 0.0;
            TotalAmount = hits * amount;
        }

        // Numer wpisu w puli, liczony od 0.
        public int EntryIndex { get; }
        public string RewardId { get; }
        public string RewardName { get; }
        public Rarity Rarity { get; }
        public int Amount { get; }
        public int Weight { get; }

        // Szansa wynikająca z samej puli (waga / suma wag), bez gwarancji.
        public double NormalChancePercent { get; }

        // Szansa w próbie gwarantowanej (0 dla nagród, które z gwarancji nie wypadają).
        public double GuaranteedChancePercent { get; }

        // Ile razy wpis wypadł w symulacji (razem z próbami gwarantowanymi).
        public long Hits { get; }

        // Ile z tych trafień dała gwarancja.
        public long GuaranteedHits { get; }

        // Wynik symulacji: trafienia / próby, w procentach. To jest wynik PO gwarancji.
        public double ObservedPercent { get; }

        // Ile sztuk nagrody łącznie przyznano (trafienia razy ilość we wpisie).
        public long TotalAmount { get; }
    }

    // Raport z jednej symulacji.
    public sealed class SimulationReport
    {
        internal SimulationReport(PullConfig config, int requestedTrials, int completedTrials, int seed, bool canceled,
            IReadOnlyList<SimulationRow> rows, long rareOrBetterHits, double normalRareOrBetterPercent, long guaranteesTriggered,
            long softBoostedPulls = 0)
        {
            StatueId = config.StatueId;
            StatueName = config.StatueName;
            PoolName = config.PoolName;
            SeasonId = config.SeasonId;
            GuaranteeEnabled = config.Guarantee.Enabled;
            GuaranteeThreshold = config.Guarantee.Threshold;
            GuaranteeMinRarity = config.Guarantee.MinRarity;
            RequestedTrials = requestedTrials;
            CompletedTrials = completedTrials;
            Seed = seed;
            Canceled = canceled;
            Rows = rows;
            RareOrBetterHits = rareOrBetterHits;
            NormalRareOrBetterPercent = normalRareOrBetterPercent;
            GuaranteesTriggered = guaranteesTriggered;
            SoftPityEnabled = config.Guarantee.SoftEnabled;
            SoftPityStart = config.Guarantee.SoftStart;
            SoftPityStepPercent = config.Guarantee.SoftStepBasisPoints / 100.0;
            SoftBoostedPulls = softBoostedPulls;
        }

        public string StatueId { get; }
        public string StatueName { get; }
        public string PoolName { get; }
        public string SeasonId { get; }
        public bool GuaranteeEnabled { get; }
        public int GuaranteeThreshold { get; }
        public Rarity GuaranteeMinRarity { get; }

        public int RequestedTrials { get; }
        public int CompletedTrials { get; }
        public int Seed { get; }

        // Prawda, gdy użytkownik przerwał symulację przed końcem.
        public bool Canceled { get; }

        public IReadOnlyList<SimulationRow> Rows { get; }

        // Trafienia nagród o rzadkości co najmniej GuaranteeMinRarity (naturalne i z gwarancji razem).
        public long RareOrBetterHits { get; }

        // Szansa na rzadką lub lepszą nagrodę w zwykłej próbie, z samej puli.
        public double NormalRareOrBetterPercent { get; }

        // Ile prób było gwarantowanych (zadziałał licznik).
        public long GuaranteesTriggered { get; }

        // Miękka gwarancja: czy była włączona, od ilu nietrafień rośnie szansa, o ile punktów na próbę
        // i ile prób miało podbitą szansę. Przy włączonej miękkiej gwarancji trafienia rzadkich nagród są częstsze
        // niż „szansa samej puli”, bo ta nie uwzględnia podbicia.
        public bool SoftPityEnabled { get; }
        public int SoftPityStart { get; }
        public double SoftPityStepPercent { get; }
        public long SoftBoostedPulls { get; }

        public double RareOrBetterPercent
        {
            get { return CompletedTrials > 0 ? RareOrBetterHits * 100.0 / CompletedTrials : 0.0; }
        }

        public double GuaranteesPercent
        {
            get { return CompletedTrials > 0 ? GuaranteesTriggered * 100.0 / CompletedTrials : 0.0; }
        }

        // Raport jako zwykły tekst (do schowka, do pliku, do Console).
        public string ToText()
        {
            var text = new StringBuilder();
            string statueId = StatueId.Length == 0 ? "brak ID" : StatueId;
            string season = SeasonId.Length == 0 ? "pula podstawowa" : "pora " + SeasonId;

            text.AppendLine("Symulacja: statua „" + StatueName + "” (ID: " + statueId + "), pula „" + PoolName + "”, " + season);

            text.Append("Próby: ").Append(CompletedTrials);
            if (Canceled)
                text.Append(" z ").Append(RequestedTrials).Append(" (przerwano)");
            text.Append(", ziarno: ").Append(Seed);
            text.AppendLine();

            if (GuaranteeEnabled)
            {
                text.AppendLine("Gwarancja: włączona, próba nr " + GuaranteeThreshold + " po " + (GuaranteeThreshold - 1) +
                                " nietrafieniach z rzędu przyznaje rzadkość " + GuaranteeMinRarity + " lub lepszą.");
            }
            else
            {
                text.AppendLine("Gwarancja: wyłączona.");
            }

            if (SoftPityEnabled)
            {
                text.AppendLine("Miękka gwarancja: włączona, od " + SoftPityStart + " nietrafień z rzędu szansa na rzadką nagrodę rośnie o " +
                                PoolChances.FormatPercent(SoftPityStepPercent).Replace(" %", " pkt proc.") + " na próbę. Podbite próby: " +
                                SoftBoostedPulls + ".");
            }

            text.AppendLine();
            text.AppendLine(Cell("Nagroda", 26) + Cell("Rzadkość", 11) + Cell("Ilość", 7) + Cell("Szansa w puli", 15) +
                            Cell("Trafienia", 11) + Cell("Wynik", 11) + "W tym z gwarancji");

            foreach (SimulationRow row in Rows)
            {
                text.AppendLine(Cell(row.RewardName, 26) + Cell(row.Rarity.ToString(), 11) + Cell(row.Amount.ToString(), 7) +
                                Cell(PoolChances.FormatPercent(row.NormalChancePercent), 15) +
                                Cell(row.Hits.ToString(), 11) +
                                Cell(PoolChances.FormatPercent(row.ObservedPercent), 11) +
                                row.GuaranteedHits);
            }

            text.AppendLine();
            text.AppendLine("Trafienia rzadkie lub lepsze (" + GuaranteeMinRarity + " lub lepsza): " + RareOrBetterHits +
                            " (" + PoolChances.FormatPercent(RareOrBetterPercent) + "). Szansa samej puli, bez gwarancji: " +
                            PoolChances.FormatPercent(NormalRareOrBetterPercent) + ".");
            text.AppendLine("Gwarancja zadziałała: " + GuaranteesTriggered + " razy (" +
                            PoolChances.FormatPercent(GuaranteesPercent) + " prób)." +
                            (GuaranteeEnabled ? string.Empty : " Gwarancja jest wyłączona."));
            return text.ToString();
        }

        private static string Cell(string text, int width)
        {
            if (text == null)
                text = string.Empty;
            if (text.Length >= width)
                return text.Substring(0, width - 1) + " ";
            return text.PadRight(width);
        }
    }
}
