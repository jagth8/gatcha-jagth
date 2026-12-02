using UnityEngine;

namespace StatuaNagrod.Gameplay
{
    // Kolory rzadkości w oknach gracza. Zmień tu, jeśli chcesz inną paletę.
    public static class RarityColors
    {
        public static Color For(Rarity rarity)
        {
            switch (rarity)
            {
                case Rarity.Uncommon: return new Color(0.45f, 0.88f, 0.45f);
                case Rarity.Rare: return new Color(0.40f, 0.70f, 1.00f);
                case Rarity.Legendary: return new Color(1.00f, 0.75f, 0.20f);
                default: return new Color(0.85f, 0.85f, 0.85f);
            }
        }

        // Kolor jako tekst do znacznika <color=#RRGGBB> w tekście z formatowaniem.
        public static string Hex(Rarity rarity)
        {
            return "#" + ColorUtility.ToHtmlStringRGB(For(rarity));
        }
    }
}
