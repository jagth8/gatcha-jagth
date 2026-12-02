using System;
using System.Collections.Generic;

namespace StatuaNagrod
{
    public enum PullStatus
    {
        // Wylosowano i zapisano.
        Ok = 0,

        // Powtórzone kliknięcie w czasie odczekania. Nic się nie stało; okno nie powinno pokazywać błędu.
        Busy = 1,

        InvalidRequest = 2,
        InvalidPool = 3,
        NotEnoughTokens = 4,

        // Losowanie się udało, ale zapis nie. Stan gracza został przywrócony.
        SaveFailed = 5,

        // Gracz nie ma w kieszeni któregoś z włożonych materiałów.
        NotEnoughMaterials = 6,

        // Za mało punktów banera na wymianę.
        NotEnoughPoints = 7,

        // Gracz nie ma przedmiotu specjalnego (np. złotego klucza).
        NotEnoughItems = 8
    }

    public sealed class SessionPullResult
    {
        private SessionPullResult()
        {
        }

        public PullStatus Status { get; private set; }

        public bool Success
        {
            get { return Status == PullStatus.Ok; }
        }

        // Komunikat dla gracza. Pusty przy Ok i Busy.
        public string Message { get; private set; }

        // Wyniki prób. Puste, gdy operacja się nie udała (także przy błędzie zapisu).
        public IReadOnlyList<PullOutcome> Outcomes { get; private set; }

        public int TokensSpent { get; private set; }
        public int GuaranteesTriggered { get; private set; }

        internal static SessionPullResult Ok(IReadOnlyList<PullOutcome> outcomes, int tokensSpent, int guarantees)
        {
            return new SessionPullResult
            {
                Status = PullStatus.Ok,
                Message = string.Empty,
                Outcomes = outcomes,
                TokensSpent = tokensSpent,
                GuaranteesTriggered = guarantees
            };
        }

        internal static SessionPullResult Failure(PullStatus status, string message)
        {
            return new SessionPullResult
            {
                Status = status,
                Message = message ?? string.Empty,
                Outcomes = new PullOutcome[0],
                TokensSpent = 0,
                GuaranteesTriggered = 0
            };
        }
    }

    // Jedno otwarcie okna statuy: łączy stan gracza, konfigurację statuy, losowanie, zapis i ochronę przed podwójnym kliknięciem.
    // Czysty C#, bez Unity. Okno gracza tylko woła BuildView i Pull*, a cała reszta jest testowana bez sceny.
    //
    // Kolejność przy każdym losowaniu:
    // 1. Ochrona przed podwójnym kliknięciem (PullGate).
    // 2. Kopia zapasowa stanu.
    // 3. PullEngine: sprawdza pulę i saldo, potem pobiera żetony, przyznaje nagrody i zmienia licznik jako jedną operację.
    // 4. Zapis. Gdy się nie uda (albo zgłosi wyjątek), stan wraca z kopii i gracz dostaje komunikat.
    //
    // Uwaga: po nieudanym zapisie liczby losowe są już zużyte, więc ponowna próba może dać inny wynik. To nie zmienia salda.
    public sealed class StatueSession
    {
        private readonly PlayerState state;
        private readonly PullConfig config;
        private readonly IRandomSource rng;
        private readonly IStateSaver saver;
        private readonly PullGate gate;
        private readonly MaterialConfig materialConfig;

        // materialConfig: null albo bez materiałów = statua nie przyjmuje materiałów (okno nie pokazuje przycisku „Materiały”).
        public StatueSession(PlayerState state, PullConfig config, IRandomSource rng,
            IStateSaver saver = null, PullGate gate = null, MaterialConfig materialConfig = null)
        {
            if (state == null) throw new ArgumentNullException("state");
            if (config == null) throw new ArgumentNullException("config");
            if (rng == null) throw new ArgumentNullException("rng");

            this.state = state;
            this.config = config;
            this.rng = rng;
            this.saver = saver;
            this.gate = gate ?? new PullGate();
            this.materialConfig = materialConfig;
        }

        public PlayerState State
        {
            get { return state; }
        }

        public PullConfig Config
        {
            get { return config; }
        }

        // Ustawienia materiałów tej statuy. Null, gdy statua nie przyjmuje materiałów.
        public MaterialConfig MaterialConfig
        {
            get { return materialConfig; }
        }

        public bool HasMaterials
        {
            get { return materialConfig != null && materialConfig.Materials.Count > 0; }
        }

        private IReadOnlyList<BonusDropSnapshot> bonuses = new BonusDropSnapshot[0];

        // Dodatkowe nagrody aktywnej pory. Losowane po każdym udanym losowaniu, materiałach i otwarciu skrzynki.
        public void SetBonuses(IReadOnlyList<BonusDropSnapshot> value)
        {
            bonuses = value ?? new BonusDropSnapshot[0];
        }

        // Dokłada do wyników nagrody bonusowe (zmienia stan gracza; zapis i tak następuje później).
        private IReadOnlyList<PullOutcome> WithBonuses(IReadOnlyList<PullOutcome> outcomes)
        {
            if (bonuses.Count == 0 || outcomes == null || outcomes.Count == 0)
                return outcomes;

            List<PullOutcome> extra = SeasonBonusEngine.Roll(state, bonuses, outcomes.Count, rng, outcomes.Count + 1);
            if (extra.Count == 0)
                return outcomes;

            var all = new List<PullOutcome>(outcomes);
            all.AddRange(extra);
            return all;
        }

        // Ostatnia odpowiedź na kliknięcie (poza Busy). Null, dopóki gracz niczego nie kliknął.
        public SessionPullResult LastResult { get; private set; }

        // Aktualny widok okna. Można wołać dowolnie często: niczego nie zużywa.
        public StatueView BuildView()
        {
            return StatueView.Create(state, config);
        }

        private List<MaterialStack> lastMaterials = new List<MaterialStack>();

        // Materiały z ostatniego udanego użycia (dla „Powtórz z tymi samymi”). Pusta lista, dopóki nic nie użyto.
        public IReadOnlyList<MaterialStack> LastMaterials
        {
            get { return lastMaterials; }
        }

        // Pozwala oknu przywrócić „ostatnie użycie” po ponownym otwarciu statuy (sesja powstaje przy każdym otwarciu).
        public void SetLastMaterials(IReadOnlyList<MaterialStack> materials)
        {
            lastMaterials = materials == null ? new List<MaterialStack>() : new List<MaterialStack>(materials);
        }

        // Widok materiałów dla aktualnego wyboru. Niczego nie zużywa. Bez ustawień materiałów rzuca wyjątek,
        // więc okno woła go tylko po sprawdzeniu HasMaterials.
        public MaterialView BuildMaterialView(IReadOnlyList<string> selectedIds)
        {
            if (materialConfig == null)
                throw new InvalidOperationException("Ta statua nie przyjmuje materiałów.");

            return MaterialView.Create(state, materialConfig, selectedIds);
        }

        public MaterialView BuildMaterialView(IReadOnlyList<MaterialStack> selection)
        {
            if (materialConfig == null)
                throw new InvalidOperationException("Ta statua nie przyjmuje materiałów.");

            return MaterialView.Create(state, materialConfig, selection);
        }

        // Po jednej sztuce każdego z listy.
        public SessionPullResult UseMaterials(IReadOnlyList<string> materialIds, double nowSeconds)
        {
            var stacks = new List<MaterialStack>();
            if (materialIds != null)
            {
                for (int i = 0; i < materialIds.Count; i++)
                    stacks.Add(new MaterialStack(materialIds[i], 1));
            }
            return UseMaterials(stacks, nowSeconds);
        }

        // Używa włożonych materiałów: zużywa wskazaną liczbę sztuk każdego, a statua losuje z puli policzonej z materiałów.
        // Losowanie jest darmowe (żetony i licznik gwarancji bez zmian). Zapis i przywracanie działają tak jak przy Pull.
        public SessionPullResult UseMaterials(IReadOnlyList<MaterialStack> materials, double nowSeconds)
        {
            if (!gate.TryEnter(nowSeconds))
            {
                return SessionPullResult.Failure(PullStatus.Busy,
                    Texts.T("Poczekaj chwilę: poprzednie losowanie dopiero się zakończyło."));
            }

            if (materialConfig == null)
                return Remember(SessionPullResult.Failure(PullStatus.InvalidRequest, Texts.T("Ta statua nie przyjmuje materiałów.")));

            PlayerState backup = state.Clone();
            MaterialUseResult result = MaterialEngine.Use(state, materialConfig, materials, rng);

            if (!result.Success)
                return Remember(SessionPullResult.Failure(Map(result.Error), result.Message));

            IReadOnlyList<PullOutcome> withBonus = WithBonuses(result.Outcomes);
            SessionPullResult saveFailure = SaveOrRestore(backup, Texts.T("materiały i nagrody pozostały bez zmian"));
            if (saveFailure != null)
                return Remember(saveFailure);

            lastMaterials = new List<MaterialStack>(materials);
            return Remember(SessionPullResult.Ok(withBonus, 0, 0));
        }

        // Otwiera skrzynkę przedmiotem specjalnym. Losowanie jest darmowe i omija gwarancję oraz baner.
        // Zapis i przywracanie działają tak jak przy UseMaterials.
        public SessionPullResult UseSpecialItem(SpecialItemConfig item, double nowSeconds)
        {
            if (item == null) throw new ArgumentNullException("item");

            if (!gate.TryEnter(nowSeconds))
            {
                return SessionPullResult.Failure(PullStatus.Busy,
                    Texts.T("Poczekaj chwilę: poprzednie losowanie dopiero się zakończyło."));
            }

            PlayerState backup = state.Clone();
            SpecialItemResult result = SpecialItemEngine.Use(state, item, config.StatueId, rng);

            if (!result.Success)
                return Remember(SessionPullResult.Failure(Map(result.Error), result.Message));

            IReadOnlyList<PullOutcome> withBonus = WithBonuses(result.Outcomes);
            SessionPullResult saveFailure = SaveOrRestore(backup, Texts.T("przedmiot i nagroda pozostały bez zmian"));
            if (saveFailure != null)
                return Remember(saveFailure);

            return Remember(SessionPullResult.Ok(withBonus, 0, 0));
        }

        // Powtarza ostatnie udane użycie z tymi samymi materiałami i ilościami.
        public SessionPullResult RepeatMaterials(double nowSeconds)
        {
            if (lastMaterials.Count == 0)
            {
                return Remember(SessionPullResult.Failure(PullStatus.InvalidRequest,
                    Texts.T("Nie ma jeszcze czego powtórzyć: najpierw użyj materiałów.")));
            }

            return UseMaterials(new List<MaterialStack>(lastMaterials), nowSeconds);
        }

        // Wymienia punkty aktywnego banera na nagrodę z jego oferty. Zapis i przywracanie działają tak jak przy Pull.
        // Wynik ma jedną „wylosowaną” pozycję (nagroda i ilość), więc okno pokazuje ją jak zwykły wynik.
        public SessionPullResult Exchange(string rewardId, int times, double nowSeconds)
        {
            if (!gate.TryEnter(nowSeconds))
            {
                return SessionPullResult.Failure(PullStatus.Busy,
                    Texts.T("Poczekaj chwilę: poprzednia operacja dopiero się zakończyła."));
            }

            PlayerState backup = state.Clone();
            ExchangeResult result = ExchangeEngine.Exchange(state, config.Banner, rewardId, times);

            if (!result.Success)
            {
                PullStatus status = result.Error == ExchangeError.NotEnoughPoints
                    ? PullStatus.NotEnoughPoints
                    : PullStatus.InvalidRequest;
                return Remember(SessionPullResult.Failure(status, result.Message));
            }

            SessionPullResult saveFailure = SaveOrRestore(backup, Texts.T("punkty i nagrody pozostały bez zmian"));
            if (saveFailure != null)
                return Remember(saveFailure);

            return Remember(SessionPullResult.Ok(new[] { result.Outcome }, 0, 0));
        }

        public SessionPullResult PullSingle(double nowSeconds)
        {
            return Pull(1, nowSeconds);
        }

        public SessionPullResult PullMulti(double nowSeconds)
        {
            return Pull(config.MultiPullCount, nowSeconds);
        }

        public SessionPullResult Pull(int count, double nowSeconds)
        {
            if (!gate.TryEnter(nowSeconds))
            {
                return SessionPullResult.Failure(PullStatus.Busy,
                    Texts.T("Poczekaj chwilę: poprzednie losowanie dopiero się zakończyło."));
            }

            PlayerState backup = state.Clone();
            PullResult result = PullEngine.Pull(state, config, count, rng);

            if (!result.Success)
                return Remember(SessionPullResult.Failure(Map(result.Error), result.ErrorMessage));

            IReadOnlyList<PullOutcome> withBonus = WithBonuses(result.Outcomes);
            SessionPullResult saveFailure = SaveOrRestore(backup, Texts.T("żetony i nagrody pozostały bez zmian"));
            if (saveFailure != null)
                return Remember(saveFailure);

            return Remember(SessionPullResult.Ok(withBonus, result.TokensSpent, result.GuaranteesTriggered));
        }

        // Wspólny zapis dla losowania i materiałów. Zwraca null, gdy zapis się udał (albo nie ma zapisu).
        // Gdy zapis się nie uda albo zgłosi wyjątek, stan wraca z kopii zapasowej i zwracany jest komunikat.
        private SessionPullResult SaveOrRestore(PlayerState backup, string unchangedText)
        {
            if (saver == null)
                return null;

            string error;
            if (TrySave(out error))
                return null;

            state.CopyFrom(backup);
            string detail = string.IsNullOrWhiteSpace(error) ? Texts.T("nieznany błąd") : error;
            return SessionPullResult.Failure(PullStatus.SaveFailed,
                Texts.F("Nie udało się zapisać gry ({0}). Przywrócono poprzedni stan: {1}.", detail, unchangedText));
        }

        private bool TrySave(out string error)
        {
            try
            {
                return saver.TrySave(state, out error);
            }
            catch (Exception exception)
            {
                error = exception.Message;
                return false;
            }
        }

        private SessionPullResult Remember(SessionPullResult result)
        {
            LastResult = result;
            return result;
        }

        private static PullStatus Map(MaterialError error)
        {
            switch (error)
            {
                case MaterialError.EmptyDropTable:
                case MaterialError.InvalidDrop:
                    return PullStatus.InvalidPool;
                case MaterialError.NotEnoughMaterial: return PullStatus.NotEnoughMaterials;
                default: return PullStatus.InvalidRequest;
            }
        }

        private static PullStatus Map(SpecialItemError error)
        {
            switch (error)
            {
                case SpecialItemError.NotEnough: return PullStatus.NotEnoughItems;
                case SpecialItemError.EmptyChest:
                case SpecialItemError.InvalidPool:
                    return PullStatus.InvalidPool;
                default: return PullStatus.InvalidRequest;
            }
        }

        private static PullStatus Map(PullError error)
        {
            switch (error)
            {
                case PullError.InvalidPool: return PullStatus.InvalidPool;
                case PullError.NotEnoughTokens: return PullStatus.NotEnoughTokens;
                default: return PullStatus.InvalidRequest;
            }
        }
    }
}
