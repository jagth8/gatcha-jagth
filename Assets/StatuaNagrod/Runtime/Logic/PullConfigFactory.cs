using System.Collections.Generic;

namespace StatuaNagrod
{
    // Zamienia statuę (ScriptableObject) na migawkę PullConfig dla wybranej pory.
    public static class PullConfigFactory
    {
        // seasonId = null albo puste oznacza pulę podstawową.
        // Pusta konfiguracja pory też daje pulę podstawową (reguła z StatueDefinition.GetPoolForSeason).
        // Bez modyfikatorów: pula dokładnie taka, jak w assetach.
        public static PullConfig FromStatue(StatueDefinition statue, string seasonId)
        {
            return FromStatue(statue, seasonId, PullModifiers.None);
        }

        // To samo, ale z modyfikatorami od gry: poziom Ognika podbija wagi nagród z RateUpSettings statuy,
        // a mnożnik ilości mnoży ilość każdej nagrody (np. ×10). modifiers = null liczy się jak PullModifiers.None.
        public static PullConfig FromStatue(StatueDefinition statue, string seasonId, PullModifiers modifiers)
        {
            return FromStatue(statue, seasonId, modifiers, null);
        }

        // To samo z aktywnym banerem (jego ID z PlayerState.activeBannerId). Puste albo nieznane ID = losowanie bez banera.
        // Pula banera (jeśli ją ma) zastępuje pulę pory.
        public static PullConfig FromStatue(StatueDefinition statue, string seasonId, PullModifiers modifiers, string bannerId)
        {
            modifiers = modifiers ?? PullModifiers.None;
            BannerDefinition banner = statue.GetBanner(bannerId);
            RewardPool pool = banner != null && banner.Pool != null ? banner.Pool : statue.GetPoolForSeason(seasonId);

            var entries = new List<PoolEntrySnapshot>();
            if (pool != null)
            {
                foreach (var entry in pool.Entries)
                {
                    if (entry == null)
                        continue;

                    RewardDefinition reward = entry.reward;
                    entries.Add(new PoolEntrySnapshot(
                        reward != null ? reward.Id : string.Empty,
                        reward != null ? reward.DisplayName : "(brak nagrody)",
                        reward != null ? reward.Rarity : Rarity.Common,
                        entry.amount,
                        entry.weight,
                        entry.customGuaranteeWeight ? entry.guaranteeWeight : -1));
                }
            }

            IReadOnlyList<PoolEntrySnapshot> finalEntries = entries;
            var applied = new List<AppliedRateUp>();

            RateUpSettings rateUp = statue.RateUp;
            if (rateUp != null && rateUp.enabled && modifiers.OgnikLevel > 0 && rateUp.rules != null)
            {
                var rules = new List<RateUpRuleSnapshot>();
                foreach (RateUpRule rule in rateUp.rules)
                {
                    if (rule != null && rule.reward != null)
                        rules.Add(new RateUpRuleSnapshot(rule.reward.Id, rule.percentPerLevel));
                }
                finalEntries = RateUpMath.Apply(finalEntries, rules, modifiers.OgnikLevel, rateUp.maxLevel, out applied);
            }

            finalEntries = RateUpMath.ScaleAmounts(finalEntries, modifiers.QuantityMultiplier);

            BannerRule bannerRule = null;
            if (banner != null)
            {
                var featuredIds = new List<string>();
                foreach (RewardDefinition featured in banner.FeaturedRewards)
                {
                    if (featured != null)
                        featuredIds.Add(featured.Id);
                }
                var offers = new List<ExchangeOffer>();
                foreach (BannerExchangeOffer offer in banner.ExchangeOffers)
                {
                    if (offer != null && offer.reward != null)
                        offers.Add(new ExchangeOffer(offer.reward.Id, offer.reward.DisplayName, offer.reward.Rarity,
                            offer.amount, offer.pointCost));
                }
                bannerRule = new BannerRule(banner.Id, banner.DisplayName, featuredIds, banner.FeaturedSharePercent,
                    banner.MinRarity, banner.GuaranteeFeatured, banner.PointsPerPull, offers);
            }

            GuaranteeSettings guarantee = statue.Guarantee;
            return new PullConfig(
                statue.Id,
                statue.DisplayName,
                pool != null ? pool.DisplayName : "(brak puli)",
                seasonId,
                statue.TokenCostPerPull,
                statue.MultiPullCount,
                new GuaranteeRule(guarantee.enabled, guarantee.threshold, guarantee.minRarity,
                    guarantee.softEnabled ? guarantee.softStart : 0,
                    guarantee.softEnabled ? SoftPityMath.ToBasisPoints(guarantee.softStepPercent) : 0),
                finalEntries,
                modifiers,
                applied,
                rateUp != null ? rateUp.levelName : null,
                bannerRule,
                statue.CurrencyNames,
                statue.CurrencyId);
        }
    }
}
