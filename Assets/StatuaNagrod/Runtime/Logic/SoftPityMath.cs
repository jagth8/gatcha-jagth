using System;
using System.Collections.Generic;

namespace StatuaNagrod
{
    // Miękka gwarancja: im więcej nietrafień z rzędu, tym większa szansa na nagrodę rzadką lub lepszą,
    // jeszcze zanim zadziała twarda gwarancja (próba numer N). Czysty C#, bez Unity.
    //
    // Reguła jest jedna i korzystają z niej silnik losowania, kalkulator, symulator i okno gracza:
    // - Podbicie zaczyna się po SoftStart nietrafieniach z rzędu. Każde kolejne nietrafienie dodaje SoftStep punktów procentowych
    //   do szansy na „rzadką lub lepszą” (podane w setnych procenta: 500 = 5 punktów).
    // - Szansa na rzadką lub lepszą = szansa z samej puli + kroki × krok, najwyżej 100 %.
    // - Wewnątrz grupy „rzadkie lub lepsze” oraz wewnątrz grupy „reszta” proporcje wag zostają takie jak w puli.
    // - W próbie twardo gwarantowanej (licznik doszedł do N-1) podbicie nie działa: tam rządzi gwarancja.
    // - Podbicie działa tylko przy włączonej gwarancji, bo tylko wtedy liczymy nietrafienia.
    public static class SoftPityMath
    {
        // 10000 = 100,00 %.
        public const int Scale = 10000;

        // Powyżej tej wartości (Scale × suma wag rzadkich × suma wag reszty) nie liczymy podbicia,
        // żeby wagi nie przekroczyły zakresu liczby long. Zwykłe pule są tysiące razy poniżej tego progu.
        private const double OverflowGuard = 4.0e18;

        // Zamienia punkty procentowe (np. 5,0) na setne procenta (500). Wartości spoza zakresu są przycinane, NaN daje 0.
        public static int ToBasisPoints(double percentagePoints)
        {
            if (double.IsNaN(percentagePoints))
                return 0;

            double clamped = Math.Max(0.0, Math.Min(100.0, percentagePoints));
            return (int)Math.Round(clamped * 100.0, MidpointRounding.AwayFromZero);
        }

        // Ile kroków podbicia ma gracz przy tylu nietrafieniach z rzędu (0 = brak podbicia).
        public static int Steps(GuaranteeRule rule, int misses)
        {
            if (!rule.SoftEnabled || misses < rule.SoftStart)
                return 0;

            long steps = (long)misses - rule.SoftStart + 1;
            return steps > int.MaxValue ? int.MaxValue : (int)steps;
        }

        // Czy następna próba jest podbita: miękka gwarancja działa, są kroki i to nie jest próba twardo gwarantowana.
        public static bool Applies(GuaranteeRule rule, int misses)
        {
            return rule.SoftEnabled && !rule.TriggersAfter(misses) && Steps(rule, misses) > 0;
        }

        // Szansa na rzadką lub lepszą (w setnych procenta) po tylu krokach, najwyżej Scale.
        public static int TargetBasisPoints(int baseBasisPoints, int steps, int stepBasisPoints)
        {
            long value = (long)baseBasisPoints + (long)Math.Max(0, steps) * Math.Max(0, stepBasisPoints);
            return value > Scale ? Scale : (int)value;
        }

        // Wagi wpisów w zwykłej próbie przy tylu nietrafieniach z rzędu. Numer w tablicy = numer wpisu w puli.
        // Bez podbicia są to zwykłe wagi (ujemne liczą się jak 0). Z podbiciem wagi „rzadkich lub lepszych” są pomnożone
        // przez jedną liczbę, a wagi reszty przez drugą, tak żeby szansa na całą grupę rzadkich wyszła dokładnie
        // base + kroki × krok. Wspólny dzielnik jest skracany, więc liczby zostają małe.
        public static long[] Weights(PullConfig config, int misses)
        {
            if (config == null)
                throw new ArgumentNullException("config");

            IReadOnlyList<PoolEntrySnapshot> entries = config.Entries;
            var weights = new long[entries.Count];
            for (int i = 0; i < weights.Length; i++)
                weights[i] = entries[i].Weight > 0 ? entries[i].Weight : 0;

            GuaranteeRule rule = config.Guarantee;
            if (!Applies(rule, misses))
                return weights;

            long rareTotal = 0;
            long restTotal = 0;
            for (int i = 0; i < weights.Length; i++)
            {
                if (rule.IsRareOrBetter(entries[i].Rarity))
                    rareTotal += weights[i];
                else
                    restTotal += weights[i];
            }

            // Nie ma czego podbijać (brak rzadkich albo same rzadkie) albo liczby byłyby zbyt duże.
            if (rareTotal <= 0 || restTotal <= 0)
                return weights;
            if ((double)Scale * rareTotal * restTotal > OverflowGuard)
                return weights;

            int baseBasisPoints = (int)Math.Round((double)rareTotal * Scale / (rareTotal + restTotal),
                MidpointRounding.AwayFromZero);
            int targetBasisPoints = TargetBasisPoints(baseBasisPoints, Steps(rule, misses), rule.SoftStepBasisPoints);
            if (targetBasisPoints <= baseBasisPoints)
                return weights;

            long rareFactor = targetBasisPoints * restTotal;
            long restFactor = (Scale - targetBasisPoints) * rareTotal;
            long divisor = Gcd(rareFactor, restFactor);
            rareFactor /= divisor;
            restFactor /= divisor;

            for (int i = 0; i < weights.Length; i++)
                weights[i] *= rule.IsRareOrBetter(entries[i].Rarity) ? rareFactor : restFactor;
            return weights;
        }

        // Szanse wpisów w procentach (suma 100) w zwykłej próbie przy tylu nietrafieniach z rzędu.
        // Gdy suma wag wynosi 0, wszystkie szanse to 0.
        public static double[] Percentages(PullConfig config, int misses)
        {
            long[] weights = Weights(config, misses);
            var result = new double[weights.Length];

            long total = 0;
            for (int i = 0; i < weights.Length; i++)
                total += weights[i];
            if (total <= 0)
                return result;

            for (int i = 0; i < weights.Length; i++)
                result[i] = weights[i] * 100.0 / total;
            return result;
        }

        // Szansa na rzadką lub lepszą nagrodę w zwykłej próbie przy tylu nietrafieniach z rzędu (procenty).
        public static double RareOrBetterPercent(PullConfig config, int misses)
        {
            double[] percentages = Percentages(config, misses);
            double sum = 0.0;
            for (int i = 0; i < percentages.Length; i++)
            {
                if (config.Guarantee.IsRareOrBetter(config.Entries[i].Rarity))
                    sum += percentages[i];
            }
            return sum;
        }

        // Losuje numer na liście wag (long). Tak samo jak PoolMath.Pick: waga/suma, wagi skracane wspólnym dzielnikiem,
        // dokładnie jedna liczba z generatora. Zwraca -1, gdy suma wag wynosi 0.
        public static int Pick(IReadOnlyList<long> weights, IRandomSource rng)
        {
            if (weights == null) throw new ArgumentNullException("weights");
            if (rng == null) throw new ArgumentNullException("rng");

            long divisor = 0;
            for (int i = 0; i < weights.Count; i++)
            {
                if (weights[i] > 0)
                    divisor = divisor == 0 ? weights[i] : Gcd(divisor, weights[i]);
            }
            if (divisor == 0)
                return -1;

            long total = 0;
            for (int i = 0; i < weights.Count; i++)
            {
                if (weights[i] > 0)
                    total += weights[i] / divisor;
            }

            long roll = rng.NextBelow(total);
            long cumulative = 0;
            for (int i = 0; i < weights.Count; i++)
            {
                if (weights[i] <= 0)
                    continue;

                cumulative += weights[i] / divisor;
                if (roll < cumulative)
                    return i;
            }
            return -1;
        }

        private static long Gcd(long a, long b)
        {
            while (b != 0)
            {
                long remainder = a % b;
                a = b;
                b = remainder;
            }
            return a;
        }
    }
}
