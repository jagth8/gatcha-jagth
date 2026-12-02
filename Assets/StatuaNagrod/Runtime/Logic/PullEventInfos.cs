using System.Collections.Generic;

namespace StatuaNagrod
{
    // Dane zdarzeń losowania. Dostajesz je w StatueEvents.OnPullStarted, OnRewardRevealed i OnPullFinished
    // (albo w RevealDirector, gdy używasz logiki bez Unity). Czysty C#.

    // Losowanie właśnie się odbyło: żetony pobrane, nagrody już w stanie gracza, wszystkie wyniki są znane.
    // Tu najbezpieczniej przepisać nagrody do własnego ekwipunku gry (zdarzenie leci zawsze, nawet gdy gracz zamknie okno).
    public sealed class PullStartedInfo
    {
        public PullStartedInfo(string statueId, string statueName, string seasonId, bool fromMaterials,
            IReadOnlyList<PullOutcome> outcomes, int tokensSpent, int guaranteesTriggered, bool fromSpecialItem = false)
        {
            StatueId = statueId ?? string.Empty;
            StatueName = statueName ?? string.Empty;
            SeasonId = seasonId ?? string.Empty;
            FromMaterials = fromMaterials;
            FromSpecialItem = fromSpecialItem;
            TokensSpent = tokensSpent;
            GuaranteesTriggered = guaranteesTriggered;

            var copy = new List<PullOutcome>();
            Rarity highest = Rarity.Common;
            if (outcomes != null)
            {
                foreach (PullOutcome outcome in outcomes)
                {
                    if (outcome == null)
                        continue;
                    copy.Add(outcome);
                    if ((int)outcome.Rarity > (int)highest)
                        highest = outcome.Rarity;
                }
            }
            Outcomes = copy;
            HighestRarity = highest;
        }

        public string StatueId { get; }
        public string StatueName { get; }
        public string SeasonId { get; }

        // true: nagrody nie pochodzą z losowania za żetony, tylko z materiałów z potworów albo z wymiany punktów banera
        // (w obu przypadkach TokensSpent = 0). false: z losowania za żetony.
        public bool FromMaterials { get; }

        // true: nagroda wypadła ze skrzynki otwartej przedmiotem specjalnym (np. złotym kluczem). Wtedy FromMaterials też jest true,
        // bo to losowanie bez żetonów; ten znacznik pozwala odróżnić skrzynkę od materiałów.
        public bool FromSpecialItem { get; }

        // Wszystkie wyniki w kolejności prób.
        public IReadOnlyList<PullOutcome> Outcomes { get; }

        public int PullCount
        {
            get { return Outcomes.Count; }
        }

        public int TokensSpent { get; }
        public int GuaranteesTriggered { get; }

        // Najlepsza rzadkość w serii (przydaje się do dźwięku lub błysku na starcie).
        public Rarity HighestRarity { get; }
    }

    // Jedna nagroda została „odsłonięta” (pokazana graczowi). Dla serii ×10 zdarzenie leci dziesięć razy, po kolei.
    public sealed class RewardRevealedInfo
    {
        public RewardRevealedInfo(string statueId, string seasonId, bool fromMaterials, RevealStep step, bool skipped)
        {
            StatueId = statueId ?? string.Empty;
            SeasonId = seasonId ?? string.Empty;
            FromMaterials = fromMaterials;
            Skipped = skipped;

            Index = step.Index;
            Total = step.Total;
            IsHighlight = step.IsHighlight;
            IsLast = step.IsLast;

            PullOutcome outcome = step.Outcome;
            RewardId = outcome.RewardId ?? string.Empty;
            RewardName = outcome.RewardName ?? string.Empty;
            Rarity = outcome.Rarity;
            Amount = outcome.Amount;
            Guaranteed = outcome.Guaranteed;
            SoftBoosted = outcome.SoftBoosted;
        }

        public string StatueId { get; }
        public string SeasonId { get; }
        public bool FromMaterials { get; }

        // Numer nagrody w serii liczony od 0 i ile ich jest razem.
        public int Index { get; }
        public int Total { get; }

        public string RewardId { get; }
        public string RewardName { get; }
        public Rarity Rarity { get; }
        public int Amount { get; }

        // Czy nagroda wypadła z gwarancji.
        public bool Guaranteed { get; }

        // Czy szansa na rzadką była podbita miękką gwarancją.
        public bool SoftBoosted { get; }

        // Czy nagroda ma dostać mocniejszą oprawę (rzadka lub z gwarancji).
        public bool IsHighlight { get; }

        public bool IsLast { get; }

        // true: nagroda została pokazana „na skróty” (gracz zamknął okno albo wylosował od razu kolejną serię),
        // więc nie rób dla niej długiej animacji.
        public bool Skipped { get; }
    }

    // Cała seria została odsłonięta (albo pominięta).
    public sealed class PullFinishedInfo
    {
        public PullFinishedInfo(string statueId, string seasonId, bool fromMaterials,
            IReadOnlyList<PullOutcome> outcomes, bool skipped)
        {
            StatueId = statueId ?? string.Empty;
            SeasonId = seasonId ?? string.Empty;
            FromMaterials = fromMaterials;
            Skipped = skipped;

            var copy = new List<PullOutcome>();
            if (outcomes != null)
            {
                foreach (PullOutcome outcome in outcomes)
                {
                    if (outcome != null)
                        copy.Add(outcome);
                }
            }
            Outcomes = copy;
            Summary = OutcomeSummary.Group(copy);
        }

        public string StatueId { get; }
        public string SeasonId { get; }
        public bool FromMaterials { get; }
        public IReadOnlyList<PullOutcome> Outcomes { get; }

        // Zsumowane nagrody serii (najrzadsze pierwsze), np. do ekranu podsumowania.
        public IReadOnlyList<RewardTally> Summary { get; }

        public bool Skipped { get; }

        public int PullCount
        {
            get { return Outcomes.Count; }
        }
    }
}
