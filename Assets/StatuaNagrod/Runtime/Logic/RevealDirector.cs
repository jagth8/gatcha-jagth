using System;

namespace StatuaNagrod
{
    // Prowadzi oprawę losowania: po udanym losowaniu zgłasza PullStarted, potem po kolei RewardRevealed dla każdej nagrody
    // (w tempie z RevealTimings), a na końcu PullFinished. Czysty C#: czas podajesz sam przez Tick(deltaSeconds),
    // więc działa tak samo w oknie gracza i w testach.
    //
    // Gwarancje:
    // - Każda nagroda z udanego losowania dostaje dokładnie jedno zdarzenie RewardRevealed, w kolejności prób.
    // - Rozpoczęcie nowego losowania albo Flush() odsłania od razu wszystko, co jeszcze czeka (Skipped = true),
    //   więc żadna nagroda nie ginie, gdy gracz zamknie okno w trakcie animacji.
    // - Błąd w cudzym obsługiwaczu zdarzenia nie przerywa oprawy ani nie psuje innych obsługiwaczy:
    //   trafia do ErrorHandler (okno zapisuje go w Console).
    public sealed class RevealDirector
    {
        private sealed class Run
        {
            public string StatueId;
            public string SeasonId;
            public bool FromMaterials;
            public System.Collections.Generic.IReadOnlyList<PullOutcome> Outcomes;
            public RevealSequencer Sequencer;
        }

        private Run current;

        public event Action<PullStartedInfo> PullStarted;
        public event Action<RewardRevealedInfo> RewardRevealed;
        public event Action<PullFinishedInfo> PullFinished;

        // Tempo oprawy. null liczy się jak RevealTimings.Default.
        public RevealTimings Timings { get; set; }

        // Dostaje wyjątki zgłoszone przez obsługiwaczy zdarzeń. null = wyjątki są po cichu pomijane.
        public Action<Exception> ErrorHandler { get; set; }

        // Czy trwa odsłanianie serii.
        public bool IsRunning
        {
            get { return current != null; }
        }

        // Ile nagród bieżącej serii już odsłonięto i ile ich jest razem (0 i 0, gdy nic nie trwa).
        public int Revealed
        {
            get { return current != null ? current.Sequencer.Revealed : 0; }
        }

        public int Total
        {
            get { return current != null ? current.Sequencer.Total : 0; }
        }

        // Rozpoczyna oprawę udanego losowania. Nieudane (Success = false) i puste wyniki są pomijane bez zdarzeń.
        // Jeśli poprzednia seria jeszcze trwa, najpierw zostaje dokończona od razu.
        public void Begin(string statueId, string statueName, string seasonId, bool fromMaterials, SessionPullResult result,
            bool fromSpecialItem = false)
        {
            if (result == null || !result.Success || result.Outcomes == null || result.Outcomes.Count == 0)
                return;

            Flush();

            var run = new Run
            {
                StatueId = statueId ?? string.Empty,
                SeasonId = seasonId ?? string.Empty,
                FromMaterials = fromMaterials,
                Outcomes = result.Outcomes,
                Sequencer = new RevealSequencer(RevealPlanner.Plan(result.Outcomes, Timings))
            };
            current = run;

            Raise(PullStarted, new PullStartedInfo(run.StatueId, statueName, run.SeasonId, fromMaterials,
                result.Outcomes, result.TokensSpent, result.GuaranteesTriggered, fromSpecialItem));

            // Przy zerowym tempie wszystko odsłania się od razu.
            Tick(0);
        }

        // Przesuwa czas o deltaSeconds (np. Time.unscaledDeltaTime) i odsłania nagrody, których pora nadeszła.
        public void Tick(double deltaSeconds)
        {
            Run run = current;
            if (run == null)
                return;

            System.Collections.Generic.List<RevealStep> due = run.Sequencer.Advance(deltaSeconds);
            bool finished = run.Sequencer.IsFinished;
            if (finished && ReferenceEquals(current, run))
                current = null;

            RevealSteps(run, due, false);
            if (finished)
                Raise(PullFinished, new PullFinishedInfo(run.StatueId, run.SeasonId, run.FromMaterials, run.Outcomes, false));
        }

        // Odsłania od razu wszystko, co jeszcze czeka, i kończy serię. Gdy nic nie trwa, nic nie robi.
        public void Flush()
        {
            Run run = current;
            if (run == null)
                return;

            System.Collections.Generic.List<RevealStep> rest = run.Sequencer.Complete();
            current = null;

            RevealSteps(run, rest, true);
            Raise(PullFinished, new PullFinishedInfo(run.StatueId, run.SeasonId, run.FromMaterials, run.Outcomes, true));
        }

        private void RevealSteps(Run run, System.Collections.Generic.List<RevealStep> steps, bool skipped)
        {
            foreach (RevealStep step in steps)
                Raise(RewardRevealed, new RewardRevealedInfo(run.StatueId, run.SeasonId, run.FromMaterials, step, skipped));
        }

        // Wywołuje obsługiwaczy po kolei; wyjątek jednego nie blokuje pozostałych.
        private void Raise<T>(Action<T> handler, T argument)
        {
            if (handler == null)
                return;

            foreach (Delegate item in handler.GetInvocationList())
            {
                try
                {
                    ((Action<T>)item)(argument);
                }
                catch (Exception ex)
                {
                    Report(ex);
                }
            }
        }

        private void Report(Exception ex)
        {
            Action<Exception> report = ErrorHandler;
            if (report == null)
                return;

            try
            {
                report(ex);
            }
            catch (Exception)
            {
                // Błąd w samym zgłaszaniu błędu pomijamy: oprawa ma działać dalej.
            }
        }
    }
}
