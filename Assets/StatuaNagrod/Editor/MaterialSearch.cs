using System;
using System.Collections.Generic;

namespace StatuaNagrod.EditorTools
{
    // Wyszukiwanie materiałów w oknie edytora (zakładka „Materiały”). Czysta logika, bez rysowania.
    public static class MaterialSearch
    {
        // Zwraca materiały, w których nazwie, nazwie potwora albo ID jest podany fragment (bez rozróżniania wielkości liter).
        // Pusty fragment zwraca wszystkie. Puste elementy listy są pomijane. Wynik jest posortowany po nazwie.
        public static List<MaterialDefinition> Filter(IReadOnlyList<MaterialDefinition> all, string fragment)
        {
            var result = new List<MaterialDefinition>();
            if (all == null)
                return result;

            string needle = (fragment ?? string.Empty).Trim();
            foreach (MaterialDefinition material in all)
            {
                if (material == null)
                    continue;

                if (needle.Length == 0 || Contains(material.DisplayName, needle) ||
                    Contains(material.MonsterName, needle) || Contains(material.Id, needle))
                {
                    result.Add(material);
                }
            }

            result.Sort(CompareByName);
            return result;
        }

        private static bool Contains(string text, string needle)
        {
            return !string.IsNullOrEmpty(text) && text.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static int CompareByName(MaterialDefinition a, MaterialDefinition b)
        {
            int byName = string.Compare(a.DisplayName, b.DisplayName, StringComparison.OrdinalIgnoreCase);
            if (byName != 0)
                return byName;

            return string.Compare(a.Id, b.Id, StringComparison.OrdinalIgnoreCase);
        }
    }
}
