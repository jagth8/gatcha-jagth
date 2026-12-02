using System;
using System.Collections.Generic;

namespace StatuaNagrod.EditorTools
{
    // Kontrola przedmiotów specjalnych: ID (wymagane i unikalne), skrzynka (pula) i jej wagi.
    public static class SpecialItemValidator
    {
        public static List<ProjectIssue> Validate(IReadOnlyList<SpecialItemDefinition> items)
        {
            var result = new List<ProjectIssue>();
            var seen = new Dictionary<string, SpecialItemDefinition>(StringComparer.OrdinalIgnoreCase);

            foreach (SpecialItemDefinition item in items)
            {
                if (item == null)
                    continue;

                if (string.IsNullOrWhiteSpace(item.Id))
                {
                    result.Add(Issue(IssueSeverity.Error, IssueCode.SpecialItemMissingId, item,
                        Loc.F("Przedmiot specjalny „{0}” nie ma ID. Wpisz ID w jego assecie.", item.DisplayName)));
                }
                else if (seen.ContainsKey(item.Id))
                {
                    result.Add(Issue(IssueSeverity.Error, IssueCode.SpecialItemDuplicateId, item,
                        Loc.F("Przedmiot specjalny „{0}” ma to samo ID („{1}”) co „{2}”. Ich ilości zleją się w zapisie gry.",
                            item.DisplayName, item.Id, seen[item.Id].DisplayName)));
                }
                else
                {
                    seen.Add(item.Id, item);
                }

                if (item.Pool == null)
                {
                    result.Add(Issue(IssueSeverity.Warning, IssueCode.SpecialItemNoChest, item,
                        Loc.F("Przedmiot specjalny „{0}” nie ma puli skrzynki, więc nic nie otwiera.", item.DisplayName)));
                    continue;
                }

                var entries = new List<PoolEntrySnapshot>();
                foreach (PoolEntry entry in item.Pool.Entries)
                {
                    if (entry == null || entry.reward == null)
                        continue;
                    entries.Add(new PoolEntrySnapshot(entry.reward.Id, entry.reward.DisplayName, entry.reward.Rarity,
                        entry.amount, entry.weight));
                }

                long total = 0;
                foreach (PoolEntrySnapshot entry in entries)
                    total += Math.Max(0, entry.Weight);

                if (entries.Count == 0 || total == 0)
                {
                    result.Add(Issue(IssueSeverity.Error, IssueCode.SpecialItemChestInvalid, item,
                        Loc.F("Skrzynka przedmiotu „{0}” nie ma żadnej nagrody z wagą większą od 0.", item.DisplayName)));
                }
            }
            return result;
        }

        private static ProjectIssue Issue(IssueSeverity severity, IssueCode code, SpecialItemDefinition item, string message)
        {
            return new ProjectIssue(
                new ValidationIssue(severity, code, string.Empty, string.Empty, string.Empty, string.Empty, -1, message), item);
        }
    }
}
