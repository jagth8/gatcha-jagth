using System;
using System.Collections.Generic;

namespace StatuaNagrod
{
    // Przeliczanie między procentami rzadkości ("20% legendarnych") a wagami wpisów puli.
    public static class RarityShares
    {
        public const int RarityCount = 4;

        // Udział każdej rzadkości (indeks = (int)Rarity) w łącznej wadze puli, w procentach. Pusta pula daje same zera.
        public static double[] Compute(IReadOnlyList<PoolEntrySnapshot> entries)
        {
            var result = new double[RarityCount];
            if (entries == null)
                return result;

            long total = 0;
            var perRarity = new long[RarityCount];
            foreach (PoolEntrySnapshot entry in entries)
            {
                if (entry == null || entry.Weight <= 0)
                    continue;
                int index = (int)entry.Rarity;
                if (index < 0 || index >= RarityCount)
                    continue;
                perRarity[index] += entry.Weight;
                total += entry.Weight;
            }

            if (total == 0)
                return result;
            for (int i = 0; i < RarityCount; i++)
                result[i] = perRarity[i] * 100.0 / total;
            return result;
        }

        // Zamienia procenty na wagę jednego wpisu w każdej rzadkości. percents i counts mają po 4 pozycje
        // (counts = ile nagród ma dana rzadkość). Suma procentów musi wynosić 100, a rzadkość bez nagród nie może mieć > 0%.
        // Dokładność: setne części procenta.
        public static bool TryToWeights(double[] percents, int[] counts, out int[] weights, out string error)
        {
            weights = new int[RarityCount];
            error = string.Empty;

            if (percents == null || counts == null || percents.Length != RarityCount || counts.Length != RarityCount)
            {
                error = "Podaj procenty i liczby nagród dla czterech rzadkości.";
                return false;
            }

            var basisPoints = new long[RarityCount];
            long sum = 0;
            for (int i = 0; i < RarityCount; i++)
            {
                double p = percents[i];
                if (double.IsNaN(p) || double.IsInfinity(p) || p < 0 || p > 100)
                {
                    error = "Procent musi być liczbą od 0 do 100.";
                    return false;
                }
                basisPoints[i] = (long)Math.Round(p * 100.0);
                sum += basisPoints[i];
                if (basisPoints[i] > 0 && counts[i] <= 0)
                {
                    error = "Ustawiono procent dla rzadkości, w której skrzynka nie ma żadnej nagrody.";
                    return false;
                }
            }

            if (sum != 10000)
            {
                error = "Procenty muszą się sumować do 100.";
                return false;
            }

            long lcm = 1;
            for (int i = 0; i < RarityCount; i++)
            {
                if (basisPoints[i] > 0)
                    lcm = Lcm(lcm, counts[i]);
            }

            var raw = new long[RarityCount];
            long common = 0;
            for (int i = 0; i < RarityCount; i++)
            {
                if (basisPoints[i] == 0)
                    continue;
                raw[i] = basisPoints[i] * (lcm / counts[i]);
                common = common == 0 ? raw[i] : Gcd(common, raw[i]);
            }

            for (int i = 0; i < RarityCount; i++)
            {
                long value = raw[i] == 0 ? 0 : raw[i] / common;
                if (value > int.MaxValue)
                {
                    error = "Za dużo nagród, żeby dokładnie odwzorować te procenty. Zmniejsz liczbę nagród albo zaokrągl procenty.";
                    return false;
                }
                weights[i] = (int)value;
            }
            return true;
        }

        private static long Gcd(long a, long b)
        {
            while (b != 0)
            {
                long t = a % b;
                a = b;
                b = t;
            }
            return a;
        }

        private static long Lcm(long a, long b)
        {
            return a / Gcd(a, b) * b;
        }
    }
}
