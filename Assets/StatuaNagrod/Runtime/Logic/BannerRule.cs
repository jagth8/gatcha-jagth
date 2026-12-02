using System;
using System.Collections.Generic;

namespace StatuaNagrod
{
    // Jedna oferta wymiany w postaci liczb: koszt w punktach banera i nagroda.
    public sealed class ExchangeOffer
    {
        public ExchangeOffer(string rewardId, string rewardName, Rarity rarity, int amount, int pointCost)
        {
            RewardId = rewardId ?? string.Empty;
            RewardName = rewardName ?? string.Empty;
            Rarity = rarity;
            Amount = amount;
            PointCost = pointCost;
        }

        public string RewardId { get; }
        public string RewardName { get; }
        public Rarity Rarity { get; }
        public int Amount { get; }
        public int PointCost { get; }
    }

    // Banner w postaci liczb (migawka z BannerDefinition). Czysty C#, bez Unity.
    public sealed class BannerRule
    {
        public BannerRule(string id, string name, IEnumerable<string> featuredRewardIds, int sharePercent,
            Rarity minRarity, bool guaranteeFeatured, int pointsPerPull = 0, IEnumerable<ExchangeOffer> offers = null)
        {
            PointsPerPull = pointsPerPull < 0 ? 0 : pointsPerPull;
            var offerList = new List<ExchangeOffer>();
            if (offers != null)
            {
                foreach (ExchangeOffer offer in offers)
                {
                    if (offer != null)
                        offerList.Add(offer);
                }
            }
            Offers = offerList;

            Id = id ?? string.Empty;
            Name = name ?? string.Empty;
            SharePercent = sharePercent < 0 ? 0 : (sharePercent > 100 ? 100 : sharePercent);
            MinRarity = minRarity;
            GuaranteeFeatured = guaranteeFeatured;

            var ids = new List<string>();
            if (featuredRewardIds != null)
            {
                foreach (string rewardId in featuredRewardIds)
                {
                    if (!string.IsNullOrEmpty(rewardId) && !ids.Contains(rewardId))
                        ids.Add(rewardId);
                }
            }
            FeaturedRewardIds = ids;
        }

        public string Id { get; }
        public string Name { get; }
        public IReadOnlyList<string> FeaturedRewardIds { get; }

        // Docelowy udział wyróżnionych w szansie na nagrodę od MinRarity wzwyż (0-100). 0 = bez zmian.
        public int SharePercent { get; }
        public Rarity MinRarity { get; }
        public bool GuaranteeFeatured { get; }

        // Punkty za każdą próbę losowania za żetony (0 = baner bez punktów).
        public int PointsPerPull { get; }

        public IReadOnlyList<ExchangeOffer> Offers { get; }

        public bool IsFeatured(string rewardId)
        {
            if (string.IsNullOrEmpty(rewardId))
                return false;

            for (int i = 0; i < FeaturedRewardIds.Count; i++)
            {
                if (FeaturedRewardIds[i] == rewardId)
                    return true;
            }
            return false;
        }

        public bool IsTopTier(Rarity rarity)
        {
            return (int)rarity >= (int)MinRarity;
        }
    }

    // Reguła szans banera: JEDNA, dla silnika, kalkulatora i symulatora.
    // Wśród kandydatów wagi nagród od MinRarity wzwyż są przeskalowane tak, że wyróżnione mają dokładnie docelowy udział
    // (albo 100 %, gdy poprzednia taka nagroda nie była wyróżniona i działa gwarancja 50/50). Szansa na całą grupę „rzadkie
    // lub lepsze” oraz proporcje reszty zostają bez zmian. Wyróżnione nigdy nie dostają mniej niż w samej puli.
    public static class BannerMath
    {
        private const double OverflowGuard = 4.0e18;

        // Docelowy udział wyróżnionych w tej próbie (0-100): 100 po przegranej, gdy gwarancja jest włączona.
        public static int EffectiveShare(BannerRule rule, bool lostFeatured)
        {
            if (rule == null)
                return 0;
            return lostFeatured && rule.GuaranteeFeatured ? 100 : rule.SharePercent;
        }

        // Zwraca nowe wagi (long) dla tych samych wpisów. Gdy nic nie trzeba zmieniać, zwraca kopię bez zmian.
        // entries[i] i weights[i] dotyczą tego samego wpisu.
        public static long[] Weights(IReadOnlyList<PoolEntrySnapshot> entries, IReadOnlyList<long> weights,
            BannerRule rule, bool lostFeatured)
        {
            if (entries == null) throw new ArgumentNullException("entries");
            if (weights == null) throw new ArgumentNullException("weights");

            var result = new long[weights.Count];
            for (int i = 0; i < result.Length; i++)
                result[i] = weights[i] > 0 ? weights[i] : 0;

            int share = EffectiveShare(rule, lostFeatured);
            if (rule == null || share <= 0 || entries.Count != result.Length)
                return result;

            long featured = 0;
            long other = 0;
            long rest = 0;
            long maxWeight = 0;
            for (int i = 0; i < result.Length; i++)
            {
                if (result[i] > maxWeight)
                    maxWeight = result[i];

                if (!rule.IsTopTier(entries[i].Rarity))
                    rest += result[i];
                else if (rule.IsFeatured(entries[i].RewardId))
                    featured += result[i];
                else
                    other += result[i];
            }

            if (featured <= 0 || other <= 0)
                return result;

            long top = featured + other;

            // Wyróżnione mają już co najmniej tyle, ile chcemy: nic nie zabieramy.
            if (featured * 100 >= (long)share * top)
                return result;

            double a = (double)other * share * top;
            double b = (double)featured * (100 - share) * top;
            double c = (double)featured * other * 100;
            if (Math.Max(a, Math.Max(b, c)) * maxWeight > OverflowGuard)
                return result;

            long featuredFactor = other * share * top;
            long otherFactor = featured * (100 - share) * top;
            long restFactor = featured * other * 100;
            long divisor = Gcd(Gcd(featuredFactor, otherFactor), restFactor);
            if (divisor > 1)
            {
                featuredFactor /= divisor;
                otherFactor /= divisor;
                restFactor /= divisor;
            }

            for (int i = 0; i < result.Length; i++)
            {
                if (result[i] == 0)
                    continue;

                if (!rule.IsTopTier(entries[i].Rarity))
                    result[i] *= restFactor;
                else if (rule.IsFeatured(entries[i].RewardId))
                    result[i] *= featuredFactor;
                else
                    result[i] *= otherFactor;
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
