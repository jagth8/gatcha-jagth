using System.Collections.Generic;

namespace StatuaNagrod.EditorTools
{
    // Kontrola materiałów w projekcie: ID materiałów, tabele dropów i ręczne kombinacje statuy.
    // Wyniki trafiają do zakładki „Kontrola projektu” razem z assetem, który trzeba poprawić.
    public static class MaterialValidator
    {
        public static List<ProjectIssue> Validate(IReadOnlyList<MaterialDefinition> materials, IReadOnlyList<StatueDefinition> statues)
        {
            var result = new List<ProjectIssue>();

            if (materials != null)
            {
                AddDuplicateIds(materials, result);
                foreach (MaterialDefinition material in materials)
                {
                    if (material != null)
                        ValidateMaterial(material, result);
                }
            }

            if (statues != null)
            {
                foreach (StatueDefinition statue in statues)
                {
                    if (statue != null)
                    {
                        ValidateCombinations(statue, result);
                        ValidateMixDrops(statue, result);
                    }
                }
            }
            return result;
        }

        private static void ValidateMaterial(MaterialDefinition material, List<ProjectIssue> result)
        {
            if (string.IsNullOrWhiteSpace(material.Id))
            {
                result.Add(MaterialIssue(material, IssueCode.MissingMaterialId,
                    Loc.T("brak ID. Wpisz stałe ID w zakładce „Materiały”, np. material_luska_smoka.")));
            }

            bool anyStrength = false;
            int number = 0;
            foreach (MaterialDrop drop in material.Drops)
            {
                number++;
                if (drop == null)
                    continue;

                if (drop.strength > 0)
                    anyStrength = true;

                if (drop.onlyWith != null && drop.onlyWith.Contains(null))
                {
                    result.Add(MaterialIssue(material, IssueSeverity.Warning, IssueCode.DropConditionEmptySlot,
                        Loc.F("drop {0} ma pusty slot na liście „Tylko razem z”. Wybierz materiał albo usuń slot.", number)));
                }

                if (drop.reward == null)
                {
                    result.Add(MaterialIssue(material, IssueCode.MissingRewardId,
                        Loc.F("drop {0} nie ma przypisanej nagrody. Wybierz nagrodę albo usuń drop.", number)));
                }
                else if (drop.amount < 1)
                {
                    result.Add(MaterialIssue(material, IssueCode.NonPositiveAmount,
                        Loc.F("drop {0} ({1}) ma ilość {2}. Ilość musi wynosić co najmniej 1.", number, drop.reward.DisplayName, drop.amount)));
                }
            }

            if (!anyStrength)
            {
                result.Add(MaterialIssue(material, IssueCode.EmptyMaterialDropTable,
                    Loc.T("żaden drop nie ma siły większej od 0, więc nic nie może z niego wypaść. Dodaj drop i ustaw suwak.")));
            }
        }

        private static void AddDuplicateIds(IReadOnlyList<MaterialDefinition> materials, List<ProjectIssue> result)
        {
            var byId = new Dictionary<string, List<MaterialDefinition>>();
            foreach (MaterialDefinition material in materials)
            {
                if (material == null || string.IsNullOrWhiteSpace(material.Id))
                    continue;

                List<MaterialDefinition> group;
                if (!byId.TryGetValue(material.Id, out group))
                {
                    group = new List<MaterialDefinition>();
                    byId.Add(material.Id, group);
                }
                group.Add(material);
            }

            foreach (KeyValuePair<string, List<MaterialDefinition>> pair in byId)
            {
                if (pair.Value.Count < 2)
                    continue;

                foreach (MaterialDefinition material in pair.Value)
                {
                    var others = new List<string>();
                    foreach (MaterialDefinition other in pair.Value)
                    {
                        if (other != material)
                            others.Add(Loc.F("„{0}”", other.DisplayName));
                    }

                    result.Add(MaterialIssue(material, IssueCode.DuplicateMaterialId,
                        Loc.F("to samo ID ma też materiał {0}. ID materiału musi być unikalne, bo po nim zapisuje się kieszeń gracza.", string.Join(", ", others))));
                }
            }
        }

        private static void ValidateCombinations(StatueDefinition statue, List<ProjectIssue> result)
        {
            foreach (MaterialCombination combination in statue.ManualCombinations)
            {
                if (combination == null)
                    continue;

                var names = new List<string>();
                var seen = new HashSet<MaterialDefinition>();
                bool hasEmptySlot = false;
                bool hasRepeat = false;
                var notAccepted = new List<string>();

                int count = combination.materials == null ? 0 : combination.materials.Count;
                for (int i = 0; i < count; i++)
                {
                    MaterialDefinition material = combination.materials[i];
                    if (material == null)
                    {
                        hasEmptySlot = true;
                        names.Add(Loc.T("(pusty)"));
                        continue;
                    }

                    names.Add(material.DisplayName);
                    if (!seen.Add(material))
                        hasRepeat = true;
                    if (!IsAccepted(statue, material))
                        notAccepted.Add(Loc.F("„{0}”", material.DisplayName));
                }

                string title = names.Count > 0 ? string.Join(" + ", names) : Loc.T("(bez materiałów)");

                if (count < 2)
                {
                    result.Add(CombinationIssue(statue, title,
                        Loc.F("kombinacja musi mieć co najmniej 2 materiały (ma {0}). Dla jednego materiału wystarczy jego własna tabela.", count)));
                }
                if (hasEmptySlot)
                    result.Add(CombinationIssue(statue, title, Loc.T("jeden ze slotów materiału jest pusty.")));
                if (hasRepeat)
                    result.Add(CombinationIssue(statue, title, Loc.T("ten sam materiał jest wpisany dwa razy.")));
                if (notAccepted.Count > 0)
                {
                    result.Add(CombinationIssue(statue, title,
                        Loc.F("statua nie przyjmuje materiału {0}. Dodaj go do materiałów statuy albo usuń kombinację.", string.Join(", ", notAccepted))));
                }

                bool anyStrength = false;
                if (combination.drops != null)
                {
                    foreach (MaterialDrop drop in combination.drops)
                    {
                        if (drop != null && drop.strength > 0)
                            anyStrength = true;
                    }
                }
                if (!anyStrength)
                {
                    result.Add(CombinationIssue(statue, title,
                        Loc.T("suma sił dropów wynosi 0, więc ta kombinacja nic by nie wylosowała. Ustaw suwaki.")));
                }
            }
        }

        // Drop „tylko w mieszance” albo „tylko razem z” musi dać się odblokować na tej statui: statua przyjmuje wymagane
        // materiały i pozwala włożyć naraz tyle rodzajów, ile drop wymaga. Inaczej drop nigdy nie wypadnie.
        private static void ValidateMixDrops(StatueDefinition statue, List<ProjectIssue> result)
        {
            foreach (MaterialDefinition material in statue.AcceptedMaterials)
            {
                if (material == null)
                    continue;

                int number = 0;
                foreach (MaterialDrop drop in material.Drops)
                {
                    number++;
                    if (drop == null || drop.strength <= 0 || (!drop.mixOnly && (drop.onlyWith == null || drop.onlyWith.Count == 0)))
                        continue;

                    var needed = new HashSet<MaterialDefinition> { material };
                    var missing = new List<string>();
                    if (drop.onlyWith != null)
                    {
                        foreach (MaterialDefinition other in drop.onlyWith)
                        {
                            if (other == null)
                                continue;

                            needed.Add(other);
                            if (!IsAccepted(statue, other))
                                missing.Add(Loc.F("„{0}”", other.DisplayName));
                        }
                    }

                    if (drop.mixOnly && needed.Count < 2)
                        needed.Add(null);

                    string problem = null;
                    if (missing.Count > 0)
                    {
                        problem = Loc.F("statua nie przyjmuje materiału {0}", string.Join(", ", missing));
                    }
                    else if (needed.Count > statue.MaxMaterials)
                    {
                        problem = Loc.F("drop wymaga {0} rodzajów naraz, a statua pozwala włożyć najwyżej {1}", needed.Count, statue.MaxMaterials);
                    }
                    else if (drop.mixOnly && CountAcceptedKinds(statue) < 2)
                    {
                        problem = Loc.T("statua przyjmuje tylko jeden rodzaj materiału, więc nie da się nic zmieszać");
                    }

                    if (problem == null)
                        continue;

                    result.Add(MaterialIssue(material, IssueSeverity.Warning, IssueCode.DropConditionUnreachable,
                        Loc.F("drop {0} nigdy nie wypadnie na statui „{1}”: {2}.", number, statue.DisplayName, problem)));
                }
            }
        }

        private static int CountAcceptedKinds(StatueDefinition statue)
        {
            var kinds = new HashSet<MaterialDefinition>();
            foreach (MaterialDefinition accepted in statue.AcceptedMaterials)
            {
                if (accepted != null)
                    kinds.Add(accepted);
            }
            return kinds.Count;
        }

        private static bool IsAccepted(StatueDefinition statue, MaterialDefinition material)
        {
            foreach (MaterialDefinition accepted in statue.AcceptedMaterials)
            {
                if (accepted == material)
                    return true;
            }
            return false;
        }

        // Problem materiału: komunikat zaczyna się od nazwy i ID materiału.
        private static ProjectIssue MaterialIssue(MaterialDefinition material, IssueCode code, string text)
        {
            return MaterialIssue(material, IssueSeverity.Error, code, text);
        }

        private static ProjectIssue MaterialIssue(MaterialDefinition material, IssueSeverity severity, IssueCode code, string text)
        {
            string id = string.IsNullOrWhiteSpace(material.Id) ? Loc.T("brak ID") : material.Id;
            string message = Loc.F("Materiał „{0}” (ID: {1}): {2}", material.DisplayName, id, text);
            return new ProjectIssue(
                new ValidationIssue(severity, code, string.Empty, string.Empty, string.Empty, string.Empty, -1, message),
                material);
        }

        // Problem ręcznej kombinacji: komunikat zaczyna się od nazwy statuy i kombinacji.
        private static ProjectIssue CombinationIssue(StatueDefinition statue, string title, string text)
        {
            string message = Loc.F("Statua „{0}”, kombinacja „{1}”: {2}", statue.DisplayName, title, text);
            return new ProjectIssue(
                new ValidationIssue(IssueSeverity.Error, IssueCode.MaterialCombinationInvalid, statue.Id, statue.DisplayName,
                    string.Empty, string.Empty, -1, message),
                statue);
        }
    }
}
