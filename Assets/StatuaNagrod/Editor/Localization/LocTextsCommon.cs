using System;

namespace StatuaNagrod.EditorTools
{
    // Tłumaczenia tekstów wspólnych dla całego narzędzia (np. nazwy rzadkości z RarityLabels).
    internal static class LocTextsCommon
    {
        internal static void Fill(Action<string, string, string> add)
        {
            add("zwykła", "common", "コモン");
            add("niezwykła", "uncommon", "アンコモン");
            add("rzadka", "rare", "レア");
            add("legendarna", "legendary", "レジェンダリー");
        }
    }
}
