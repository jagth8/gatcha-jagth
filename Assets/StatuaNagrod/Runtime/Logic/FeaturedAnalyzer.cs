using System;
using System.Collections.Generic;

namespace StatuaNagrod
{
    // Wynik analizy „ile losowań do wyróżnionej nagrody”.
    public sealed class FeaturedDistribution
    {
        private readonly long[] cumulative;   // cumulative[n] = w ilu próbach wyróżniona wypadła najpóźniej w losowaniu n

        private FeaturedDistribution(bool success, string message, int trials, int maxPulls, long[] cumulative,
            double mean)
        {
            Success = success;
            Message = message ?? string.Empty;
            Trials = trials;
            MaxPulls = maxPulls;
            this.cumulative = cumulative ?? new long[1];
            Mean = mean;
        }

        public bool Success { get; }
        public string Message { get; }

        // Ile razy powtórzyliśmy „losuj aż do wyróżnionej”.
        public int Trials { get; }

        // Po tylu losowaniach przerywamy jedną próbę (wyróżniona nie wypadła).
        public int MaxPulls { get; }

        // Średnia liczba losowań do wyróżnionej (tylko z prób, w których wypadła).
        public double Mean { get; }

        // Ile prób nie doczekało się wyróżnionej w MaxPulls losowaniach.
        public int NotReached
        {
            get { return Trials - (int)cumulative[cumulative.Length - 1]; }
        }

        // Jaki procent prób dostał wyróżnioną najpóźniej w losowaniu numer pulls (0-100).
        public double PercentWithin(int pulls)
        {
            if (!Success || Trials <= 0 || pulls < 1)
                return 0.0;

            int index = Math.Min(pulls, cumulative.Length - 1);
            return cumulative[index] * 100.0 / Trials;
        }

        // Najmniejsza liczba losowań, po której co najmniej tyle procent prób ma wyróżnioną. -1, gdy nawet w MaxPulls za mało.
        public int PullsForPercent(double percent)
        {
            if (!Success || Trials <= 0)
                return -1;

            double needed = Trials * Math.Max(0.0, Math.Min(100.0, percent)) / 100.0;
            for (int n = 1; n < cumulative.Length; n++)
            {
                if (cumulative[n] >= needed && cumulative[n] > 0)
                    return n;
            }
            return -1;
        }

        internal static FeaturedDistribution Fail(string message)
        {
            return new FeaturedDistribution(false, message, 0, 0, null, 0.0);
        }

        internal static FeaturedDistribution Ok(int trials, int maxPulls, long[] cumulative, double mean)
        {
            return new FeaturedDistribution(true, string.Empty, trials, maxPulls, cumulative, mean);
        }
    }

    // Liczy, ile losowań trzeba średnio i w 50/90/99 % przypadków, żeby dostać wyróżnioną nagrodę banera.
    // Losuje tym samym PullEngine co gra (z gwarancją, miękką gwarancją i 50/50), więc wynik zawiera wszystkie mechaniki.
    // To samo ziarno daje ten sam wynik. Czysty C#, bez Unity.
    public static class FeaturedAnalyzer
    {
        public const int MaxTrials = 200000;
        public const int MaxMaxPulls = 100000;
        public const int DefaultMaxPulls = 1000;

        // Prawda, gdy każdy wpis puli z wagą większą od 0 jest wyróżniony, czyli każde losowanie od razu trafia w wyróżnioną.
        // Wtedy analiza niczego ciekawego nie pokaże (zawsze 1 losowanie).
        public static bool IsTrivial(PullConfig config)
        {
            if (config == null) throw new ArgumentNullException("config");
            if (config.Banner == null)
                return false;

            bool any = false;
            foreach (PoolEntrySnapshot entry in config.Entries)
            {
                if (entry.Weight <= 0)
                    continue;
                if (!config.Banner.IsFeatured(entry.RewardId))
                    return false;
                any = true;
            }
            return any;
        }

        public static FeaturedDistribution Analyze(PullConfig config, int trials, int seed, int maxPulls = DefaultMaxPulls)
        {
            if (config == null) throw new ArgumentNullException("config");

            if (config.Banner == null)
                return FeaturedDistribution.Fail("Ta statua nie ma aktywnego banera.");
            if (trials < 1 || trials > MaxTrials)
                return FeaturedDistribution.Fail("Liczba prób musi mieścić się w zakresie 1-" + MaxTrials + ".");
            if (maxPulls < 1 || maxPulls > MaxMaxPulls)
                return FeaturedDistribution.Fail("Limit losowań musi mieścić się w zakresie 1-" + MaxMaxPulls + ".");

            List<ValidationIssue> issues = PoolValidator.Validate(config);
            if (PoolValidator.HasErrors(issues))
                return FeaturedDistribution.Fail(PoolValidator.JoinErrors(issues));

            bool hasFeatured = false;
            foreach (PoolEntrySnapshot entry in config.Entries)
            {
                if (entry.Weight > 0 && config.Banner.IsFeatured(entry.RewardId))
                {
                    hasFeatured = true;
                    break;
                }
            }
            if (!hasFeatured)
                return FeaturedDistribution.Fail("Żadna wyróżniona nagroda nie ma w puli wagi większej od 0, więc nigdy nie wypadnie.");

            // Koszt 1 i duże saldo: analiza nie zależy od ceny losowania.
            var simConfig = new PullConfig(config.StatueId, config.StatueName, config.PoolName, config.SeasonId,
                1, config.MultiPullCount, config.Guarantee, config.Entries, null, null, config.LevelName, config.Banner);

            var rng = new SplitMix64Random(seed);
            var reachedAt = new long[maxPulls + 1];
            double sum = 0.0;
            int reached = 0;

            for (int trial = 0; trial < trials; trial++)
            {
                var state = new PlayerState { tokens = maxPulls };
                for (int pull = 1; pull <= maxPulls; pull++)
                {
                    PullResult result = PullEngine.Pull(state, simConfig, 1, rng);
                    if (!result.Success)
                        return FeaturedDistribution.Fail(result.ErrorMessage);

                    if (result.Outcomes[0].Featured)
                    {
                        reachedAt[pull]++;
                        sum += pull;
                        reached++;
                        break;
                    }
                }
            }

            var cumulative = new long[maxPulls + 1];
            long running = 0;
            for (int n = 1; n <= maxPulls; n++)
            {
                running += reachedAt[n];
                cumulative[n] = running;
            }

            return FeaturedDistribution.Ok(trials, maxPulls, cumulative, reached > 0 ? sum / reached : 0.0);
        }
    }
}
