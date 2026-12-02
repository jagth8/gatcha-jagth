using System.Globalization;

namespace StatuaNagrod
{
    // Szanse wpisów puli w procentach. Korzysta z nich okno edytora i raport symulatora,
    // a liczą się tą samą regułą co losowanie w grze (PoolMath: waga / suma wag).
    public static class PoolChances
    {
        // Szansa każdego wpisu w zwykłej próbie. Numer w tablicy = numer wpisu w puli.
        public static double[] ForNormalPull(PullConfig config)
        {
            var weights = new int[config.Entries.Count];
            for (int i = 0; i < weights.Length; i++)
                weights[i] = config.Entries[i].Weight;
            return PoolMath.Percentages(weights);
        }

        // Szansa każdego wpisu w próbie gwarantowanej: tylko nagrody uprawnione (rzadkie lub lepsze, waga > 0)
        // dzielą 100 % proporcjonalnie do swoich wag gwarancji (własnych albo, gdy ich nie ustawiono, zwykłych wag).
        // Gdy gwarancja jest wyłączona, wszystkie wartości to 0.
        public static double[] ForGuaranteedPull(PullConfig config)
        {
            var weights = new int[config.Entries.Count];
            if (config.Guarantee.Enabled)
            {
                for (int i = 0; i < weights.Length; i++)
                {
                    PoolEntrySnapshot entry = config.Entries[i];
                    if (config.Guarantee.IsEligible(entry))
                        weights[i] = entry.EffectiveGuaranteeWeight;
                }
            }
            return PoolMath.Percentages(weights);
        }

        // Procent w polskim zapisie, np. "70,00 %".
        public static string FormatPercent(double percent)
        {
            return percent.ToString("0.00", CultureInfo.InvariantCulture).Replace('.', ',') + " %";
        }
    }
}
