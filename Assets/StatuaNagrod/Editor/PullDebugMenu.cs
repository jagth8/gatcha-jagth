using System.Text;
using UnityEditor;
using UnityEngine;

namespace StatuaNagrod.EditorTools
{
    // Szybki test losowania bez uruchamiania gry: zaznacz statuę w oknie Project i wybierz polecenie z menu.
    // Losuje na tymczasowym stanie (100 żetonów). Niczego nie zapisuje i nie zmienia w Twoich danych.
    public static class PullDebugMenu
    {
        private const string MenuPath = "Tools/Statua Nagród/Losuj ×10 w Console (zaznaczona statua)";

        [MenuItem(MenuPath)]
        public static void RollTen()
        {
            var statue = Selection.activeObject as StatueDefinition;
            if (statue == null)
                return;

            PullConfig config = PullConfigFactory.FromStatue(statue, null);
            var state = new PlayerState { tokens = 100 };
            var rng = SplitMix64Random.CreateWithRandomSeed();

            PullResult result = PullEngine.Pull(state, config, config.MultiPullCount, rng);
            if (!result.Success)
            {
                Debug.LogError(Loc.F("Statua Nagród: losowanie nie doszło do skutku.\n{0}", result.ErrorMessage), statue);
                return;
            }

            var text = new StringBuilder();
            text.AppendLine(Loc.F("Statua Nagród: {0} prób na statui „{1}” (pula: {2}). Koszt: {3} żetonów, zostało {4} z 100 testowych.",
                config.MultiPullCount, config.StatueName, config.PoolName, result.TokensSpent, result.TokensLeft));
            foreach (PullOutcome outcome in result.Outcomes)
            {
                string mark = outcome.Guaranteed ? Loc.T("  [GWARANCJA]") : string.Empty;
                text.AppendLine(outcome.Index + ". " + outcome.RewardName + " ×" + outcome.Amount +
                                " (" + outcome.Rarity + ")" + mark);
            }
            Debug.Log(text.ToString(), statue);
        }

        [MenuItem(MenuPath, true)]
        private static bool RollTenValidate()
        {
            return Selection.activeObject is StatueDefinition;
        }
    }
}
