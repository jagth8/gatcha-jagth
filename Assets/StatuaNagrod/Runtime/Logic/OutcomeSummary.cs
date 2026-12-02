using System.Collections.Generic;

namespace StatuaNagrod
{
    // Suma jednej nagrody w serii: ile sztuk łącznie i w ilu próbach wypadła.
    public sealed class RewardTally
    {
        internal RewardTally(PullOutcome first, int firstIndex)
        {
            RewardId = first.RewardId ?? string.Empty;
            RewardName = first.RewardName ?? string.Empty;
            Rarity = first.Rarity;
            FirstIndex = firstIndex;
        }

        public string RewardId { get; }
        public string RewardName { get; }
        public Rarity Rarity { get; }

        // Suma ilości ze wszystkich prób (np. 3 próby po 5 monet = 15).
        public long TotalAmount { get; private set; }

        // W ilu próbach wypadła ta nagroda.
        public int Count { get; private set; }

        // Ile z tych prób było gwarantowanych.
        public int GuaranteedCount { get; private set; }

        // Ile z tych prób to dodatkowe nagrody pory.
        public int BonusCount { get; private set; }

        internal int FirstIndex { get; }

        internal void Add(PullOutcome outcome)
        {
            TotalAmount += outcome.Amount;
            Count++;
            if (outcome.Guaranteed)
                GuaranteedCount++;
            if (outcome.IsBonus)
                BonusCount++;
        }
    }

    // Zbiorcze podsumowanie serii, np. ×10, do pokazania graczowi.
    public static class OutcomeSummary
    {
        // Grupuje wyniki po ID nagrody. Kolejność: najpierw najrzadsze, przy tej samej rzadkości wg pierwszego wystąpienia.
        public static List<RewardTally> Group(IReadOnlyList<PullOutcome> outcomes)
        {
            var result = new List<RewardTally>();
            if (outcomes == null)
                return result;

            var byId = new Dictionary<string, RewardTally>();
            for (int i = 0; i < outcomes.Count; i++)
            {
                PullOutcome outcome = outcomes[i];
                string key = outcome.RewardId ?? string.Empty;

                RewardTally tally;
                if (!byId.TryGetValue(key, out tally))
                {
                    tally = new RewardTally(outcome, i);
                    byId.Add(key, tally);
                    result.Add(tally);
                }
                tally.Add(outcome);
            }

            result.Sort(Compare);
            return result;
        }

        private static int Compare(RewardTally a, RewardTally b)
        {
            int byRarity = ((int)b.Rarity).CompareTo((int)a.Rarity);
            if (byRarity != 0)
                return byRarity;
            return a.FirstIndex.CompareTo(b.FirstIndex);
        }
    }
}
