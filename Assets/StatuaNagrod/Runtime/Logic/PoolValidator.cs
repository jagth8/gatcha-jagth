using System;
using System.Collections.Generic;

namespace StatuaNagrod
{
    public enum IssueSeverity
    {
        Warning = 0,
        Error = 1
    }

    public enum IssueCode
    {
        MissingStatueId,
        InvalidCost,
        InvalidMultiPullCount,
        EmptyPool,
        MissingRewardId,
        NegativeWeight,
        NonPositiveAmount,
        ZeroTotalWeight,
        InvalidGuaranteeThreshold,
        GuaranteeWithoutEligibleReward,
        DuplicateReward,

        // Kody sprawdzane na poziomie całego projektu (ProjectValidator w edytorze).
        DuplicateStatueId,
        DuplicateRewardAssetId,
        DuplicateSeasonId,
        MissingSeasonId,

        // Kody materiałów z potworów (MaterialValidator w edytorze). Dopisane na końcu, żeby nie zmienić numerów starych kodów.
        MissingMaterialId,
        DuplicateMaterialId,
        EmptyMaterialDropTable,
        MaterialCombinationInvalid,

        // Pory roku (dopisane na końcu, żeby nie zmienić numerów starych kodów).
        UnknownSeasonId,

        // Miękka gwarancja (dopisane na końcu, żeby nie zmienić numerów starych kodów).
        SoftPityNeedsGuarantee,
        InvalidSoftPity,
        SoftPityNeverStarts,

        // Zwiększona szansa i poziom Ognika (sprawdza ProjectValidator; dopisane na końcu).
        RateUpEmptyRule,
        RateUpDuplicateReward,
        RateUpRewardNotInPool,

        // Dropy materiałów z warunkiem „tylko w mieszance” / „tylko razem z” (dopisane na końcu).
        DropConditionEmptySlot,
        DropConditionUnreachable,

        // Bannery (sprawdza ProjectValidator; dopisane na końcu).
        BannerMissingId,
        BannerDuplicateId,
        BannerFeaturedNotInPool,
        BannerNoFeatured,
        BannerOfferInvalid,

        // Przedmioty specjalne (sprawdza ProjectValidator; dopisane na końcu).
        SpecialItemMissingId,
        SpecialItemDuplicateId,
        SpecialItemNoChest,
        SpecialItemChestInvalid,
        InvalidDateWindow
    }

    // Jeden problem znaleziony w puli. Komunikat wskazuje konkretną statuę i pulę.
    public sealed class ValidationIssue
    {
        public ValidationIssue(IssueSeverity severity, IssueCode code, PullConfig config, int entryIndex, string message)
            : this(severity, code, config.StatueId, config.StatueName, config.PoolName, config.SeasonId, entryIndex, message)
        {
        }

        // Dla problemów, które nie wynikają z jednej konfiguracji losowania (np. to samo ID w dwóch statuach).
        public ValidationIssue(IssueSeverity severity, IssueCode code, string statueId, string statueName,
            string poolName, string seasonId, int entryIndex, string message)
        {
            Severity = severity;
            Code = code;
            StatueId = statueId ?? string.Empty;
            StatueName = statueName ?? string.Empty;
            PoolName = poolName ?? string.Empty;
            SeasonId = seasonId ?? string.Empty;
            EntryIndex = entryIndex;
            Message = message ?? string.Empty;
        }

        public IssueSeverity Severity { get; }
        public IssueCode Code { get; }
        public string StatueId { get; }
        public string StatueName { get; }
        public string PoolName { get; }
        public string SeasonId { get; }

        // Numer wpisu liczony od 0, albo -1, gdy problem dotyczy całej puli lub statuy.
        public int EntryIndex { get; }

        public string Message { get; }
    }

    // Sprawdza pulę przed losowaniem. Błędy blokują losowanie, ostrzeżenia nie.
    public static class PoolValidator
    {
        public static List<ValidationIssue> Validate(PullConfig config)
        {
            var issues = new List<ValidationIssue>();

            if (string.IsNullOrWhiteSpace(config.StatueId))
                Add(issues, config, IssueSeverity.Error, IssueCode.MissingStatueId, -1,
                    Texts.T("brak ID statuy. Wpisz stałe ID w statui, np. statue_testowa."));

            if (config.CostPerPull < 1)
                Add(issues, config, IssueSeverity.Error, IssueCode.InvalidCost, -1,
                    Texts.F("koszt jednej próby musi wynosić co najmniej 1 żeton (jest {0}).", config.CostPerPull));

            if (config.MultiPullCount < 1)
                Add(issues, config, IssueSeverity.Error, IssueCode.InvalidMultiPullCount, -1,
                    Texts.F("liczba prób w przycisku ×10 musi wynosić co najmniej 1 (jest {0}).", config.MultiPullCount));

            IReadOnlyList<PoolEntrySnapshot> entries = config.Entries;
            if (entries.Count == 0)
            {
                Add(issues, config, IssueSeverity.Error, IssueCode.EmptyPool, -1,
                    Texts.T("pula nie ma żadnych wpisów. Dodaj nagrody w oknie Statua Nagród (zakładka Pula) albo przypisz pulę w polu Base Pool statuy."));
                return issues;
            }

            long totalWeight = 0;
            bool anyEligibleForGuarantee = false;
            var firstIndexOfReward = new Dictionary<string, int>();

            for (int i = 0; i < entries.Count; i++)
            {
                PoolEntrySnapshot entry = entries[i];
                string label = Texts.F("wpis {0} („{1}”)", i + 1, entry.RewardName);
                bool hasId = !string.IsNullOrWhiteSpace(entry.RewardId);

                if (!hasId)
                {
                    Add(issues, config, IssueSeverity.Error, IssueCode.MissingRewardId, i,
                        Texts.F("wpis {0}: brak ID nagrody. Przypisz nagrodę i sprawdź, czy ma wpisane ID.", i + 1));
                }
                else if (firstIndexOfReward.ContainsKey(entry.RewardId))
                {
                    Add(issues, config, IssueSeverity.Warning, IssueCode.DuplicateReward, i,
                        Texts.F("wpisy {0} i {1} mają tę samą nagrodę („{2}”). Jej szansa to suma wag obu wpisów.",
                            firstIndexOfReward[entry.RewardId] + 1, i + 1, entry.RewardId));
                }
                else
                {
                    firstIndexOfReward.Add(entry.RewardId, i);
                }

                if (entry.Weight < 0)
                {
                    Add(issues, config, IssueSeverity.Error, IssueCode.NegativeWeight, i,
                        Texts.F("{0}: waga jest ujemna ({1}). Ustaw wagę 0 lub większą.", label, entry.Weight));
                }
                else
                {
                    totalWeight += entry.Weight;
                }

                if (entry.Amount < 1)
                {
                    Add(issues, config, IssueSeverity.Error, IssueCode.NonPositiveAmount, i,
                        Texts.F("{0}: ilość musi wynosić co najmniej 1 (jest {1}).", label, entry.Amount));
                }

                if (hasId && entry.Amount >= 1 && config.Guarantee.IsEligible(entry))
                    anyEligibleForGuarantee = true;
            }

            if (totalWeight == 0)
            {
                Add(issues, config, IssueSeverity.Error, IssueCode.ZeroTotalWeight, -1,
                    Texts.T("suma wag wynosi 0, nic nie może wypaść. Ustaw wagę większą od 0 w co najmniej jednym wpisie."));
            }

            if (config.Guarantee.Enabled)
            {
                if (config.Guarantee.Threshold < 2)
                {
                    Add(issues, config, IssueSeverity.Error, IssueCode.InvalidGuaranteeThreshold, -1,
                        Texts.F("próg gwarancji N musi wynosić co najmniej 2 (jest {0}).", config.Guarantee.Threshold));
                }

                if (!anyEligibleForGuarantee)
                {
                    Add(issues, config, IssueSeverity.Error, IssueCode.GuaranteeWithoutEligibleReward, -1,
                        Texts.F("gwarancja jest włączona (rzadkość „{0}” lub lepsza), ale pula nie ma takiej nagrody z wagą (albo własną wagą gwarancji) większą od 0. Dodaj taką nagrodę albo wyłącz gwarancję.",
                            config.Guarantee.MinRarity));
                }
            }

            ValidateSoftPity(issues, config);

            return issues;
        }

        // Miękka gwarancja jest dodatkiem do gwarancji, więc jej błędy to tylko ostrzeżenia: losowanie działa dalej,
        // a podbicie szansy po prostu nie następuje.
        private static void ValidateSoftPity(List<ValidationIssue> issues, PullConfig config)
        {
            GuaranteeRule rule = config.Guarantee;
            if (!rule.HasSoftSettings)
                return;

            if (!rule.Enabled)
            {
                Add(issues, config, IssueSeverity.Warning, IssueCode.SoftPityNeedsGuarantee, -1,
                    Texts.T("miękka gwarancja jest ustawiona, ale gwarancja jest wyłączona, więc podbicie szansy nie działa. Włącz gwarancję albo wyłącz miękką gwarancję."));
                return;
            }

            if (!rule.SoftEnabled)
            {
                Add(issues, config, IssueSeverity.Warning, IssueCode.InvalidSoftPity, -1,
                    Texts.F("miękka gwarancja ma błędne ustawienia (start {0}, krok {1} pkt proc.), więc podbicie szansy nie działa. Start musi wynosić co najmniej 1, a krok być większy od 0.",
                        rule.SoftStart, rule.SoftStepBasisPoints / 100.0));
                return;
            }

            // Twarda gwarancja działa przy N-1 nietrafieniach, więc podbicie ma sens tylko od 1 do N-2 nietrafień.
            if (rule.SoftStart > rule.Threshold - 2)
            {
                Add(issues, config, IssueSeverity.Warning, IssueCode.SoftPityNeverStarts, -1,
                    Texts.F("miękka gwarancja zaczyna się po {0} nietrafieniach, ale twarda gwarancja działa już po {1}, więc podbicie nigdy nie zadziała. Ustaw start na najwyżej {2}.",
                        rule.SoftStart, rule.Threshold - 1, Math.Max(1, rule.Threshold - 2)));
            }
        }

        public static bool HasErrors(IEnumerable<ValidationIssue> issues)
        {
            foreach (var issue in issues)
            {
                if (issue.Severity == IssueSeverity.Error)
                    return true;
            }
            return false;
        }

        // Wszystkie błędy (bez ostrzeżeń) jako tekst, jeden pod drugim.
        public static string JoinErrors(IEnumerable<ValidationIssue> issues)
        {
            var lines = new List<string>();
            foreach (var issue in issues)
            {
                if (issue.Severity == IssueSeverity.Error)
                    lines.Add(issue.Message);
            }
            return string.Join("\n", lines);
        }

        private static void Add(List<ValidationIssue> issues, PullConfig config, IssueSeverity severity,
            IssueCode code, int entryIndex, string text)
        {
            issues.Add(new ValidationIssue(severity, code, config, entryIndex, Where(config) + ": " + text));
        }

        // Początek każdego komunikatu: która statua, która pula i która pora.
        private static string Where(PullConfig config)
        {
            string statueId = string.IsNullOrWhiteSpace(config.StatueId) ? Texts.T("brak ID") : config.StatueId;
            string where = Texts.F("Statua „{0}” (ID: {1}), pula „{2}”", config.StatueName, statueId, config.PoolName);
            if (!string.IsNullOrEmpty(config.SeasonId))
                where += Texts.F(", pora {0}", config.SeasonId);
            return where;
        }
    }
}
