using System;
using System.Collections.Generic;

namespace StatuaNagrod
{
    // Jedna reguła „zwiększonej szansy” w postaci liczb: nagroda i o ile procent rośnie jej waga z każdym poziomem Ognika.
    public sealed class RateUpRuleSnapshot
    {
        public RateUpRuleSnapshot(string rewardId, int percentPerLevel)
        {
            RewardId = rewardId ?? string.Empty;
            PercentPerLevel = percentPerLevel;
        }

        public string RewardId { get; }
        public int PercentPerLevel { get; }
    }

    // Co faktycznie zostało podbite w tej konfiguracji (do pokazania graczowi).
    public sealed class AppliedRateUp
    {
        public AppliedRateUp(string rewardId, string rewardName, int bonusPercent)
        {
            RewardId = rewardId ?? string.Empty;
            RewardName = rewardName ?? string.Empty;
            BonusPercent = bonusPercent;
        }

        public string RewardId { get; }
        public string RewardName { get; }

        // O ile procent urosła waga nagrody (50 = waga razy 1,5).
        public int BonusPercent { get; }
    }

    // Zwiększona szansa nagród (rate-up) i mnożnik ilości. Czysty C#, testowany bez Unity.
    //
    // Reguły:
    // - Nagroda z regułą ma wagę × (1 + procent na poziom × poziom Ognika / 100). Szansa końcowa to nadal waga / suma wag,
    //   więc szanse pozostałych nagród spadają proporcjonalnie, a suma zostaje 100 %.
    // - Poziom powyżej maxLevel (gdy maxLevel większe od 0) nie daje więcej niż maxLevel.
    // - Poziom 0, brak reguł albo reguły bez pasującej nagrody oddają wpisy bez żadnej zmiany (te same obiekty).
    // - Własna waga gwarancji zostaje taka, jaka jest (tylko przeskalowana razem z resztą, żeby proporcje się zgadzały).
    //   Nagroda bez własnej wagi gwarancji używa zwykłej wagi, więc podbita waga działa też w próbie gwarantowanej.
    // - Wagi nie są podbijane przy pomijanych wpisach (waga 0 zostaje 0).
    public static class RateUpMath
    {
        public const int PercentScale = 100;

        // Poziom, który faktycznie się liczy: nie mniejszy niż 0 i nie większy niż maxLevel (gdy maxLevel większe od 0).
        public static int EffectiveLevel(int level, int maxLevel)
        {
            if (level <= 0)
                return 0;
            return maxLevel > 0 && level > maxLevel ? maxLevel : level;
        }

        // O ile procent rośnie waga nagrody na tym poziomie.
        public static int BonusPercent(int percentPerLevel, int level, int maxLevel)
        {
            long bonus = (long)Math.Max(0, percentPerLevel) * EffectiveLevel(level, maxLevel);
            return bonus > int.MaxValue ? int.MaxValue : (int)bonus;
        }

        // Zwraca wpisy z podbitymi wagami. applied: lista podbitych nagród (pusta, gdy nic się nie zmieniło).
        public static IReadOnlyList<PoolEntrySnapshot> Apply(IReadOnlyList<PoolEntrySnapshot> entries,
            IReadOnlyList<RateUpRuleSnapshot> rules, int level, int maxLevel, out List<AppliedRateUp> applied)
        {
            if (entries == null)
                throw new ArgumentNullException("entries");

            applied = new List<AppliedRateUp>();
            int effective = EffectiveLevel(level, maxLevel);
            if (rules == null || rules.Count == 0 || effective <= 0)
                return entries;

            // Przy dwóch regułach dla tej samej nagrody wygrywa pierwsza (ostrzega o tym kontrola projektu).
            var percentByReward = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (RateUpRuleSnapshot rule in rules)
            {
                if (rule == null || string.IsNullOrEmpty(rule.RewardId) || rule.PercentPerLevel <= 0)
                    continue;
                if (!percentByReward.ContainsKey(rule.RewardId))
                    percentByReward[rule.RewardId] = rule.PercentPerLevel;
            }
            if (percentByReward.Count == 0)
                return entries;

            int count = entries.Count;
            var bonus = new long[count];
            bool any = false;
            for (int i = 0; i < count; i++)
            {
                int percent;
                if (entries[i].Weight > 0 && percentByReward.TryGetValue(entries[i].RewardId, out percent))
                {
                    bonus[i] = (long)percent * effective;
                    any = true;
                }
            }
            if (!any)
                return entries;

            // Wszystko mnożymy przez 100, a podbite wagi dodatkowo przez (100 + bonus). Potem skracamy wspólnym dzielnikiem.
            var weights = new long[count];
            var guarantees = new long[count];
            long divisor = 0;
            for (int i = 0; i < count; i++)
            {
                PoolEntrySnapshot entry = entries[i];
                weights[i] = entry.Weight > 0 ? (long)entry.Weight * (PercentScale + bonus[i]) : entry.Weight;
                guarantees[i] = entry.HasCustomGuaranteeWeight ? (long)entry.GuaranteeWeight * PercentScale : -1;

                if (weights[i] > 0)
                    divisor = Gcd(divisor, weights[i]);
                if (guarantees[i] > 0)
                    divisor = Gcd(divisor, guarantees[i]);
            }

            var result = new PoolEntrySnapshot[count];
            for (int i = 0; i < count; i++)
            {
                long weight = weights[i] > 0 && divisor > 1 ? weights[i] / divisor : weights[i];
                long guarantee = guarantees[i] > 0 && divisor > 1 ? guarantees[i] / divisor : guarantees[i];

                // Absurdalnie duże wagi: nie ryzykujemy przepełnienia, zostawiamy pulę bez podbicia.
                if (weight > int.MaxValue || guarantee > int.MaxValue)
                    return entries;

                PoolEntrySnapshot entry = entries[i];
                result[i] = new PoolEntrySnapshot(entry.RewardId, entry.RewardName, entry.Rarity, entry.Amount,
                    (int)weight, (int)guarantee);
            }

            for (int i = 0; i < count; i++)
            {
                if (bonus[i] > 0)
                {
                    applied.Add(new AppliedRateUp(entries[i].RewardId, entries[i].RewardName,
                        bonus[i] > int.MaxValue ? int.MaxValue : (int)bonus[i]));
                }
            }
            return result;
        }

        // Mnoży ilość nagrody. Wynik nie przekracza int.MaxValue; ilość 0 lub ujemna zostaje bez zmian.
        public static int ScaleAmount(int amount, int multiplier)
        {
            if (amount <= 0 || multiplier <= 1)
                return amount;

            long product = (long)amount * multiplier;
            return product > int.MaxValue ? int.MaxValue : (int)product;
        }

        // Zwraca wpisy z pomnożoną ilością. Mnożnik 1 oddaje te same wpisy bez zmian.
        public static IReadOnlyList<PoolEntrySnapshot> ScaleAmounts(IReadOnlyList<PoolEntrySnapshot> entries, int multiplier)
        {
            if (entries == null)
                throw new ArgumentNullException("entries");
            if (multiplier <= 1)
                return entries;

            var result = new PoolEntrySnapshot[entries.Count];
            for (int i = 0; i < result.Length; i++)
            {
                PoolEntrySnapshot entry = entries[i];
                result[i] = new PoolEntrySnapshot(entry.RewardId, entry.RewardName, entry.Rarity,
                    ScaleAmount(entry.Amount, multiplier), entry.Weight, entry.GuaranteeWeight);
            }
            return result;
        }

        private static long Gcd(long a, long b)
        {
            while (b != 0)
            {
                long remainder = a % b;
                a = b;
                b = remainder;
            }
            return a;
        }
    }
}
