using System;
using System.Collections.Generic;
using UnityEditor;

namespace StatuaNagrod.EditorTools
{
    // Problem znaleziony w projekcie razem z assetem, który trzeba poprawić (do przycisku „Pokaż w Project”).
    public sealed class ProjectIssue
    {
        public ProjectIssue(ValidationIssue issue, UnityEngine.Object target)
        {
            Issue = issue;
            Target = target;
        }

        public ValidationIssue Issue { get; }

        // Statua, pula albo nagroda, w której leży problem. Może być null, gdy nie da się wskazać assetu.
        public UnityEngine.Object Target { get; }
    }

    // Kontrola całego projektu: sprawdza każdą statuę (pulę podstawową i pule pór), powtórzone ID statuy,
    // powtórzone ID nagród i powtórzone ID pór. Do sprawdzania pul używa tego samego PoolValidator co gra i symulator.
    public static class ProjectValidator
    {
        // Sprawdza wszystkie statuy i nagrody, które są w projekcie.
        public static List<ProjectIssue> ValidateAll()
        {
            List<StatueDefinition> statues = LoadAll<StatueDefinition>();
            List<ProjectIssue> result = Validate(statues, LoadAll<RewardDefinition>(), KnownSeasonIds(LoadAll<SeasonCatalog>()));
            result.AddRange(MaterialValidator.Validate(LoadAll<MaterialDefinition>(), statues));
            result.AddRange(SpecialItemValidator.Validate(LoadAll<SpecialItemDefinition>()));
            result.AddRange(ScheduleValidator.Validate(LoadAll<BannerDefinition>()));
            result.AddRange(ScheduleValidator.ValidateSeasons(LoadAll<SeasonDefinition>()));
            return result;
        }

        // Zbiór ID pór ze wszystkich podanych katalogów. Zwraca null, gdy żaden katalog nie ma żadnej pory:
        // wtedy ID pór w statuach nie są sprawdzane (projekt jeszcze nie używa nazw pór).
        public static HashSet<string> KnownSeasonIds(IEnumerable<SeasonCatalog> catalogs)
        {
            HashSet<string> ids = null;
            foreach (SeasonCatalog catalog in catalogs)
            {
                if (catalog == null)
                    continue;

                foreach (string id in catalog.Ids())
                {
                    if (ids == null)
                        ids = new HashSet<string>();
                    ids.Add(id);
                }
            }
            return ids;
        }

        // knownSeasonIds != null: sloty pór z ID spoza tego zbioru dostają ostrzeżenie (zwykle to literówka).
        public static List<ProjectIssue> Validate(IReadOnlyList<StatueDefinition> statues, IReadOnlyList<RewardDefinition> rewards,
            ISet<string> knownSeasonIds = null)
        {
            var result = new List<ProjectIssue>();
            AddDuplicateRewardIds(rewards, result);
            AddDuplicateStatueIds(statues, result);

            foreach (StatueDefinition statue in statues)
            {
                if (statue != null)
                    result.AddRange(ValidateStatue(statue, knownSeasonIds));
            }
            return result;
        }

        // Sprawdza jedną statuę: pulę podstawową i każdą porę, która ma własną pulę.
        public static List<ProjectIssue> ValidateStatue(StatueDefinition statue, ISet<string> knownSeasonIds = null)
        {
            var result = new List<ProjectIssue>();
            RewardPool basePool = statue.BasePool;

            AddPoolIssues(result, statue, PullConfigFactory.FromStatue(statue, null), basePool);

            var seenSeasons = new HashSet<string>();
            foreach (SeasonPoolSlot slot in statue.SeasonPools)
            {
                if (slot == null)
                    continue;

                string seasonId = slot.seasonId ?? string.Empty;
                if (string.IsNullOrWhiteSpace(seasonId))
                {
                    result.Add(new ProjectIssue(StatueIssue(statue, IssueSeverity.Warning, IssueCode.MissingSeasonId,
                        Loc.T("jeden ze slotów pór nie ma ID pory, więc gra go pominie. Wpisz ID (np. A) w polu Season Id albo zostaw slot bez puli.")), statue));
                    continue;
                }

                if (!seenSeasons.Add(seasonId))
                {
                    result.Add(new ProjectIssue(StatueIssue(statue, IssueSeverity.Warning, IssueCode.DuplicateSeasonId,
                        Loc.F("ID pory „{0}” występuje w dwóch slotach. Gra użyje pierwszego z nich, drugi jest ignorowany.", seasonId)), statue));
                    continue;
                }

                if (knownSeasonIds != null && !knownSeasonIds.Contains(seasonId))
                {
                    var known = new List<string>(knownSeasonIds);
                    known.Sort(StringComparer.Ordinal);
                    result.Add(new ProjectIssue(StatueIssue(statue, IssueSeverity.Warning, IssueCode.UnknownSeasonId,
                        Loc.F("ID pory „{0}” nie występuje w katalogu pór (znane: {1}). Sprawdź literówkę albo dodaj porę do katalogu; gra i tak użyje tego slotu dla pory o takim ID.",
                            seasonId, string.Join(", ", known))), statue));
                }

                // Pora bez własnej puli używa puli podstawowej (to zamierzone), więc nie ma czego sprawdzać.
                if (slot.pool == null || slot.pool.IsEmpty || slot.pool == basePool)
                    continue;

                AddPoolIssues(result, statue, PullConfigFactory.FromStatue(statue, seasonId), slot.pool);
            }

            AddRateUpIssues(result, statue);
            AddBannerIssues(result, statue);
            return result;
        }

        // Sprawdza bannery statuy: brak lub powtórzone ID, wyróżnione nagrody spoza puli, udział bez wyróżnionych
        // i oferty wymiany bez nagrody albo z kosztem 0. To ostrzeżenia: losowanie działa dalej.
        private static void AddBannerIssues(List<ProjectIssue> result, StatueDefinition statue)
        {
            if (statue.Banners == null)
                return;

            var seenIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (BannerDefinition banner in statue.Banners)
            {
                if (banner == null)
                    continue;

                                string bannerId = banner.Id ?? string.Empty;
                if (string.IsNullOrWhiteSpace(bannerId))
                {
                    result.Add(new ProjectIssue(StatueIssue(statue, IssueSeverity.Warning, IssueCode.BannerMissingId,
                        Loc.F("baner „{0}” nie ma ID, więc gra nie może go wybrać. Wpisz stałe ID w polu Id banera.", banner.DisplayName)), statue));
                    continue;
                }

                if (!seenIds.Add(bannerId))
                {
                    result.Add(new ProjectIssue(StatueIssue(statue, IssueSeverity.Warning, IssueCode.BannerDuplicateId,
                        Loc.F("ID banera „{0}” występuje dwa razy. Gra użyje pierwszego, drugi jest ignorowany.", bannerId)), statue));
                    continue;
                }

                var poolRewardIds = new HashSet<string>(StringComparer.Ordinal);
                if (banner.Pool != null)
                {
                    CollectRewardIds(banner.Pool, poolRewardIds);
                }
                else
                {
                    CollectRewardIds(statue.BasePool, poolRewardIds);
                    foreach (SeasonPoolSlot slot in statue.SeasonPools)
                    {
                        if (slot != null)
                            CollectRewardIds(slot.pool, poolRewardIds);
                    }
                }

                int featuredCount = 0;
                foreach (RewardDefinition featured in banner.FeaturedRewards)
                {
                    if (featured == null)
                        continue;

                    featuredCount++;
                    if (!poolRewardIds.Contains(featured.Id ?? string.Empty))
                    {
                        result.Add(new ProjectIssue(StatueIssue(statue, IssueSeverity.Warning, IssueCode.BannerFeaturedNotInPool,
                            Loc.F("baner „{0}”: wyróżniona nagroda „{1}” nie leży w puli, z której losuje ten baner, więc nigdy nie wypadnie. Dodaj ją do puli albo usuń z wyróżnionych.",
                                banner.DisplayName, featured.DisplayName)), statue));
                    }
                }

                if (featuredCount == 0 && banner.FeaturedSharePercent > 0)
                {
                    result.Add(new ProjectIssue(StatueIssue(statue, IssueSeverity.Warning, IssueCode.BannerNoFeatured,
                        Loc.F("baner „{0}” ma ustawiony udział wyróżnionych, ale lista wyróżnionych nagród jest pusta, więc nic nie zmienia.", banner.DisplayName)), statue));
                }

                int offerNumber = 0;
                foreach (BannerExchangeOffer offer in banner.ExchangeOffers)
                {
                    offerNumber++;
                    if (offer == null || offer.reward == null || offer.pointCost < 1 || offer.amount < 1)
                    {
                        result.Add(new ProjectIssue(StatueIssue(statue, IssueSeverity.Warning, IssueCode.BannerOfferInvalid,
                            Loc.F("baner „{0}”: oferta wymiany nr {1} nie ma nagrody albo ma koszt lub ilość mniejszą niż 1, więc gra ją pominie.",
                                banner.DisplayName, offerNumber)), statue));
                    }
                }
            }
        }

        // Sprawdza sekcję „Zwiększona szansa”: reguły bez nagrody lub z procentem 0, powtórzone nagrody
        // i nagrody, których nie ma w żadnej puli statuy. To tylko ostrzeżenia: losowanie działa dalej.
        private static void AddRateUpIssues(List<ProjectIssue> result, StatueDefinition statue)
        {
            RateUpSettings rateUp = statue.RateUp;
            if (rateUp == null || !rateUp.enabled)
                return;

            var poolRewardIds = new HashSet<string>(StringComparer.Ordinal);
            CollectRewardIds(statue.BasePool, poolRewardIds);
            foreach (SeasonPoolSlot slot in statue.SeasonPools)
            {
                if (slot != null)
                    CollectRewardIds(slot.pool, poolRewardIds);
            }

            var seenRewards = new HashSet<string>(StringComparer.Ordinal);
            int number = 0;
            foreach (RateUpRule rule in rateUp.rules ?? new List<RateUpRule>())
            {
                number++;
                if (rule == null || rule.reward == null)
                {
                    result.Add(new ProjectIssue(StatueIssue(statue, IssueSeverity.Warning, IssueCode.RateUpEmptyRule,
                        Loc.F("reguła zwiększonej szansy nr {0} nie ma przypisanej nagrody, więc nic nie zmienia.", number)), statue));
                    continue;
                }

                string rewardId = rule.reward.Id ?? string.Empty;
                string label = Loc.F("{0} (ID: {1})", rule.reward.DisplayName, rewardId.Length == 0 ? Loc.T("brak ID") : rewardId);

                if (rule.percentPerLevel <= 0)
                {
                    result.Add(new ProjectIssue(StatueIssue(statue, IssueSeverity.Warning, IssueCode.RateUpEmptyRule,
                        Loc.F("reguła zwiększonej szansy dla {0} ma 0 % na poziom, więc nic nie zmienia.", label)), statue));
                    continue;
                }

                if (!seenRewards.Add(rewardId))
                {
                    result.Add(new ProjectIssue(StatueIssue(statue, IssueSeverity.Warning, IssueCode.RateUpDuplicateReward,
                        Loc.F("nagroda {0} ma dwie reguły zwiększonej szansy. Działa pierwsza, druga jest ignorowana.", label)), statue));
                    continue;
                }

                if (!poolRewardIds.Contains(rewardId))
                {
                    result.Add(new ProjectIssue(StatueIssue(statue, IssueSeverity.Warning, IssueCode.RateUpRewardNotInPool,
                        Loc.F("reguła zwiększonej szansy dotyczy nagrody {0}, której nie ma w żadnej puli tej statuy, więc nic nie zmienia. Dodaj ją do puli albo usuń regułę.", label)), statue));
                    continue;
                }
            }

            if (number == 0)
            {
                result.Add(new ProjectIssue(StatueIssue(statue, IssueSeverity.Warning, IssueCode.RateUpEmptyRule,
                    Loc.T("zwiększona szansa jest włączona, ale lista reguł jest pusta, więc poziom niczego nie zmienia.")), statue));
            }
        }

        private static void CollectRewardIds(RewardPool pool, HashSet<string> ids)
        {
            if (pool == null)
                return;

            foreach (PoolEntry entry in pool.Entries)
            {
                if (entry != null && entry.reward != null && !string.IsNullOrEmpty(entry.reward.Id))
                    ids.Add(entry.reward.Id);
            }
        }

        // Który asset jest winny danemu problemowi: pula, nagroda czy sama statua.
        public static UnityEngine.Object ResolveTarget(StatueDefinition statue, RewardPool pool, ValidationIssue issue)
        {
            switch (issue.Code)
            {
                case IssueCode.EmptyPool:
                case IssueCode.ZeroTotalWeight:
                case IssueCode.NegativeWeight:
                case IssueCode.NonPositiveAmount:
                case IssueCode.DuplicateReward:
                    return pool != null ? (UnityEngine.Object)pool : statue;

                case IssueCode.MissingRewardId:
                    {
                        RewardDefinition reward = RewardAtEntry(pool, issue.EntryIndex);
                        if (reward != null)
                            return reward;
                        return pool != null ? (UnityEngine.Object)pool : statue;
                    }

                default:
                    return statue;
            }
        }

        private static void AddPoolIssues(List<ProjectIssue> result, StatueDefinition statue, PullConfig config, RewardPool pool)
        {
            foreach (ValidationIssue issue in PoolValidator.Validate(config))
                result.Add(new ProjectIssue(issue, ResolveTarget(statue, pool, issue)));
        }

        private static void AddDuplicateStatueIds(IReadOnlyList<StatueDefinition> statues, List<ProjectIssue> result)
        {
            var byId = new Dictionary<string, List<StatueDefinition>>();
            foreach (StatueDefinition statue in statues)
            {
                if (statue == null || string.IsNullOrWhiteSpace(statue.Id))
                    continue;

                List<StatueDefinition> group;
                if (!byId.TryGetValue(statue.Id, out group))
                {
                    group = new List<StatueDefinition>();
                    byId.Add(statue.Id, group);
                }
                group.Add(statue);
            }

            foreach (KeyValuePair<string, List<StatueDefinition>> pair in byId)
            {
                if (pair.Value.Count < 2)
                    continue;

                foreach (StatueDefinition statue in pair.Value)
                {
                    var others = new List<string>();
                    foreach (StatueDefinition other in pair.Value)
                    {
                        if (other != statue)
                            others.Add(Loc.F("„{0}”", other.DisplayName));
                    }

                    string message = Loc.F("Statua „{0}” (ID: {1}): to samo ID ma też statua {2}. ID statuy musi być unikalne, bo po nim zapisuje się licznik gwarancji.",
                        statue.DisplayName, pair.Key, string.Join(", ", others));
                    result.Add(new ProjectIssue(
                        new ValidationIssue(IssueSeverity.Error, IssueCode.DuplicateStatueId, pair.Key, statue.DisplayName,
                            string.Empty, string.Empty, -1, message),
                        statue));
                }
            }
        }

        private static void AddDuplicateRewardIds(IReadOnlyList<RewardDefinition> rewards, List<ProjectIssue> result)
        {
            var byId = new Dictionary<string, List<RewardDefinition>>();
            foreach (RewardDefinition reward in rewards)
            {
                if (reward == null || string.IsNullOrWhiteSpace(reward.Id))
                    continue;

                List<RewardDefinition> group;
                if (!byId.TryGetValue(reward.Id, out group))
                {
                    group = new List<RewardDefinition>();
                    byId.Add(reward.Id, group);
                }
                group.Add(reward);
            }

            foreach (KeyValuePair<string, List<RewardDefinition>> pair in byId)
            {
                if (pair.Value.Count < 2)
                    continue;

                foreach (RewardDefinition reward in pair.Value)
                {
                    var others = new List<string>();
                    foreach (RewardDefinition other in pair.Value)
                    {
                        if (other != reward)
                            others.Add(Loc.F("„{0}”", other.DisplayName));
                    }

                    string message = Loc.F("Nagroda „{0}” (ID: {1}): to samo ID ma też nagroda {2}. ID nagrody musi być unikalne, bo po nim zapisuje się ekwipunek.",
                        reward.DisplayName, pair.Key, string.Join(", ", others));
                    result.Add(new ProjectIssue(
                        new ValidationIssue(IssueSeverity.Error, IssueCode.DuplicateRewardAssetId, string.Empty, string.Empty,
                            string.Empty, string.Empty, -1, message),
                        reward));
                }
            }
        }

        // Problem dotyczący całej statuy, z komunikatem zaczynającym się od jej nazwy i ID.
        private static ValidationIssue StatueIssue(StatueDefinition statue, IssueSeverity severity, IssueCode code, string text)
        {
            string id = string.IsNullOrWhiteSpace(statue.Id) ? Loc.T("brak ID") : statue.Id;
            string message = Loc.F("Statua „{0}” (ID: {1}): {2}", statue.DisplayName, id, text);
            return new ValidationIssue(severity, code, statue.Id, statue.DisplayName, string.Empty, string.Empty, -1, message);
        }

        // Nagroda we wpisie o podanym numerze. Numeracja pomija puste wpisy, tak samo jak PullConfigFactory.
        private static RewardDefinition RewardAtEntry(RewardPool pool, int entryIndex)
        {
            if (pool == null || entryIndex < 0)
                return null;

            int index = 0;
            foreach (PoolEntry entry in pool.Entries)
            {
                if (entry == null)
                    continue;
                if (index == entryIndex)
                    return entry.reward;
                index++;
            }
            return null;
        }

        private static List<T> LoadAll<T>() where T : UnityEngine.Object
        {
            var paths = new List<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:" + typeof(T).Name))
                paths.Add(AssetDatabase.GUIDToAssetPath(guid));
            paths.Sort(string.CompareOrdinal);

            var result = new List<T>();
            foreach (string path in paths)
            {
                T asset = AssetDatabase.LoadAssetAtPath<T>(path);
                if (asset != null)
                    result.Add(asset);
            }
            return result;
        }
    }
}
