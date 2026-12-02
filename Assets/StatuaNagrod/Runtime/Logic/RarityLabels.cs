namespace StatuaNagrod
{
    // Polskie nazwy rzadkości do okien i komunikatów (rodzaj żeński: „nagroda rzadka”).
    public static class RarityLabels
    {
        public static string Polish(Rarity rarity)
        {
            switch (rarity)
            {
                case Rarity.Common: return Texts.T("zwykła");
                case Rarity.Uncommon: return Texts.T("niezwykła");
                case Rarity.Rare: return Texts.T("rzadka");
                case Rarity.Legendary: return Texts.T("legendarna");
                default: return rarity.ToString();
            }
        }

        // To samo z wielką literą, np. do kolumny w tabeli.
        public static string Capitalized(Rarity rarity)
        {
            string text = Polish(rarity);
            if (text.Length == 0)
                return text;
            return char.ToUpperInvariant(text[0]) + text.Substring(1);
        }
    }
}
