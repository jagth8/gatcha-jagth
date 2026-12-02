using System.Collections.Generic;
using System.Text;

namespace StatuaNagrod.EditorTools
{
    // Generuje skrypt „połączenia z ekwipunkiem”: komponent, który przepisuje nagrody ze statuy do Twojego ekwipunku
    // i pozwala grze dawać oraz odbierać walutę. Czysty tekst, bez Unity, więc da się go testować.
    public static class BridgeScriptTemplate
    {
        public const string DefaultClassName = "StatuaPolaczenie";

        // Znacznik, który widać w wygenerowanym pliku w miejscu, gdzie wpisujesz własny kod.
        public const string InventoryMarker = "TU PODEPNIJ SWÓJ EKWIPUNEK";

        // Zamienia dowolny napis na poprawną nazwę klasy C#: bez polskich znaków, spacji i znaków specjalnych,
        // słowa łączone w PascalCase. Zaczyna się od litery albo „_”. Pusty wynik to „StatuaPolaczenie”.
        public static string SanitizeIdentifier(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return DefaultClassName;

            string mapped = name.Trim()
                .Replace('ą', 'a').Replace('ć', 'c').Replace('ę', 'e').Replace('ł', 'l').Replace('ń', 'n')
                .Replace('ó', 'o').Replace('ś', 's').Replace('ź', 'z').Replace('ż', 'z')
                .Replace('Ą', 'A').Replace('Ć', 'C').Replace('Ę', 'E').Replace('Ł', 'L').Replace('Ń', 'N')
                .Replace('Ó', 'O').Replace('Ś', 'S').Replace('Ź', 'Z').Replace('Ż', 'Z');

            var result = new StringBuilder(mapped.Length);
            bool startOfWord = true;
            foreach (char c in mapped)
            {
                bool letter = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z');
                bool digit = c >= '0' && c <= '9';
                if (letter || digit || c == '_')
                {
                    result.Append(startOfWord && letter ? char.ToUpperInvariant(c) : c);
                    startOfWord = c == '_';
                }
                else
                {
                    startOfWord = true;
                }
            }

            if (result.Length == 0)
                return DefaultClassName;

            char first = result[0];
            if (first >= '0' && first <= '9')
                result.Insert(0, '_');

            return result.ToString();
        }

        // Tekst gotowego pliku .cs. Pusta przestrzeń nazw = bez bloku namespace.
        public static string Generate(string className, string ns)
        {
            string name = SanitizeIdentifier(className);
            string space = string.IsNullOrWhiteSpace(ns) ? string.Empty : ns.Trim();

            var lines = new List<string>
            {
                "// Połączenie statui z Twoim ekwipunkiem. Wygenerowane przez Tools → Statua Nagród → Studio (Start → Dodaj do gry).",
                "// Ten plik jest Twój: edytuj go swobodnie, dodatek nigdy go nie nadpisuje.",
                "//",
                "// Jak tego używać:",
                "// 1. Dodaj ten komponent do dowolnego obiektu w scenie (np. do obiektu „Systemy statuy”).",
                "// 2. W metodzie OnRewardGranted wpisz kod, który dodaje przedmiot do Twojego ekwipunku.",
                "// 3. Walutę gry dawaj i odbieraj przez AddCurrency (saldo każdej waluty jest osobne; null = żetony).",
                "//",
                "// Najważniejsze wywołania dodatku, gdy ich potrzebujesz:",
                "//   PlayerStateHolder.Current.SetActiveBanner(statua, \"id_banera\")  włącza baner tylko tej statuy",
                "//   PlayerStateHolder.Current.SetSeason(\"A\")                       ustawia porę roku",
                "//   PlayerStateHolder.Current.AddReward(\"id_nagrody\", 1)            dodaje przedmiot do ekwipunku dodatku",
                "using StatuaNagrod;",
                "using StatuaNagrod.Gameplay;",
                "using UnityEngine;",
                string.Empty
            };

            var body = new List<string>
            {
                "[DisallowMultipleComponent]",
                "public sealed class " + name + " : MonoBehaviour",
                "{",
                "    private void OnEnable()",
                "    {",
                "        StatueEvents.OnPullStarted += HandlePullStarted;",
                "    }",
                "",
                "    private void OnDisable()",
                "    {",
                "        StatueEvents.OnPullStarted -= HandlePullStarted;",
                "    }",
                "",
                "    // Leci raz na każde losowanie, także gdy gracz od razu zamknie okno. Nagrody są już w stanie gracza dodatku.",
                "    private void HandlePullStarted(PullStartedInfo info)",
                "    {",
                "        foreach (PullOutcome outcome in info.Outcomes)",
                "            OnRewardGranted(outcome.RewardId, outcome.Amount);",
                "    }",
                "",
                "    // " + InventoryMarker + ":",
                "    // tu dodaj przedmiot do własnego ekwipunku, np. MojEkwipunek.Dodaj(rewardId, amount);",
                "    // Nie dodawaj tych samych nagród w dwóch miejscach naraz.",
                "    private void OnRewardGranted(string rewardId, int amount)",
                "    {",
                "    }",
                "",
                "    // Saldo waluty gracza (null = żetony).",
                "    public int GetCurrency(CurrencyDefinition currency)",
                "    {",
                "        PlayerStateHolder holder = PlayerStateHolder.Current;",
                "        return holder != null ? holder.GetBalance(currency) : 0;",
                "    }",
                "",
                "    // Dodaje walutę graczowi (ujemna kwota odbiera; saldo nie spada poniżej 0).",
                "    public void AddCurrency(CurrencyDefinition currency, int amount)",
                "    {",
                "        PlayerStateHolder holder = PlayerStateHolder.Current;",
                "        if (holder != null)",
                "            holder.AddCurrency(currency, amount);",
                "    }",
                "}"
            };

            var text = new StringBuilder();
            foreach (string line in lines)
                text.Append(line).Append('\n');

            if (space.Length > 0)
            {
                text.Append("namespace ").Append(space).Append('\n');
                text.Append("{\n");
                foreach (string line in body)
                    text.Append(line.Length == 0 ? string.Empty : "    " + line).Append('\n');
                text.Append("}\n");
            }
            else
            {
                foreach (string line in body)
                    text.Append(line).Append('\n');
            }

            return text.ToString();
        }
    }
}
