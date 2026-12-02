using System;
using System.Collections.Generic;

namespace StatuaNagrod
{
    // Przelicza procent wpisany w oknie edytora na wagi gwarancji. Czysty C#, testowany bez Unity.
    //
    // Wagi gwarancji zapisujemy w setnych procenta: 10000 = 100,00 %. Dzięki temu wpisany procent (z dwoma miejscami
    // po przecinku) jest zapisany dokładnie, a suma zawsze wynosi 10000.
    public static class GuaranteeWeightMath
    {
        public const int Scale = 10000;

        // Zamienia wartość niezależnego suwaka (0–100) na wagę gwarancji w setnych procenta (0–10000).
        // Wartości spoza zakresu są przycinane, NaN liczy się jak 0.
        public static int ToWeight(double percent)
        {
            if (double.IsNaN(percent))
                return 0;

            double clamped = Math.Max(0.0, Math.Min(100.0, percent));
            return (int)Math.Round(clamped * 100.0, MidpointRounding.AwayFromZero);
        }

        // Ustawia szansę jednej nagrody (editedIndex) na newPercent. Pozostałe nagrody dzielą resztę do 100 %
        // w dotychczasowej proporcji. Jeśli wszystkie pozostałe mają 0, resztę dzielą po równo.
        //
        // currentWeights: aktualne wagi gwarancji nagród uprawnionych do gwarancji (dowolna skala, ujemne liczą się jak 0).
        // Zwraca nowe wagi w tej samej kolejności. Ich suma wynosi dokładnie Scale (przy jednej nagrodzie: Scale).
        public static int[] SetPercent(IReadOnlyList<int> currentWeights, int editedIndex, double newPercent)
        {
            if (currentWeights == null) throw new ArgumentNullException("currentWeights");
            if (editedIndex < 0 || editedIndex >= currentWeights.Count)
                throw new ArgumentOutOfRangeException("editedIndex");

            int count = currentWeights.Count;
            var result = new int[count];

            if (count == 1)
            {
                result[0] = Scale;
                return result;
            }

            double percent = double.IsNaN(newPercent) ? 0.0 : Math.Max(0.0, Math.Min(100.0, newPercent));
            int edited = (int)Math.Round(percent * 100.0, MidpointRounding.AwayFromZero);
            if (edited > Scale) edited = Scale;
            result[editedIndex] = edited;

            int remaining = Scale - edited;
            if (remaining == 0)
                return result;

            long othersTotal = 0;
            for (int i = 0; i < count; i++)
            {
                if (i != editedIndex && currentWeights[i] > 0)
                    othersTotal += currentWeights[i];
            }

            if (othersTotal <= 0)
            {
                SplitEqually(result, editedIndex, remaining);
                return result;
            }

            // Metoda największej reszty: każdy dostaje część całkowitą swojego udziału, a brakujące jednostki
            // trafiają do tych, którym została największa część ułamkowa (przy remisie wygrywa wcześniejszy wpis).
            var fractions = new double[count];
            int assigned = 0;
            for (int i = 0; i < count; i++)
            {
                if (i == editedIndex)
                    continue;

                long weight = currentWeights[i] > 0 ? currentWeights[i] : 0;
                double exact = (double)weight * remaining / othersTotal;
                int whole = (int)Math.Floor(exact);
                result[i] = whole;
                fractions[i] = exact - whole;
                assigned += whole;
            }

            int missing = remaining - assigned;
            while (missing > 0)
            {
                int best = -1;
                for (int i = 0; i < count; i++)
                {
                    if (i == editedIndex || currentWeights[i] <= 0)
                        continue;
                    if (best < 0 || fractions[i] > fractions[best])
                        best = i;
                }

                if (best < 0)
                    break;

                result[best]++;
                fractions[best] = -1.0;
                missing--;
            }

            // Zabezpieczenie na wypadek błędu zaokrąglenia: brakujące jednostki dostaje pierwsza nagroda inna niż edytowana.
            if (missing > 0)
            {
                for (int i = 0; i < count; i++)
                {
                    if (i != editedIndex)
                    {
                        result[i] += missing;
                        break;
                    }
                }
            }

            return result;
        }

        private static void SplitEqually(int[] result, int editedIndex, int remaining)
        {
            int others = result.Length - 1;
            int share = remaining / others;
            int extra = remaining % others;

            for (int i = 0; i < result.Length; i++)
            {
                if (i == editedIndex)
                    continue;

                result[i] = share;
                if (extra > 0)
                {
                    result[i]++;
                    extra--;
                }
            }
        }
    }
}
