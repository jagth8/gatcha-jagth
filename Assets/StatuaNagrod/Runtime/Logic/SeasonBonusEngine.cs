using System;
using System.Collections.Generic;

namespace StatuaNagrod
{
    // Jeden dodatkowy drop pory w postaci gotowej do losowania (bez zależności od Unity).
    public sealed class BonusDropSnapshot
    {
        public BonusDropSnapshot(string rewardId, string rewardName, Rarity rarity, int amount, double chancePercent)
        {
            RewardId = rewardId ?? string.Empty;
            RewardName = rewardName ?? string.Empty;
            Rarity = rarity;
            Amount = Math.Max(1, amount);
            ChancePercent = Math.Max(0.0, Math.Min(100.0, chancePercent));
        }

        public string RewardId { get; }
        public string RewardName { get; }
        public Rarity Rarity { get; }
        public int Amount { get; }
        public double ChancePercent { get; }
    }

    // Losuje dodatkowe nagrody pory. Wołane po każdym udanym losowaniu statuy.
    public static class SeasonBonusEngine
    {
        // Dla każdej z `attempts` prób i każdego dropu: szansa 0 = nic (bez losowania), 100 = zawsze (bez losowania),
        // pomiędzy = jedno losowanie NextBelow(100000) z dokładnością do 0,001 %. Przyznaje nagrody w stanie gracza.
        // Pusta lista albo 0 prób nie zużywa liczb losowych. firstIndex = numer pierwszej zwracanej próby (liczony od 1).
        public static List<PullOutcome> Roll(PlayerState state, IReadOnlyList<BonusDropSnapshot> bonuses, int attempts,
            IRandomSource rng, int firstIndex)
        {
            var outcomes = new List<PullOutcome>();
            if (state == null || bonuses == null || bonuses.Count == 0 || attempts <= 0)
                return outcomes;

            int index = firstIndex;
            for (int attempt = 0; attempt < attempts; attempt++)
            {
                foreach (BonusDropSnapshot bonus in bonuses)
                {
                    if (bonus == null || string.IsNullOrEmpty(bonus.RewardId) || bonus.ChancePercent <= 0.0)
                        continue;

                    if (bonus.ChancePercent < 100.0)
                    {
                        long threshold = (long)Math.Round(bonus.ChancePercent * 1000.0);
                        if (rng.NextBelow(100000) >= threshold)
                            continue;
                    }

                    state.AddReward(bonus.RewardId, bonus.Amount);
                    outcomes.Add(new PullOutcome(index++, bonus.RewardId, bonus.RewardName, bonus.Rarity, bonus.Amount,
                        false, -1, false, false, true));
                }
            }
            return outcomes;
        }
    }
}
