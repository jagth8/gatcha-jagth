namespace StatuaNagrod.EditorTools
{
    // Teksty, które w kodzie gry są tylko po polsku (np. nazwy rzadkości), podane w wybranym języku narzędzia.
    internal static class EditorText
    {
        // Mała litera, np. „rzadka” / „rare” / „レア”.
        public static string Rarity(Rarity rarity)
        {
            return Loc.T(RarityLabels.Polish(rarity));
        }

        // Wielka litera na początku, np. do kolumny w tabeli. Dla japońskiego nic się nie zmienia.
        public static string RarityCapitalized(Rarity rarity)
        {
            string text = Rarity(rarity);
            if (text.Length == 0)
                return text;
            return char.ToUpperInvariant(text[0]) + text.Substring(1);
        }
    }
}
