namespace StatuaNagrod
{
    // Dodatkowe dane od gry, które zmieniają losowanie, ale nie są częścią definicji statuy:
    // poziom Ognika (zwiększa szansę wybranych nagród, patrz RateUpSettings) i mnożnik ilości nagród (np. ×10).
    // Gra podaje je przy tworzeniu PullConfig: PullConfigFactory.FromStatue(statue, seasonId, modifiers).
    // Czysty C#, bez Unity.
    public sealed class PullModifiers
    {
        public static readonly PullModifiers None = new PullModifiers(0, 1);

        // ognikLevel mniejszy niż 0 liczy się jak 0, quantityMultiplier mniejszy niż 1 liczy się jak 1.
        public PullModifiers(int ognikLevel, int quantityMultiplier = 1)
        {
            OgnikLevel = ognikLevel < 0 ? 0 : ognikLevel;
            QuantityMultiplier = quantityMultiplier < 1 ? 1 : quantityMultiplier;
        }

        // Poziom Ognika: 0 = bez zwiększonej szansy.
        public int OgnikLevel { get; }

        // Przez ile mnożymy ilość każdej nagrody (1 = bez zmian, 10 = ×10).
        public int QuantityMultiplier { get; }

        public bool IsNone
        {
            get { return OgnikLevel == 0 && QuantityMultiplier == 1; }
        }
    }
}
