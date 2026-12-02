using System;
using System.Collections.Generic;

namespace StatuaNagrod
{
    // Wynik kalkulatora „ile prób do nagrody”. Tylko dane do odczytu.
    public sealed class PullCalculation
    {
        private readonly double[] cumulative;

        internal PullCalculation(bool success, string errorMessage, double normalChance, double guaranteedChance,
            double expectedPulls, bool truncated, double[] cumulative)
        {
            Success = success;
            ErrorMessage = errorMessage ?? string.Empty;
            NormalChance = normalChance;
            GuaranteedChance = guaranteedChance;
            ExpectedPulls = expectedPulls;
            Truncated = truncated;
            this.cumulative = cumulative ?? new double[0];
        }

        public bool Success { get; }

        public string ErrorMessage { get; }

        // Szansa trafienia celu w jednej zwykłej próbie (0-1).
        public double NormalChance { get; }

        // Szansa trafienia celu w próbie gwarantowanej (0-1). 0, gdy gwarancja jest wyłączona.
        public double GuaranteedChance { get; }

        // Średnia liczba prób do pierwszego trafienia. PositiveInfinity, gdy cel nie może wypaść.
        public double ExpectedPulls { get; }

        // True, gdy obliczenia przerwano przed wyczerpaniem szans (bardzo mała szansa); wtedy wynik jest przybliżony.
        public bool Truncated { get; }

        // Ile prób policzono (długość krzywej).
        public int Horizon
        {
            get { return cumulative.Length; }
        }

        public bool Reachable
        {
            get { return Success && (NormalChance > 0.0 || GuaranteedChance > 0.0); }
        }

        // Szansa, że w danej liczbie prób cel wypadnie co najmniej raz (0-1).
        // Poza policzonym zakresem zwraca ostatnią policzoną wartość.
        public double ChanceWithin(int pulls)
        {
            if (pulls <= 0 || cumulative.Length == 0)
                return 0.0;

            int index = Math.Min(pulls, cumulative.Length) - 1;
            return cumulative[index];
        }

        // Szansa, że pierwsze trafienie nastąpi dokładnie w próbie nr pulls (do wykresu rozkładu).
        public double FirstHitAt(int pulls)
        {
            if (pulls < 1 || pulls > cumulative.Length)
                return 0.0;

            double previous = pulls == 1 ? 0.0 : cumulative[pulls - 2];
            return Math.Max(0.0, cumulative[pulls - 1] - previous);
        }

        // Najmniejsza liczba prób, po której szansa trafienia wynosi co najmniej probability (0-1).
        // -1, gdy w policzonym zakresie nie da się jej osiągnąć.
        public int PullsForChance(double probability)
        {
            if (probability <= 0.0)
                return 0;

            int low = 0;
            int high = cumulative.Length - 1;
            if (high < 0 || cumulative[high] < probability)
                return -1;

            while (low < high)
            {
                int middle = (low + high) / 2;
                if (cumulative[middle] >= probability)
                    high = middle;
                else
                    low = middle + 1;
            }
            return low + 1;
        }
    }

    // Liczy, ile prób potrzeba do trafienia wybranej nagrody (albo jednej z kilku), z uwzględnieniem gwarancji.
    // To ten sam model co w PullEngine: licznik nietrafień rośnie po każdej próbie bez rzadkiej nagrody,
    // a próba gwarantowana losuje tylko wśród nagród uprawnionych. Czysta logika, bez Unity.
    public static class PullCalculator
    {
        public const int MaxHorizon = 200000;

        private const double StopSurvival = 1e-9;
        private const long WorkBudget = 30000000L;

        // targets: numery wpisów puli (config.Entries), których trafienie nas interesuje.
        // startMisses: obecny licznik nietrafień gracza (0 = świeży start).
        public static PullCalculation Calculate(PullConfig config, IReadOnlyList<int> targets, int startMisses = 0)
        {
            if (config == null)
                throw new ArgumentNullException("config");

            int count = config.Entries.Count;
            if (count == 0)
                return Fail("Pula nie ma wpisów.");

            var isTarget = new bool[count];
            int targetCount = 0;
            if (targets != null)
            {
                foreach (int index in targets)
                {
                    if (index >= 0 && index < count && !isTarget[index])
                    {
                        isTarget[index] = true;
                        targetCount++;
                    }
                }
            }

            if (targetCount == 0)
                return Fail("Wybierz nagrodę, którą chcesz trafić.");

            double[] normal = PoolChances.ForNormalPull(config);
            double[] guaranteed = PoolChances.ForGuaranteedPull(config);
            GuaranteeRule rule = config.Guarantee;

            double normalTotal = 0.0;
            for (int i = 0; i < count; i++)
                normalTotal += normal[i];
            if (normalTotal <= 0.0)
                return Fail("Suma wag puli wynosi 0, więc nic nie może wypaść.");

            double guaranteedTotal = 0.0;
            for (int i = 0; i < count; i++)
                guaranteedTotal += guaranteed[i];
            if (rule.Enabled && guaranteedTotal <= 0.0)
                return Fail("Gwarancja jest włączona, ale żadna nagroda nie jest do niej uprawniona.");

            double hitNormal;
            double rareOtherNormal;
            double missNormal;
            StateChances(config, isTarget, normal, out hitNormal, out rareOtherNormal, out missNormal);

            double hitGuaranteed = 0.0;
            if (rule.Enabled)
            {
                for (int i = 0; i < count; i++)
                {
                    if (isTarget[i])
                        hitGuaranteed += guaranteed[i] / 100.0;
                }
            }
            hitGuaranteed = Clamp01(hitGuaranteed);

            bool enabled = rule.Enabled;
            int states = enabled ? Math.Max(1, rule.Threshold) : 1;
            int start = enabled ? Math.Max(0, Math.Min(startMisses, states - 1)) : 0;
            int limit = (int)Math.Min((long)MaxHorizon, Math.Max(1000L, WorkBudget / states));

            if (hitNormal <= 0.0 && hitGuaranteed <= 0.0)
                return new PullCalculation(true, string.Empty, 0.0, 0.0, double.PositiveInfinity, false, new double[0]);

            // Szanse w zwykłej próbie dla każdego stanu licznika. Bez miękkiej gwarancji wszystkie stany są takie same;
            // z nią w stanach od SoftStart wzwyż szansa na rzadką nagrodę rośnie (SoftPityMath, ta sama reguła co w silniku).
            var hitByState = new double[states];
            var rareOtherByState = new double[states];
            var missByState = new double[states];
            for (int m = 0; m < states; m++)
            {
                if (enabled && SoftPityMath.Applies(rule, m))
                {
                    StateChances(config, isTarget, SoftPityMath.Percentages(config, m),
                        out hitByState[m], out rareOtherByState[m], out missByState[m]);
                }
                else
                {
                    hitByState[m] = hitNormal;
                    rareOtherByState[m] = rareOtherNormal;
                    missByState[m] = missNormal;
                }
            }

            var current = new double[states];
            var next = new double[states];
            current[start] = 1.0;

            var curve = new List<double>();
            double expected = 1.0; // składnik n = 0: przed pierwszą próbą cel jeszcze nie wypadł
            double survival = 1.0;

            for (int pull = 1; pull <= limit; pull++)
            {
                Array.Clear(next, 0, states);

                for (int m = 0; m < states; m++)
                {
                    double mass = current[m];
                    if (mass <= 0.0)
                        continue;

                    if (enabled && m == states - 1)
                    {
                        next[0] += mass * (1.0 - hitGuaranteed);
                    }
                    else
                    {
                        next[0] += mass * rareOtherByState[m];
                        int following = enabled ? m + 1 : 0;
                        next[following] += mass * missByState[m];
                    }
                }

                survival = 0.0;
                for (int m = 0; m < states; m++)
                    survival += next[m];
                survival = Clamp01(survival);

                curve.Add(1.0 - survival);
                expected += survival;

                double[] swap = current;
                current = next;
                next = swap;

                if (survival < StopSurvival)
                    break;
            }

            bool truncated = survival >= StopSurvival;
            if (truncated)
            {
                // Ogon rozkładu szacujemy jak szereg geometryczny. Współczynnik liczymy z okna o długości cyklu gwarancji,
                // bo szansa na trafienie potrafi rosnąć skokami co N prób.
                int window = Math.Min(states, curve.Count - 1);
                double earlier = window >= 1 ? 1.0 - curve[curve.Count - 1 - window] : 1.0;
                double perStep = earlier > 0.0 && window >= 1 ? Math.Pow(survival / earlier, 1.0 / window) : 1.0;
                expected = perStep < 1.0
                    ? expected + survival * perStep / (1.0 - perStep)
                    : double.PositiveInfinity;
            }

            return new PullCalculation(true, string.Empty, hitNormal, hitGuaranteed, expected, truncated, curve.ToArray());
        }

        // Z szans wpisów (procenty) liczy: szansę trafienia celu, szansę na inną rzadką nagrodę (resetuje licznik,
        // ale nie kończy liczenia) i szansę na nietrafienie. Dwa ostatnie dotyczą tylko włączonej gwarancji.
        private static void StateChances(PullConfig config, bool[] isTarget, double[] percentages,
            out double hit, out double rareOther, out double miss)
        {
            GuaranteeRule rule = config.Guarantee;
            hit = 0.0;
            rareOther = 0.0;
            for (int i = 0; i < isTarget.Length; i++)
            {
                if (isTarget[i])
                    hit += percentages[i] / 100.0;
                else if (rule.Enabled && rule.IsRareOrBetter(config.Entries[i].Rarity))
                    rareOther += percentages[i] / 100.0;
            }

            hit = Clamp01(hit);
            miss = Math.Max(0.0, 1.0 - hit - rareOther);
        }

        private static PullCalculation Fail(string message)
        {
            return new PullCalculation(false, message, 0.0, 0.0, double.PositiveInfinity, false, null);
        }

        private static double Clamp01(double value)
        {
            if (value < 0.0)
                return 0.0;
            return value > 1.0 ? 1.0 : value;
        }
    }
}
