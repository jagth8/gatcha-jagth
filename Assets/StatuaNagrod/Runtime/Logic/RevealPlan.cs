using System;
using System.Collections.Generic;

namespace StatuaNagrod
{
    // Tempo odsłaniania nagród po losowaniu (oprawa). Wszystkie czasy w sekundach.
    // Losowanie i zapis dzieją się od razu; to tylko rozkłada pokazywanie wyników w czasie.
    // Czysty C#, bez Unity.
    public sealed class RevealTimings
    {
        // Wszystko od razu, bez czekania (zdarzenia lecą w jednej klatce).
        public static readonly RevealTimings Instant = new RevealTimings(0, 0, 0, 0, Rarity.Rare);

        // Ustawienia domyślne: 0,2 s na pierwszą nagrodę, 0,12 s między kolejnymi, 0,35 s przerwy po rzadkiej, całość do 2,5 s.
        public static RevealTimings Default
        {
            get { return new RevealTimings(0.2, 0.12, 0.35, 2.5, Rarity.Rare); }
        }

        // Liczby ujemne i nieskończone liczą się jak 0. maxTotalSeconds = 0 oznacza „bez limitu czasu całości”.
        public RevealTimings(double firstDelaySeconds, double intervalSeconds, double highlightPauseSeconds,
            double maxTotalSeconds, Rarity highlightFromRarity)
        {
            FirstDelaySeconds = Clean(firstDelaySeconds);
            IntervalSeconds = Clean(intervalSeconds);
            HighlightPauseSeconds = Clean(highlightPauseSeconds);
            MaxTotalSeconds = Clean(maxTotalSeconds);
            HighlightFromRarity = highlightFromRarity;
        }

        // Czas od początku losowania do pierwszej nagrody.
        public double FirstDelaySeconds { get; }

        // Odstęp między kolejnymi nagrodami.
        public double IntervalSeconds { get; }

        // Dodatkowa przerwa po nagrodzie wyróżnionej (rzadkiej albo z gwarancji), żeby miała chwilę dla siebie.
        public double HighlightPauseSeconds { get; }

        // Najdłuższy czas całej serii. Dłuższy plan jest proporcjonalnie skracany. 0 = bez limitu.
        public double MaxTotalSeconds { get; }

        // Od jakiej rzadkości nagroda jest wyróżniona. Nagroda z gwarancji jest wyróżniona zawsze.
        public Rarity HighlightFromRarity { get; }

        public bool IsInstant
        {
            get { return FirstDelaySeconds == 0 && IntervalSeconds == 0 && HighlightPauseSeconds == 0; }
        }

        private static double Clean(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value < 0)
                return 0;
            return value;
        }
    }

    // Jeden krok odsłaniania: która nagroda i w jakim momencie.
    public sealed class RevealStep
    {
        public RevealStep(int index, int total, PullOutcome outcome, double timeSeconds, bool isHighlight)
        {
            if (outcome == null)
                throw new ArgumentNullException("outcome");

            Index = index;
            Total = total;
            Outcome = outcome;
            TimeSeconds = timeSeconds;
            IsHighlight = isHighlight;
        }

        // Numer kroku liczony od 0.
        public int Index { get; }
        public int Total { get; }
        public PullOutcome Outcome { get; }

        // Moment odsłonięcia, liczony od początku losowania.
        public double TimeSeconds { get; }

        // Czy nagroda ma dostać mocniejszą oprawę (rzadka albo z gwarancji).
        public bool IsHighlight { get; }

        public bool IsLast
        {
            get { return Index == Total - 1; }
        }
    }

    // Układa wyniki losowania w plan odsłaniania. Kolejność jest taka sama jak kolejność prób.
    public static class RevealPlanner
    {
        public static bool IsHighlight(PullOutcome outcome, RevealTimings timings)
        {
            if (outcome == null)
                return false;
            return outcome.Guaranteed || (int)outcome.Rarity >= (int)timings.HighlightFromRarity;
        }

        // Pusta lista wyników daje pusty plan. Puste wpisy są pomijane. timings = null liczy się jak RevealTimings.Default.
        public static List<RevealStep> Plan(IReadOnlyList<PullOutcome> outcomes, RevealTimings timings)
        {
            var steps = new List<RevealStep>();
            if (outcomes == null)
                return steps;

            RevealTimings used = timings ?? RevealTimings.Default;

            var valid = new List<PullOutcome>(outcomes.Count);
            foreach (PullOutcome outcome in outcomes)
            {
                if (outcome != null)
                    valid.Add(outcome);
            }
            if (valid.Count == 0)
                return steps;

            int count = valid.Count;
            var times = new double[count];
            var highlights = new bool[count];

            double time = used.FirstDelaySeconds;
            for (int i = 0; i < count; i++)
            {
                highlights[i] = IsHighlight(valid[i], used);
                times[i] = time;
                time += used.IntervalSeconds + (highlights[i] ? used.HighlightPauseSeconds : 0);
            }

            // Za długi plan skracamy proporcjonalnie, żeby seria ×10 nie trwała w nieskończoność.
            double last = times[count - 1];
            if (used.MaxTotalSeconds > 0 && last > used.MaxTotalSeconds)
            {
                double scale = used.MaxTotalSeconds / last;
                for (int i = 0; i < count; i++)
                    times[i] *= scale;
            }

            for (int i = 0; i < count; i++)
                steps.Add(new RevealStep(i, count, valid[i], times[i], highlights[i]));
            return steps;
        }
    }

    // Odlicza czas i wydaje kroki, które są już „na czasie”. Każdy krok wychodzi dokładnie raz.
    public sealed class RevealSequencer
    {
        private readonly IReadOnlyList<RevealStep> steps;
        private int next;
        private double elapsed;

        public RevealSequencer(IReadOnlyList<RevealStep> steps)
        {
            this.steps = steps ?? new RevealStep[0];
        }

        public int Total
        {
            get { return steps.Count; }
        }

        // Ile kroków już wydano.
        public int Revealed
        {
            get { return next; }
        }

        public bool IsFinished
        {
            get { return next >= steps.Count; }
        }

        public double ElapsedSeconds
        {
            get { return elapsed; }
        }

        // Dodaje upływający czas i zwraca kroki, których pora nadeszła (w kolejności). Ujemny czas i NaN są ignorowane.
        public List<RevealStep> Advance(double deltaSeconds)
        {
            var due = new List<RevealStep>();
            if (IsFinished)
                return due;

            if (deltaSeconds > 0)
                elapsed += deltaSeconds;

            while (next < steps.Count && steps[next].TimeSeconds <= elapsed)
            {
                due.Add(steps[next]);
                next++;
            }
            return due;
        }

        // Wydaje od razu wszystkie pozostałe kroki (pominięcie oprawy).
        public List<RevealStep> Complete()
        {
            var rest = new List<RevealStep>();
            while (next < steps.Count)
            {
                rest.Add(steps[next]);
                next++;
            }
            return rest;
        }
    }
}
