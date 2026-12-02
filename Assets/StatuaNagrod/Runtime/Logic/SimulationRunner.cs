using System;
using System.Collections.Generic;

namespace StatuaNagrod
{
    // Wynik uruchomienia symulacji: albo raport, albo komunikat o błędzie (z listą problemów w puli).
    public sealed class SimulationResult
    {
        private SimulationResult()
        {
        }

        public bool Success { get; private set; }
        public string ErrorMessage { get; private set; }
        public IReadOnlyList<ValidationIssue> Issues { get; private set; }

        // Null, gdy symulacja się nie uruchomiła. Przerwana symulacja ma raport z polem Canceled = true.
        public SimulationReport Report { get; private set; }

        internal static SimulationResult Fail(string message, IReadOnlyList<ValidationIssue> issues)
        {
            return new SimulationResult
            {
                Success = false,
                ErrorMessage = message,
                Issues = issues ?? new ValidationIssue[0],
                Report = null
            };
        }

        internal static SimulationResult Ok(SimulationReport report, IReadOnlyList<ValidationIssue> issues)
        {
            return new SimulationResult
            {
                Success = true,
                ErrorMessage = string.Empty,
                Issues = issues ?? new ValidationIssue[0],
                Report = report
            };
        }
    }

    // Symulator losowania. Czysty C#, bez Unity.
    //
    // Używa dokładnie tego samego kodu co gra (PullEngine), ale na własnym, tymczasowym stanie gracza.
    // Nie dotyka żetonów ani ekwipunku prawdziwego gracza i niczego nie zapisuje.
    // Ten sam config + liczba prób + ziarno daje zawsze ten sam raport.
    public static class SimulationRunner
    {
        // Co tyle prób symulator zgłasza postęp i sprawdza, czy ktoś nie przerwał.
        public const int BatchSize = 1000;

        public const int MaxTrials = 10000000;

        // onProgress dostaje liczbę wykonanych prób (po każdej porcji, oprócz ostatniej).
        // Gdy zwróci false, symulacja kończy się wcześniej, a raport ma Canceled = true.
        public static SimulationResult Run(PullConfig config, int trials, int seed, Func<int, bool> onProgress = null)
        {
            if (config == null)
                throw new ArgumentNullException("config");

            if (trials < 1)
                return SimulationResult.Fail("Liczba prób musi wynosić co najmniej 1.", null);
            if (trials > MaxTrials)
                return SimulationResult.Fail("Liczba prób może wynosić najwyżej " + MaxTrials + ".", null);

            List<ValidationIssue> issues = PoolValidator.Validate(config);
            if (PoolValidator.HasErrors(issues))
                return SimulationResult.Fail(PoolValidator.JoinErrors(issues), issues);

            // Symulacja nie zna kosztu: ma za każdym razem dość żetonów. Koszt 1 chroni przed przepełnieniem liczby żetonów.
            var simConfig = new PullConfig(config.StatueId, config.StatueName, config.PoolName, config.SeasonId,
                1, config.MultiPullCount, config.Guarantee, config.Entries, null, null, config.LevelName, config.Banner);

            var state = new PlayerState();
            var rng = new SplitMix64Random(seed);

            int entryCount = config.Entries.Count;
            var hits = new long[entryCount];
            var guaranteedHits = new long[entryCount];
            long rareOrBetterHits = 0;
            long guarantees = 0;
            long softBoosted = 0;
            int done = 0;
            bool canceled = false;

            while (done < trials)
            {
                int batch = Math.Min(BatchSize, trials - done);
                state.tokens = batch;

                PullResult result = PullEngine.Pull(state, simConfig, batch, rng);
                if (!result.Success)
                    return SimulationResult.Fail(result.ErrorMessage, result.Issues);

                foreach (PullOutcome outcome in result.Outcomes)
                {
                    int index = outcome.EntryIndex;
                    if (index >= 0 && index < entryCount)
                    {
                        hits[index]++;
                        if (outcome.Guaranteed)
                            guaranteedHits[index]++;
                    }

                    if (outcome.Guaranteed)
                        guarantees++;
                    if (outcome.SoftBoosted)
                        softBoosted++;
                    if (config.Guarantee.IsRareOrBetter(outcome.Rarity))
                        rareOrBetterHits++;
                }

                done += batch;

                if (done < trials && onProgress != null && !onProgress(done))
                {
                    canceled = true;
                    break;
                }
            }

            double[] normal = PoolChances.ForNormalPull(config);
            double[] guaranteed = PoolChances.ForGuaranteedPull(config);
            double normalRareOrBetter = 0.0;
            var rows = new List<SimulationRow>(entryCount);
            for (int i = 0; i < entryCount; i++)
            {
                PoolEntrySnapshot entry = config.Entries[i];
                rows.Add(new SimulationRow(i, entry.RewardId, entry.RewardName, entry.Rarity, entry.Amount, entry.Weight,
                    normal[i], guaranteed[i], hits[i], guaranteedHits[i], done));
                if (config.Guarantee.IsRareOrBetter(entry.Rarity))
                    normalRareOrBetter += normal[i];
            }

            var report = new SimulationReport(config, trials, done, seed, canceled, rows,
                rareOrBetterHits, normalRareOrBetter, guarantees, softBoosted);
            return SimulationResult.Ok(report, issues);
        }
    }
}
