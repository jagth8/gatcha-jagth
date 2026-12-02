using System.Collections.Generic;

namespace StatuaNagrod
{
    // JEDNA reguła liczenia szans. Korzysta z niej gra, okno edytora i symulator.
    // Szansa wpisu = jego waga / suma wag. Wagi 7, 2, 1 działają więc tak samo jak 70, 20, 10.
    public static class PoolMath
    {
        // Suma wag. Wagi ujemne są traktowane jak 0.
        public static long TotalWeight(IReadOnlyList<int> weights)
        {
            long total = 0;
            for (int i = 0; i < weights.Count; i++)
            {
                if (weights[i] > 0)
                    total += weights[i];
            }
            return total;
        }

        // Szanse w procentach (suma 100). Gdy suma wag wynosi 0, wszystkie szanse to 0.
        public static double[] Percentages(IReadOnlyList<int> weights)
        {
            var result = new double[weights.Count];
            long total = TotalWeight(weights);
            if (total <= 0)
                return result;

            for (int i = 0; i < weights.Count; i++)
            {
                if (weights[i] > 0)
                    result[i] = weights[i] * 100.0 / total;
            }
            return result;
        }

        // Dzieli wszystkie wagi przez ich największy wspólny dzielnik (70, 20, 10 daje 7, 2, 1).
        // Dzięki temu te same szanse zapisane innymi liczbami dają te same wyniki przy tym samym ziarnie.
        public static int[] Reduce(IReadOnlyList<int> weights)
        {
            var result = new int[weights.Count];
            int gcd = 0;

            for (int i = 0; i < weights.Count; i++)
            {
                int weight = weights[i] > 0 ? weights[i] : 0;
                result[i] = weight;
                if (weight > 0)
                    gcd = gcd == 0 ? weight : Gcd(gcd, weight);
            }

            if (gcd > 1)
            {
                for (int i = 0; i < result.Length; i++)
                    result[i] /= gcd;
            }
            return result;
        }

        // Zamienia rzut (liczbę od 0 do suma wag - 1) na numer wpisu. Zwraca -1, gdy rzut jest poza zakresem.
        public static int PickIndex(IReadOnlyList<int> weights, long roll)
        {
            if (roll < 0)
                return -1;

            long cumulative = 0;
            for (int i = 0; i < weights.Count; i++)
            {
                if (weights[i] <= 0)
                    continue;

                cumulative += weights[i];
                if (roll < cumulative)
                    return i;
            }
            return -1;
        }

        // Losuje numer wpisu według wag. Zwraca -1, gdy suma wag wynosi 0.
        public static int Pick(IReadOnlyList<int> weights, IRandomSource rng)
        {
            int[] reduced = Reduce(weights);
            long total = TotalWeight(reduced);
            if (total <= 0)
                return -1;

            return PickIndex(reduced, rng.NextBelow(total));
        }

        private static int Gcd(int a, int b)
        {
            while (b != 0)
            {
                int remainder = a % b;
                a = b;
                b = remainder;
            }
            return a;
        }
    }
}
