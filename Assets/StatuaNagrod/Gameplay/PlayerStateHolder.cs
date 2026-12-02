using System;
using System.Collections.Generic;
using UnityEngine;

namespace StatuaNagrod.Gameplay
{
    // Trzyma stan gracza (żetony, ekwipunek, liczniki gwarancji, historię) i generator liczb losowych.
    // To jest JEDYNE miejsce, które w grze trzyma PlayerState. Okno statuy i HUD tylko go czytają i zmieniają przez sesję.
    //
    // Przenoszenie do prawdziwej gry: jeśli masz własny ekwipunek i zapis, napisz podobny komponent, który
    // wystawia PlayerState z Twoich danych (albo kopiuje je tam i z powrotem), i podłącz IStateSaver do swojego zapisu.
    [DisallowMultipleComponent]
    public sealed class PlayerStateHolder : MonoBehaviour
    {
        public static PlayerStateHolder Current { get; private set; }

        [Tooltip("Testowe saldo na starcie sceny. W prawdziwej grze żetony zdobywa się przez grę.")]
        [SerializeField, Min(0)] private int startingTokens = 100;

        [Header("Waluty")]
        [Tooltip("Waluty gry (np. kryształy, monety). Każda ma osobne saldo; w nowej grze gracz dostaje tyle, ile wpisano w jej polu „Starting Amount”. " +
                 "Wczytany zapis ma pierwszeństwo. Waluta bez ID to żetony.")]
        [SerializeField] private List<CurrencyDefinition> currencies = new List<CurrencyDefinition>();

        [Header("Przedmioty specjalne")]
        [Tooltip("Przedmioty specjalne gry (np. złoty klucz). Okno statuy pokazuje je w ekwipunku w kieszeni „Przedmioty kluczowe”. " +
                 "Przedmiot spoza listy też działa po zarejestrowaniu przez RegisterSpecialItem.")]
        [SerializeField] private List<SpecialItemDefinition> specialItems = new List<SpecialItemDefinition>();

        [Tooltip("0 = losowe ziarno przy każdym uruchomieniu. Inna liczba = te same wyniki przy każdym uruchomieniu (do testów).")]
        [SerializeField] private int fixedSeed;

        [Header("Pory roku")]
        [Tooltip("Katalog pór roku (nazwy, kolory, kolejność). Opcjonalny: bez niego pora jest tylko ID.")]
        [SerializeField] private SeasonCatalog seasonCatalog;

        [Tooltip("ID pory na starcie nowej gry (np. A). Puste = pula podstawowa. Wczytany zapis ma pierwszeństwo.")]
        [SerializeField] private string startingSeasonId = string.Empty;

        [Header("Poziom zwiększonej szansy")]
        [Tooltip("Poziom na starcie nowej gry. Zwiększa szansę nagród wybranych w sekcji „Zwiększona szansa” statuy. Wczytany zapis ma pierwszeństwo.")]
        [SerializeField, Min(0)] private int startingOgnikLevel;

        [Tooltip("Mnożnik ilości nagród: 1 = bez zmian, 10 = ×10. Nie jest zapisywany: Twoja gra ustawia go sama (np. po wręczeniu przedmiotów).")]
        [SerializeField, Min(1)] private int quantityMultiplier = 1;

        [Header("Klucze eventowe")]
        [Tooltip("Adres pliku JSON z kluczami eventowymi na Twoim serwerze (https://...). Puste = gra nie łączy się z siecią.")]
        [SerializeField] private string eventKeyUrl = string.Empty;

        [Tooltip("Pobierz klucze automatycznie przy starcie gry (tylko gdy adres jest ustawiony).")]
        [SerializeField] private bool autoRefreshOnStart = true;

        [Tooltip("Po ilu sekundach przerwać pobieranie (1-60).")]
        [SerializeField, Range(1, 60)] private int requestTimeoutSeconds = 10;

        [Header("Zapis gry")]
        [Tooltip("Włączone: stan gracza jest wczytywany z pliku przy starcie i zapisywany po każdej zmianie (losowanie, żetony, materiały). Wyłączone: stan żyje tylko w pamięci i znika po wyjściu z gry.")]
        [SerializeField] private bool saveToFile;

        [Tooltip("Nazwa pliku w folderze danych aplikacji (Application.persistentDataPath). Plik .bak obok to kopia zapasowa.")]
        [SerializeField] private string saveFileName = FileStateSaver.DefaultFileName;

        private PlayerState state;
        private IRandomSource random;
        private FileStateSaver fileSaver;

        // Wywoływane po każdej zmianie stanu (losowanie, dodanie żetonów). HUD i okno statuy odświeżają się same.
        public event Action Changed;

        public PlayerState State
        {
            get
            {
                if (state == null)
                    {
                    state = new PlayerState
                    {
                        tokens = startingTokens,
                        currentSeasonId = startingSeasonId ?? string.Empty,
                        ognikLevel = startingOgnikLevel
                    };
                    GiveStartingCurrencies(state);
                }
                return state;
            }
        }

        public IRandomSource Random
        {
            get
            {
                if (random == null)
                    random = fixedSeed != 0 ? new SplitMix64Random(fixedSeed) : SplitMix64Random.CreateWithRandomSeed();
                return random;
            }
        }

        // Zapis po każdym udanym losowaniu i po każdej zmianie żetonów lub materiałów. Null = bez zapisu.
        // Przy włączonym "Save To File" ustawia go ten komponent (zapis do pliku JSON); własny zapis podepniesz przez ten sam setter.
        public IStateSaver Saver { get; set; }

        public bool SavesToFile => saveToFile;

        // Ostatni komunikat o wczytaniu lub zapisie ("Wczytano zapis gry.", "Nie udało się zapisać gry: ..."). Null, gdy nic się nie działo.
        public string LastSaveMessage { get; private set; }

        public SeasonCatalog Seasons => seasonCatalog;

        // ID aktualnej pory roku świata gry. Statuy bez własnej pory używają właśnie tej. Puste = pula podstawowa.
        public string CurrentSeasonId => State.currentSeasonId ?? string.Empty;

        // Pora, która naprawdę obowiązuje teraz: pora z otwartym kalendarzem wygrywa z ręcznym cyklem (CurrentSeasonId).
        public string ActiveSeasonId
        {
            get
            {
                if (seasonCatalog == null)
                    return CurrentSeasonId;
                return SeasonScheduler.Resolve(SeasonWindowsNow(), CurrentSeasonId, NowUtcTicks);
            }
        }

        // Dodatkowe nagrody aktywnej pory (puste, gdy brak katalogu, pory albo dropów).
        public List<BonusDropSnapshot> ActiveSeasonBonuses()
        {
            return BonusesFor(ActiveSeasonId);
        }

        // Dodatkowe nagrody wskazanej pory (np. pory przypiętej do statuy).
        public List<BonusDropSnapshot> BonusesFor(string seasonId)
        {
            if (seasonCatalog == null)
                return new List<BonusDropSnapshot>();
            SeasonDefinition season = seasonCatalog.FindById(seasonId);
            return season != null ? season.BonusSnapshots() : new List<BonusDropSnapshot>();
        }

        // Okna pór z katalogu; okno ustawione przez serwer zastępuje to z assetu.
        public List<SeasonWindow> SeasonWindowsNow()
        {
            var result = new List<SeasonWindow>();
            if (seasonCatalog == null)
                return result;

            foreach (SeasonWindow window in seasonCatalog.Windows())
            {
                WindowOverrideEntry over = State.FindSeasonOverride(window.Id);
                if (over == null)
                {
                    result.Add(window);
                    continue;
                }
                bool invalid;
                result.Add(new SeasonWindow(window.Id, DateWindow.Parse(over.startUtc, over.endUtc, out invalid)));
            }
            return result;
        }

        // Okno banera: to z serwera, a bez niego to z assetu.
        public DateWindow BannerWindow(BannerDefinition banner)
        {
            if (banner == null)
                return DateWindow.Open;
            WindowOverrideEntry over = State.FindBannerOverride(banner.Id);
            if (over == null)
                return banner.Window;
            bool invalid;
            return DateWindow.Parse(over.startUtc, over.endUtc, out invalid);
        }

        public string ActiveSeasonName => SeasonName(ActiveSeasonId);

        public string CurrentSeasonName => SeasonName(CurrentSeasonId);

        // Nazwa pory z katalogu; bez katalogu albo dla nieznanego ID zwraca samo ID.
        public string SeasonName(string seasonId)
        {
            return seasonCatalog != null ? seasonCatalog.NameOf(seasonId) : (seasonId ?? string.Empty);
        }

        // Ustawia porę roku (np. gdy w Twojej grze zmienia się pora). Zapisuje i odświeża HUD.
        public void SetSeason(string seasonId)
        {
            string id = seasonId ?? string.Empty;
            if (State.currentSeasonId == id)
                return;

            State.currentSeasonId = id;
            SaveAfterChange();
            NotifyChanged();
        }

        // Przechodzi do następnej pory z katalogu (po ostatniej wraca pierwsza). Bez katalogu nic nie robi.
        public string AdvanceSeason()
        {
            if (seasonCatalog != null)
                SetSeason(seasonCatalog.NextId(CurrentSeasonId));
            return CurrentSeasonId;
        }

        // Waluty znane temu holderowi (do list sald w HUD i do salda początkowego).
        public IReadOnlyList<CurrencyDefinition> Currencies => currencies;

        // Rejestruje walutę w czasie działania gry (np. waluta statuy, której nie ma jeszcze na liście). Nie zmienia sald.
        public void RegisterCurrency(CurrencyDefinition currency)
        {
            if (currency != null && !currencies.Contains(currency))
                currencies.Add(currency);
        }

        public IReadOnlyList<SpecialItemDefinition> SpecialItems => specialItems;

        public void RegisterSpecialItem(SpecialItemDefinition item)
        {
            if (item != null && !specialItems.Contains(item))
                specialItems.Add(item);
        }

        public SpecialItemDefinition FindSpecialItem(string itemId)
        {
            if (string.IsNullOrEmpty(itemId))
                return null;
            foreach (SpecialItemDefinition item in specialItems)
            {
                if (item != null && item.Id == itemId)
                    return item;
            }
            return null;
        }

        // Dodaje przedmiot specjalny graczowi (np. nagroda z questa). Zapisuje i odświeża HUD.
        public void AddSpecialItem(string itemId, int amount)
        {
            State.AddSpecial(itemId, amount);
            SaveAfterChange();
            NotifyChanged();
        }

        // Saldo waluty (null = żetony).
        public int GetBalance(CurrencyDefinition currency)
        {
            return State.GetBalance(currency != null ? currency.Id : string.Empty);
        }

        // Dodaje (albo odejmuje, gdy kwota jest ujemna) walutę. Saldo nie spada poniżej 0. Zapisuje i odświeża HUD.
        public void AddCurrency(CurrencyDefinition currency, int amount)
        {
            State.AddBalance(currency != null ? currency.Id : string.Empty, amount);
            SaveAfterChange();
            NotifyChanged();
        }

        private void GiveStartingCurrencies(PlayerState newState)
        {
            foreach (CurrencyDefinition currency in currencies)
            {
                if (currency != null && !string.IsNullOrEmpty(currency.Id) && currency.StartingAmount > 0)
                    newState.AddBalance(currency.Id, currency.StartingAmount);
            }
        }

        // Aktywny baner danej statuy (puste = brak). Własny wpis statuy, a bez niego stare wspólne ID, jeśli statua ma taki baner.
        // Baner zablokowany brakiem klucza eventowego (albo po jego wygaśnięciu) nie jest aktywny.
        public string ActiveBannerIdFor(StatueDefinition statue)
        {
            if (statue == null)
                return string.Empty;

            string id = State.GetActiveBannerId(statue.Id, bannerId => statue.GetBanner(bannerId) != null);
            if (string.IsNullOrEmpty(id))
                return string.Empty;

            return IsBannerUnlocked(statue.GetBanner(id)) ? id : string.Empty;
        }

        public static long NowUtcTicks
        {
            get { return DateTime.UtcNow.Ticks; }
        }

        // Baner bez wymaganego klucza jest zawsze dostępny; z kluczem: tylko gdy gracz ma ten klucz i nie wygasł.
        public bool IsBannerUnlocked(BannerDefinition banner)
        {
            if (banner == null)
                return true;

            if (!BannerWindow(banner).IsOpenAt(NowUtcTicks))
                return false;

            if (seasonCatalog != null && !BannerSeasonRules.IsVisible(banner.Id, ActiveSeasonId, seasonCatalog.BannerMap()))
                return false;

            string required = banner.RequiredEventKeyId;
            if (string.IsNullOrEmpty(required))
                return true;

            return State.HasActiveEventKey(required, NowUtcTicks);
        }

        // Adres serwera kluczy (puste = bez sieci).
        public string EventKeyUrl => eventKeyUrl ?? string.Empty;

        public bool IsRefreshingEventKeys { get; private set; }

        // Ustawia adres z kodu (np. z własnej konfiguracji gry).
        public void SetEventKeyUrl(string url)
        {
            eventKeyUrl = url ?? string.Empty;
        }

        // Usuwa wygasłe klucze eventowe i zapisuje, jeśli coś zniknęło.
        public void PruneExpiredEventKeys()
        {
            if (State.PruneExpired(NowUtcTicks) > 0)
            {
                SaveAfterChange();
                NotifyChanged();
            }
        }

        // Pobiera klucze z serwera. Wynik trafia do StatueEvents.OnEventKeysRefreshed. Bez adresu nic nie robi.
        public void RefreshEventKeys()
        {
            if (IsRefreshingEventKeys || string.IsNullOrWhiteSpace(eventKeyUrl))
                return;

            StartCoroutine(RefreshRoutine());
        }

        private System.Collections.IEnumerator RefreshRoutine()
        {
            IsRefreshingEventKeys = true;
            bool ok = false;
            string body = string.Empty;
            yield return EventKeyClient.Fetch(eventKeyUrl, requestTimeoutSeconds, (success, text) =>
            {
                ok = success;
                body = text;
            });
            IsRefreshingEventKeys = false;

            if (!ok)
            {
                StatueEvents.RaiseEventKeysRefreshed(false, 0, body);
                yield break;
            }

            EventKeyFeedResult feed = EventKeyFeedParser.Parse(body, NowUtcTicks);
            if (!feed.Ok)
            {
                StatueEvents.RaiseEventKeysRefreshed(false, 0, feed.Message);
                yield break;
            }

            int added = 0;
            foreach (EventKeyEntry key in feed.Keys)
            {
                if (State.AddEventKey(key))
                    added++;
            }
            foreach (WindowOverrideEntry window in feed.SeasonWindows)
                State.SetSeasonOverride(window.id, window.startUtc, window.endUtc);
            foreach (WindowOverrideEntry window in feed.BannerWindows)
                State.SetBannerOverride(window.id, window.startUtc, window.endUtc);
            State.PruneExpired(NowUtcTicks);
            foreach (string warning in feed.Warnings)
                Debug.LogWarning("[Statua Nagród] Klucze eventowe: " + warning);

            SaveAfterChange();
            NotifyChanged();
            StatueEvents.RaiseEventKeysRefreshed(true, added, string.Empty);
        }

        private void Start()
        {
            if (autoRefreshOnStart && !string.IsNullOrWhiteSpace(eventKeyUrl))
                RefreshEventKeys();
        }

        // Ustawia aktywny baner tylko tej statuy (pusty tekst = bez banera). Inne statuy zachowują swoje bannery.
        // Zwraca false, gdy baner jest zablokowany (brak klucza eventowego) albo nie należy do statuy.
        public bool SetActiveBanner(StatueDefinition statue, string bannerId)
        {
            if (statue == null)
                return false;

            string id = bannerId ?? string.Empty;
            if (id.Length > 0)
            {
                BannerDefinition banner = statue.GetBanner(id);
                if (banner == null || !IsBannerUnlocked(banner))
                    return false;
            }

            if (ActiveBannerIdFor(statue) == id)
                return true;

            State.SetActiveBanner(statue.Id, id);
            StatueProgress progress = FindProgress(statue.Id);
            if (progress != null)
                progress.lostFeatured = false;
            SaveAfterChange();
            NotifyChanged();
            return true;
        }

        private StatueProgress FindProgress(string statueId)
        {
            foreach (StatueProgress progress in State.progress)
            {
                if (progress != null && progress.statueId == statueId)
                    return progress;
            }
            return null;
        }

        // Aktywny baner gracza (puste = brak). Statua losuje z jego wyróżnionymi nagrodami od następnego otwarcia okna.
        public string ActiveBannerId => State.activeBannerId ?? string.Empty;

        // Ustawia aktywny baner (ID z BannerDefinition) albo wyłącza go pustym tekstem. Zerujemy gwarancję 50/50 poprzedniego banera.
        public void SetActiveBanner(string bannerId)
        {
            string id = bannerId ?? string.Empty;
            if (State.activeBannerId == id)
                return;

            State.activeBannerId = id;
            foreach (StatueProgress progress in State.progress)
                progress.lostFeatured = false;
            SaveAfterChange();
            NotifyChanged();
        }

        // Poziom Ognika gracza (zapisywany razem ze stanem). Statuy z włączoną „Zwiększoną szansą” podbijają nim wybrane nagrody.
        public int OgnikLevel => State.ognikLevel;

        // Mnożnik ilości nagród (nie jest zapisywany). 1 = bez zmian.
        public int QuantityMultiplier => quantityMultiplier;

        // Modyfikatory losowania z tego komponentu. Okno statuy czyta je przy otwarciu.
        public PullModifiers Modifiers => new PullModifiers(State.ognikLevel, quantityMultiplier);

        // Ustawia poziom Ognika (np. gdy Ognik rośnie). Zapisuje i odświeża HUD. Zmiana działa od następnego otwarcia okna statuy.
        public void SetOgnikLevel(int level)
        {
            int clamped = Mathf.Max(0, level);
            if (State.ognikLevel == clamped)
                return;

            State.ognikLevel = clamped;
            SaveAfterChange();
            NotifyChanged();
        }

        // Ustawia mnożnik ilości nagród (np. ×10 po wręczeniu przedmiotów). Nie zapisuje; działa od następnego otwarcia okna statuy.
        public void SetQuantityMultiplier(int multiplier)
        {
            int clamped = Mathf.Max(1, multiplier);
            if (quantityMultiplier == clamped)
                return;

            quantityMultiplier = clamped;
            NotifyChanged();
        }

        public void AddTokens(int amount)
        {
            long total = (long)State.tokens + amount;
            if (total < 0) total = 0;
            if (total > int.MaxValue) total = int.MaxValue;
            State.tokens = (int)total;
            SaveAfterChange();
            NotifyChanged();
        }

        // Dodaje przedmiot (nagrodę) prosto do ekwipunku, np. nagrodę z questa albo testowy przedmiot w scenie podglądu.
        public void AddReward(string rewardId, int amount)
        {
            if (string.IsNullOrEmpty(rewardId) || amount <= 0)
                return;

            State.AddReward(rewardId, amount);
            SaveAfterChange();
            NotifyChanged();
        }

        // Dodaje materiał z pokonanego potwora do osobnej kieszeni materiałów (nie do ekwipunku nagród).
        public void AddMaterial(string materialId, int amount)
        {
            State.AddMaterial(materialId, amount);
            SaveAfterChange();
            NotifyChanged();
        }

        public void NotifyChanged()
        {
            Action handler = Changed;
            if (handler != null)
                handler();
        }

        private void Awake()
        {
            Current = this;
            if (saveToFile)
                StartFileSaving();
        }

        // Wczytuje zapis z pliku (z kopii zapasowej, gdy główny jest uszkodzony) i podpina zapis do pliku.
        // Uszkodzonych plików nie kasuje: odkłada je z dopiskiem ".uszkodzony", żeby dało się je odzyskać ręcznie.
        private void StartFileSaving()
        {
            fileSaver = new FileStateSaver(FileStateSaver.DefaultPath(saveFileName));
            Saver = fileSaver;

            PlayerState loaded;
            string message;
            switch (fileSaver.TryLoad(out loaded, out message))
            {
                case LoadOutcome.Loaded:
                    state = loaded;
                    LastSaveMessage = Texts.T("Wczytano zapis gry.");
                    break;

                case LoadOutcome.RecoveredFromBackup:
                    state = loaded;
                    LastSaveMessage = Texts.F("Wczytano kopię zapasową: {0}.", message);
                    Debug.LogWarning("[Statua Nagród] " + LastSaveMessage);
                    break;

                case LoadOutcome.Failed:
                    fileSaver.QuarantineFiles();
                    LastSaveMessage = Texts.F("Nie udało się wczytać zapisu ({0}). Uszkodzone pliki odłożono z dopiskiem „.uszkodzony”, gra startuje od nowa.", message);
                    Debug.LogError("[Statua Nagród] " + LastSaveMessage);
                    break;

                default:
                    LastSaveMessage = Texts.T("Brak zapisu, nowa gra.");
                    break;
            }
        }

        // Zmiany spoza sesji statuy (żetony, materiały z potworów) też trafiają od razu do zapisu.
        // Niepowodzenie nie cofa zmiany (to nie losowanie): tylko ostrzega w Console i w LastSaveMessage.
        private void SaveAfterChange()
        {
            if (Saver == null)
                return;

            string error;
            bool saved;
            try
            {
                saved = Saver.TrySave(State, out error);
            }
            catch (Exception ex)
            {
                saved = false;
                error = ex.Message;
            }

            if (saved)
                return;

            LastSaveMessage = Texts.F("Nie udało się zapisać gry: {0}", string.IsNullOrEmpty(error) ? Texts.T("nieznany powód") : error);
            Debug.LogWarning("[Statua Nagród] " + LastSaveMessage);
        }

        private void OnDestroy()
        {
            if (Current == this)
                Current = null;
        }

        // Przy wyłączonym przeładowaniu domeny (Enter Play Mode Options) zmienne statyczne by przetrwały między uruchomieniami.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = null;
        }
    }
}
