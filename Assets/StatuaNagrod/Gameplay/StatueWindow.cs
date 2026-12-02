using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace StatuaNagrod.Gameplay
{
    // Okno gracza przy statui (uGUI, budowane w kodzie). Pokazuje nazwę statuy, saldo, koszt, nagrody z ilościami i szansami,
    // gwarancję, ostatni wynik oraz przyciski ×1, ×10 i Zamknij.
    //
    // Cała logika (koszt, losowanie, zapis, podwójne kliknięcie) siedzi w StatueSession (czysty C#, z testami).
    // To okno tylko pokazuje widok StatueView i przekazuje kliknięcia, więc działa tak samo w 2D i 3D.
    //
    // Klawisze: Enter = losuj ×1, Esc albo Close Key (domyślnie E) = zamknij. Samo otwarcie i zamknięcie niczego nie zużywa.
    // Statua, która przyjmuje materiały z potworów, ma przycisk „Materiały” (widok MaterialPanel). W tym widoku Enter nic nie robi,
    // a użycie materiałów jest darmowe: nie pobiera żetonów i nie rusza licznika gwarancji.
    // Własne grafiki: wstaw sprite'y w pola Panel Sprite, Button Sprite, Row Sprite (najlepiej 9-slice z ustawionymi Border).
    [DisallowMultipleComponent]
    public sealed class StatueWindow : MonoBehaviour
    {
        private const float PanelWidth = 860f;
        private const float Pad = 24f;
        private const float RowHeight = 40f;
        private const float RowGap = 4f;
        private const float MaxRowsViewHeight = 220f;
        private const float ResultHeight = 150f;
        private const float MessageHeight = 80f;
        private const float ButtonHeight = 64f;

        // Kolumny tabeli nagród (x względem lewej krawędzi wiersza).
        private const float ColName = 58f;
        private const float ColNameWidth = 320f;
        private const float ColAmount = 380f;
        private const float ColAmountWidth = 90f;
        private const float ColChance = 470f;
        private const float ColChanceWidth = 150f;
        private const float ColGuarantee = 620f;
        private const float ColGuaranteeWidth = 190f;

        private static readonly Color PanelColor = new Color(0.11f, 0.12f, 0.17f, 0.98f);
        private static readonly Color RowColor = new Color(1f, 1f, 1f, 0.07f);
        private static readonly Color ViewportColor = new Color(0f, 0f, 0f, 0.25f);
        private static readonly Color BannerIdleColor = new Color(0.30f, 0.26f, 0.10f, 1f);
        private static readonly Color BannerActiveColor = new Color(0.62f, 0.45f, 0.05f, 1f);
        private static readonly Color MutedColor = new Color(0.62f, 0.65f, 0.72f, 1f);
        private static readonly Color WarnColor = new Color(1f, 0.72f, 0.30f, 1f);
        private static readonly Color ErrorColor = new Color(1f, 0.42f, 0.42f, 1f);
        private static readonly Color GuaranteeGold = new Color(1f, 0.82f, 0.35f, 1f);

        public static StatueWindow Current { get; private set; }

        public static bool AnyOpen
        {
            get { return Current != null && Current.IsOpen; }
        }

        [Header("Klawisze")]
        [Tooltip("Zamyka okno (Esc zamyka zawsze). None = tylko Esc i przycisk.")]
        [SerializeField] private Key closeKey = Key.E;

        [Header("Wygląd (opcjonalnie: podmień na własne grafiki)")]
        [SerializeField] private Sprite panelSprite;
        [SerializeField] private Sprite buttonSprite;
        [SerializeField] private Sprite rowSprite;
        [Tooltip("Własne ramki rzadkości wokół ikon nagród (Create > Statua Nagród > Ramki rzadkości). Puste = bez ramek.")]
        [SerializeField] private RarityFrameSet rarityFrames;
        [Tooltip("Własna czcionka. Puste = wbudowana czcionka Unity.")]
        [SerializeField] private Font font;

        [Header("Zachowanie")]
        [Tooltip("Tyle sekund po losowaniu kolejne kliknięcie jest ignorowane (ochrona przed podwójnym kliknięciem).")]
        [SerializeField, Min(0f)] private float cooldownSeconds = 0.35f;

        [Header("Oprawa losowania")]
        [Tooltip("Włączone: nagrody są odsłaniane po kolei (zdarzenie StatueEvents.OnRewardRevealed, wynik w oknie i efekt wylatującej nagrody). " +
                 "Wyłączone: wszystko od razu i bez efektów (zdarzenia nadal lecą).")]
        [SerializeField] private bool revealEnabled = true;

        [Tooltip("Ile sekund po losowaniu pojawia się pierwsza nagroda.")]
        [SerializeField, Min(0f)] private float firstRewardDelay = 0.2f;

        [Tooltip("Odstęp w sekundach między kolejnymi nagrodami serii ×10.")]
        [SerializeField, Min(0f)] private float rewardInterval = 0.12f;

        [Tooltip("Dodatkowa przerwa po nagrodzie rzadkiej lub z gwarancji, żeby miała chwilę dla siebie.")]
        [SerializeField, Min(0f)] private float rarePause = 0.35f;

        [Tooltip("Najdłuższy czas odsłaniania całej serii. Dłuższe serie są proporcjonalnie przyspieszane. 0 = bez limitu.")]
        [SerializeField, Min(0f)] private float maxRevealSeconds = 2.5f;

        [Tooltip("Od jakiej rzadkości nagroda dostaje mocniejszą oprawę (nagroda z gwarancji dostaje ją zawsze).")]
        [SerializeField] private Rarity highlightFrom = Rarity.Rare;

        [Tooltip("Włączone: nagrody wylatują ze statuy jako efekt w świecie gry (RewardFlyEffect).")]
        [SerializeField] private bool spawnEffects = true;

        [Tooltip("Własny prefab efektu dla wszystkich statui. Puste = efekt domyślny. Statua może mieć własny w StatueInteractable.")]
        [SerializeField] private RewardFlyEffect flyEffectPrefab;

        private sealed class RowUi
        {
            public Image background;
            public Image icon;
            public Image frame;
            public Color frameColor;
            public Text name;
            public Text amount;
            public Text chance;
            public Text guarantee;
            public Color rarityColor;
        }

        private readonly List<RowUi> rows = new List<RowUi>();

        private GameObject root;
        private Image panelImage;
        private Image portraitImage;
        private Image seasonIconImage;
        private Image currencyIconImage;
        private Image bannerArtImage;
        private StatueDefinition currentStatue;
        private RectTransform panel;
        private Text titleText;
        private Text subtitleText;
        private Text balanceText;
        private Text costText;
        private Image guaranteeBanner;
        private Text guaranteeText;
        private RectTransform headerRow;
        private Text headerName;
        private Text headerAmount;
        private Text headerChance;
        private Text headerGuarantee;
        private RectTransform scrollRoot;
        private ScrollRect scrollRect;
        private RectTransform rowsContent;
        private Text resultLabel;
        private Text resultText;
        private Text messageText;
        private Button singleButton;
        private Text singleLabel;
        private Button multiButton;
        private Text multiLabel;
        private Button closeButton;
        private Button materialsButton;
        private MaterialPanel materialPanel;
        private Text bannerText;
        private Button exchangeButton;
        private ExchangePanel exchangePanel;
        private Button inventoryButton;
        private InventoryPanel inventoryPanel;
        private GameObject promptRoot;
        private Text promptText;
        private object promptOwner;

        private StatueSession session;
        private PlayerStateHolder holder;
        private RewardLookup lookup;
        private SessionPullResult lastOk;
        private string errorMessage = string.Empty;
        private readonly List<MaterialStack> selectedMaterials = new List<MaterialStack>();
        // Ostatnie użycie materiałów osobno dla każdej statuy, żeby „Powtórz” działało też po zamknięciu i otwarciu okna.
        private readonly Dictionary<string, List<MaterialStack>> rememberedMaterials =
            new Dictionary<string, List<MaterialStack>>();
        private SessionPullResult lastMaterialsOk;
        private string materialError = string.Empty;
        private SessionPullResult lastExchangeOk;
        private string exchangeError = string.Empty;
        private float savedPanelHeight;
        private Transform effectOrigin;
        private RewardFlyEffect effectPrefabOverride;
        // Ile nagród bieżącej serii za żetony już pokazano w wyniku. int.MaxValue = wszystkie.
        private int shownCount = int.MaxValue;
        private int openedFrame = -1;
        private int closedFrame = -1;

        public event Action Opened;
        public event Action Closed;

        public bool IsOpen
        {
            get { return session != null; }
        }

        // true w klatce, w której okno właśnie się zamknęło. Statua nie otwiera go wtedy od razu z powrotem tym samym klawiszem.
        public bool ClosedThisFrame
        {
            get { return closedFrame == Time.frameCount; }
        }

        // Zwraca okno ze sceny albo tworzy nowe, więc statua działa po samym dodaniu StatueInteractable.
        public static StatueWindow GetOrCreate()
        {
            if (Current != null)
                return Current;

            var go = new GameObject("StatueWindow");
            return go.AddComponent<StatueWindow>();
        }

        // --- Podpowiedź "Naciśnij [E]" ---

        public void SetPrompt(object owner, string text)
        {
            promptOwner = owner;
            promptText.text = text;
            promptRoot.SetActive(!IsOpen);
        }

        public void ClearPrompt(object owner)
        {
            if (promptOwner != owner)
                return;

            promptOwner = null;
            if (promptRoot != null)
                promptRoot.SetActive(false);
        }

        // --- Otwieranie i zamykanie ---

        // effectOrigin: obiekt, z którego wylatują nagrody (zwykle statua). effectPrefab: własny efekt dla tej statuy.
        public bool Open(StatueDefinition statue, string seasonId, PlayerStateHolder stateHolder, RewardLookup rewardLookup,
            Transform effectOrigin = null, RewardFlyEffect effectPrefab = null)
        {
            if (IsOpen)
                return false;

            if (statue == null)
            {
                Debug.LogError("StatueWindow: statua nie ma przypisanej definicji (StatueDefinition).", this);
                return false;
            }

            if (stateHolder == null)
            {
                Debug.LogError(Texts.T("StatueWindow: w scenie brakuje komponentu PlayerStateHolder. " +
                               "Dodaj go albo użyj menu Tools → Statua Nagród → Utwórz scenę demo."), this);
                return false;
            }

            UiBuilder.EnsureEventSystem();
            stateHolder.RegisterCurrency(statue.Currency);
            if (rewardLookup != null)
                rewardLookup.RegisterStatue(statue);

            holder = stateHolder;
            lookup = rewardLookup;
            this.effectOrigin = effectOrigin;
            effectPrefabOverride = effectPrefab;
            currentStatue = statue;
            ApplyStatueArt(statue);
            shownCount = int.MaxValue;
            // Poziom Ognika i mnożnik ilości są odczytywane przy otwarciu okna. Zmiana w trakcie działa po ponownym otwarciu.
            PullModifiers modifiers = holder.Modifiers;
            PullConfig config = PullConfigFactory.FromStatue(statue, seasonId, modifiers, holder.ActiveBannerIdFor(statue));
            session = new StatueSession(holder.State, config, holder.Random, holder.Saver, new PullGate(cooldownSeconds),
                MaterialConfigFactory.FromStatue(statue, modifiers));
            session.SetBonuses(holder.BonusesFor(seasonId));
            lastOk = null;
            errorMessage = string.Empty;
            ResetMaterialState();
            ResetExchangeState();
            ResetInventoryState();
            RememberMaterialNames();
            StatueEvents.OnEventKeysRefreshed -= OnEventKeysRefreshedForWindow;
            StatueEvents.OnEventKeysRefreshed += OnEventKeysRefreshedForWindow;

            List<MaterialStack> remembered;
            if (session.HasMaterials && rememberedMaterials.TryGetValue(session.MaterialConfig.StatueId, out remembered))
                session.SetLastMaterials(remembered);

            StatueView view = session.BuildView();
            BuildRows(view);
            Layout(view);

            promptRoot.SetActive(false);
            UiBuilder.Retranslate(root.transform);
            root.SetActive(true);
            openedFrame = Time.frameCount;
            ClearSelection();

            holder.Changed += OnHolderChanged;
            Refresh();

            Action handler = Opened;
            if (handler != null)
                handler();
            return true;
        }

        public void Close()
        {
            if (!IsOpen)
                return;

            // Nagrody, które jeszcze czekają na pokazanie, wychodzą od razu (zdarzenia nie giną przy zamknięciu okna).
            StatueEvents.Director.Flush();

            if (holder != null)
                holder.Changed -= OnHolderChanged;

            StatueEvents.OnEventKeysRefreshed -= OnEventKeysRefreshedForWindow;
            ResetMaterialState();
            ResetExchangeState();
            ResetInventoryState();
            session = null;
            holder = null;
            lastOk = null;
            errorMessage = string.Empty;
            effectOrigin = null;
            effectPrefabOverride = null;
            closedFrame = Time.frameCount;

            if (root != null)
                root.SetActive(false);
            ClearSelection();

            Action handler = Closed;
            if (handler != null)
                handler();
        }

        // --- Unity ---

        private void Awake()
        {
            Current = this;
            BuildStaticUi();

            RevealDirector director = StatueEvents.Director;
            director.PullStarted += OnPullStartedForWindow;
            director.RewardRevealed += OnRewardRevealedForWindow;
            director.PullFinished += OnPullFinishedForWindow;
        }

        private void OnDisable()
        {
            Close();
        }

        private void OnDestroy()
        {
            RevealDirector director = StatueEvents.Director;
            director.PullStarted -= OnPullStartedForWindow;
            director.RewardRevealed -= OnRewardRevealedForWindow;
            director.PullFinished -= OnPullFinishedForWindow;

            if (Current == this)
                Current = null;
        }

        private void Update()
        {
            if (!IsOpen)
                return;

            // Czas bez skali: okno bywa otwarte przy wstrzymanej grze (Time.timeScale = 0).
            StatueEvents.Director.Tick(Time.unscaledDeltaTime);
            if (!IsOpen)
                return;

            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
                return;

            // Klawisz, który właśnie otworzył okno (np. E), nie może go od razu zamknąć ani losować.
            if (Time.frameCount == openedFrame)
                return;

            bool closePressed = keyboard[Key.Escape].wasPressedThisFrame ||
                                (closeKey != Key.None && keyboard[closeKey].wasPressedThisFrame);
            if (closePressed)
            {
                Close();
                return;
            }

            // W widoku materiałów i wymiany Enter nie losuje, nie używa materiałów i nie wymienia punktów (żeby nie zużyć ich przypadkiem).
            bool materialsOpen = materialPanel != null && materialPanel.IsVisible;
            bool exchangeOpen = exchangePanel != null && exchangePanel.IsVisible;
            bool inventoryOpen = inventoryPanel != null && inventoryPanel.IsVisible;
            if (!materialsOpen && !exchangeOpen && !inventoryOpen && (keyboard[Key.Enter].wasPressedThisFrame || keyboard[Key.NumpadEnter].wasPressedThisFrame))
                DoPull(false);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = null;
        }

        // --- Akcje ---

        private void DoPull(bool multi)
        {
            if (!IsOpen)
                return;

            double now = Time.realtimeSinceStartupAsDouble;
            SessionPullResult result = multi ? session.PullMulti(now) : session.PullSingle(now);

            // Powtórzone kliknięcie w czasie odczekania: nic się nie dzieje i niczego nie pokazujemy.
            if (result.Status == PullStatus.Busy)
                return;

            if (result.Success)
            {
                lastOk = result;
                errorMessage = string.Empty;
                BeginReveal(result, false);
                holder.NotifyChanged();
            }
            else
            {
                errorMessage = result.Message;
            }

            ClearSelection();
            Refresh();
        }

        // --- Wymiana punktów banera ---

        private void ShowExchange()
        {
            if (!IsOpen || exchangePanel.IsVisible || inventoryPanel.IsVisible || (materialPanel != null && materialPanel.IsVisible))
                return;

            StatueView view = session.BuildView();
            if (view.ExchangeOffers.Count == 0)
                return;

            savedPanelHeight = panel.sizeDelta.y;
            panel.sizeDelta = new Vector2(PanelWidth, Mathf.Max(savedPanelHeight, ExchangePanel.PreferredHeight));
            BannerDefinition banner = ActiveBanner();
            exchangePanel.Show(view, banner != null ? banner.BannerArt : null);
            exchangeError = string.Empty;
            ClearSelection();
            RefreshExchange();
        }

        private void HideExchange()
        {
            HideExchangePanel();
            ClearSelection();
            Refresh();
        }

        // Chowa nakładkę i przywraca wysokość panelu sprzed jej pokazania.
        private void HideExchangePanel()
        {
            if (exchangePanel == null || !exchangePanel.IsVisible)
                return;

            exchangePanel.Hide();
            panel.sizeDelta = new Vector2(PanelWidth, savedPanelHeight);
        }

        private void ResetExchangeState()
        {
            lastExchangeOk = null;
            exchangeError = string.Empty;
            HideExchangePanel();
        }

        private void DoExchange(string rewardId)
        {
            if (!IsOpen)
                return;

            double now = Time.realtimeSinceStartupAsDouble;
            SessionPullResult result = session.Exchange(rewardId, 1, now);

            // Powtórzone kliknięcie w czasie odczekania: nic się nie dzieje.
            if (result.Status == PullStatus.Busy)
                return;

            if (result.Success)
            {
                // Nagroda jest już w stanie gracza (a stan zapisany). Zdarzenia lecą jak po użyciu materiałów
                // (FromMaterials = true, bez żetonów), więc własny ekwipunek podpięty w OnPullStarted też ją dostaje.
                lastExchangeOk = result;
                exchangeError = string.Empty;
                BeginReveal(result, true);
                holder.NotifyChanged();
            }
            else
            {
                exchangeError = result.Message;
            }

            ClearSelection();
            Refresh();
        }

        private void RefreshExchange()
        {
            if (!IsOpen)
                return;

            string result = lastExchangeOk == null
                ? "<color=#9AA0AA>" + Texts.T("Tu pojawi się wynik wymiany.") + "</color>"
                : MaterialPanel.FormatResult(lastExchangeOk.Outcomes);
            exchangePanel.Refresh(session.BuildView(), result, exchangeError);
        }

        // --- Ekwipunek (kieszenie) i przedmioty specjalne ---

        private sealed class WindowCatalog : IInventoryCatalog
        {
            private readonly PlayerStateHolder holder;

            public WindowCatalog(PlayerStateHolder holder)
            {
                this.holder = holder;
            }

            public string MaterialName(string materialId)
            {
                string name;
                return knownMaterialNames.TryGetValue(materialId ?? string.Empty, out name) ? name : materialId;
            }

            public string SpecialName(string itemId)
            {
                SpecialItemDefinition item = holder.FindSpecialItem(itemId);
                return item != null ? item.DisplayName : itemId;
            }

            public string TokensName()
            {
                return Texts.T("Żetony");
            }

            public IReadOnlyList<KeyValuePair<string, string>> Currencies()
            {
                var list = new List<KeyValuePair<string, string>>();
                foreach (CurrencyDefinition currency in holder.Currencies)
                {
                    if (currency != null && currency.Id.Length > 0)
                        list.Add(new KeyValuePair<string, string>(currency.Id, currency.Names.Few));
                }
                return list;
            }
        }

        // Nazwy materiałów znane z otwartych statui (kieszeń Materiały pokazuje też materiały innych statui).
        private static readonly Dictionary<string, string> knownMaterialNames = new Dictionary<string, string>();

        private void RememberMaterialNames()
        {
            if (session == null || !session.HasMaterials)
                return;
            foreach (MaterialSnapshot material in session.MaterialConfig.Materials)
                knownMaterialNames[material.Id] = material.Name;
        }

        private IReadOnlyList<PocketRow> BuildInventoryRows(Pocket pocket, PocketSort sort)
        {
            if (holder == null)
                return new PocketRow[0];
            return InventoryPockets.Build(pocket, holder.State, new WindowCatalog(holder), sort, PlayerStateHolder.NowUtcTicks);
        }

        private Sprite InventoryIcon(Pocket pocket, PocketRow row)
        {
            if (holder == null)
                return null;

            if (pocket == Pocket.KeyItems)
            {
                SpecialItemDefinition item = holder.FindSpecialItem(row.Id);
                return item != null ? item.Icon : null;
            }

            if (pocket == Pocket.Currency)
            {
                foreach (CurrencyDefinition currency in holder.Currencies)
                {
                    if (currency != null && currency.Id == row.Id)
                        return currency.Icon;
                }
            }
            return null;
        }

        private bool CanUseSpecialItem(string itemId)
        {
            if (holder == null || currentStatue == null)
                return false;
            SpecialItemDefinition item = holder.FindSpecialItem(itemId);
            return item != null && item.Pool != null && item.AcceptsStatue(currentStatue);
        }

        private bool CanRefreshEventKeys()
        {
            return holder != null && !string.IsNullOrWhiteSpace(holder.EventKeyUrl);
        }

        private void ShowInventory()
        {
            if (!IsOpen || inventoryPanel.IsVisible || exchangePanel.IsVisible || (materialPanel != null && materialPanel.IsVisible))
                return;

            savedPanelHeight = panel.sizeDelta.y;
            panel.sizeDelta = new Vector2(PanelWidth, Mathf.Max(savedPanelHeight, InventoryPanel.PreferredHeight));
            holder.PruneExpiredEventKeys();
            inventoryPanel.Show();
            ClearSelection();
        }

        private void HideInventory()
        {
            HideInventoryPanel();
            ClearSelection();
            Refresh();
        }

        private void HideInventoryPanel()
        {
            if (inventoryPanel == null || !inventoryPanel.IsVisible)
                return;

            inventoryPanel.Hide();
            panel.sizeDelta = new Vector2(PanelWidth, savedPanelHeight);
        }

        private void ResetInventoryState()
        {
            HideInventoryPanel();
        }

        private void DoUseSpecialItem(string itemId)
        {
            if (!IsOpen)
                return;

            SpecialItemDefinition item = holder.FindSpecialItem(itemId);
            if (item == null)
            {
                inventoryPanel.SetMessage(Texts.T("Nieznany przedmiot."));
                return;
            }

            double now = Time.realtimeSinceStartupAsDouble;
            SessionPullResult result = session.UseSpecialItem(SpecialItemConfigFactory.FromItem(item, currentStatue), now);
            if (result.Status == PullStatus.Busy)
                return;

            if (result.Success)
            {
                inventoryPanel.SetMessage(item.DisplayName + ": " + MaterialPanel.FormatResult(result.Outcomes));
                BeginReveal(result, true, true);
                holder.NotifyChanged();
            }
            else
            {
                inventoryPanel.SetMessage(result.Message);
            }

            inventoryPanel.Refresh();
        }

        private void DoRefreshEventKeys()
        {
            if (!CanRefreshEventKeys())
                return;
            inventoryPanel.SetMessage(Texts.T("Pobieram klucze z serwera…"));
            holder.RefreshEventKeys();
        }

        private void OnEventKeysRefreshedForWindow(bool ok, int added, string message)
        {
            if (!IsOpen || inventoryPanel == null)
                return;

            inventoryPanel.SetMessage(ok
                ? Texts.F("Klucze pobrane (nowe lub przedłużone: {0}).", added)
                : Texts.F("Nie udało się pobrać kluczy: {0}", message));
            inventoryPanel.Refresh();
        }

        // --- Materiały z potworów ---

        private void ShowMaterials()
        {
            if (!IsOpen || !session.HasMaterials || materialPanel.IsVisible || inventoryPanel.IsVisible)
                return;

            savedPanelHeight = panel.sizeDelta.y;
            panel.sizeDelta = new Vector2(PanelWidth, Mathf.Max(savedPanelHeight, MaterialPanel.PreferredHeight));
            materialPanel.Show(session.MaterialConfig.StatueName);
            materialError = string.Empty;
            ClearSelection();
            RefreshMaterials();
        }

        private void HideMaterials()
        {
            HideMaterialPanel();
            ClearSelection();
            Refresh();
        }

        // Chowa nakładkę i przywraca wysokość panelu sprzed jej pokazania.
        private void HideMaterialPanel()
        {
            if (materialPanel == null || !materialPanel.IsVisible)
                return;

            materialPanel.Hide();
            panel.sizeDelta = new Vector2(PanelWidth, savedPanelHeight);
        }

        private void ResetMaterialState()
        {
            selectedMaterials.Clear();
            lastMaterialsOk = null;
            materialError = string.Empty;
            HideMaterialPanel();
        }

        // Dołóż albo odejmij sztukę materiału. Zmiana przechodzi tylko wtedy, gdy widok na nią pozwala
        // (jest w kieszeni, jest miejsce na sztuki i na rodzaj).
        private void OnChangeMaterial(string materialId, int delta)
        {
            if (!IsOpen || !session.HasMaterials)
                return;

            MaterialView view = session.BuildMaterialView(selectedMaterials);
            foreach (MaterialSlotView slot in view.Slots)
            {
                if (slot.MaterialId != materialId)
                    continue;

                if ((delta > 0 && slot.CanIncrease) || (delta < 0 && slot.CanDecrease))
                    SetMaterialCount(materialId, slot.Count + delta);
                break;
            }

            materialError = string.Empty;
            ClearSelection();
            RefreshMaterials();
        }

        private void SetMaterialCount(string materialId, int count)
        {
            for (int i = 0; i < selectedMaterials.Count; i++)
            {
                if (selectedMaterials[i].MaterialId != materialId)
                    continue;

                if (count < 1)
                    selectedMaterials.RemoveAt(i);
                else
                    selectedMaterials[i] = new MaterialStack(materialId, count);
                return;
            }

            if (count >= 1)
                selectedMaterials.Add(new MaterialStack(materialId, count));
        }

        private void DoUseMaterials()
        {
            RunMaterials(false);
        }

        private void DoRepeatMaterials()
        {
            RunMaterials(true);
        }

        private void RunMaterials(bool repeat)
        {
            if (!IsOpen || !session.HasMaterials)
                return;

            double now = Time.realtimeSinceStartupAsDouble;
            SessionPullResult result = repeat
                ? session.RepeatMaterials(now)
                : session.UseMaterials(new List<MaterialStack>(selectedMaterials), now);

            // Powtórzone kliknięcie w czasie odczekania: nic się nie dzieje i niczego nie pokazujemy.
            if (result.Status == PullStatus.Busy)
                return;

            if (result.Success)
            {
                lastMaterialsOk = result;
                materialError = string.Empty;
                selectedMaterials.Clear();
                rememberedMaterials[session.MaterialConfig.StatueId] = new List<MaterialStack>(session.LastMaterials);
                BeginReveal(result, true);
                holder.NotifyChanged();
            }
            else
            {
                materialError = result.Message;
            }

            ClearSelection();
            Refresh();
        }

        private void RefreshMaterials()
        {
            if (!IsOpen || !session.HasMaterials)
                return;

            MaterialView view = session.BuildMaterialView(selectedMaterials);
            MaterialView repeatView = session.LastMaterials.Count > 0
                ? session.BuildMaterialView(session.LastMaterials)
                : null;
            string result = lastMaterialsOk == null
                ? "<color=#9AA0AA>" + Texts.T("Tu pojawi się wynik użycia materiałów.") + "</color>"
                : MaterialPanel.FormatResult(lastMaterialsOk.Outcomes);
            materialPanel.Refresh(view, repeatView, result, materialError);
        }

        private void OnHolderChanged()
        {
            Refresh();
        }

        // Zabiera zaznaczenie z klikniętego przycisku, żeby Enter (zatwierdzenie w UI) nie wcisnął go drugi raz.
        private static void ClearSelection()
        {
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(null);
        }

        // --- Odświeżanie treści ---

        // „Wiosna”, gdy katalog zna porę; w przeciwnym razie „pora A”.
        private string SeasonLabel(string seasonId)
        {
            string name = holder != null ? holder.SeasonName(seasonId) : seasonId;
            return name == seasonId ? Texts.F("pora {0}", seasonId) : name;
        }

        private void Refresh()
        {
            if (!IsOpen)
                return;

            StatueView view = session.BuildView();

            titleText.text = view.StatueName;
            string season = string.IsNullOrEmpty(view.SeasonId) ? string.Empty : "  •  " + SeasonLabel(view.SeasonId);
            subtitleText.text = Texts.F("Pula: {0}", view.PoolName) + season + RateUpSubtitle(view);
            balanceText.text = Texts.T("Saldo:") + " <b>" + view.Currency.Format(view.Tokens) + "</b>";
            costText.text = Texts.F("Koszt: {0} za próbę  •  ×{1} = {2}", view.Currency.Format(view.CostSingle),
                view.MultiCount, view.Currency.Format(view.CostMulti));

            guaranteeBanner.gameObject.SetActive(view.GuaranteeEnabled);
            if (view.GuaranteeEnabled)
            {
                guaranteeText.text = view.GuaranteeText;
                guaranteeBanner.color = view.NextPullGuaranteed ? BannerActiveColor : BannerIdleColor;
            }

            headerGuarantee.gameObject.SetActive(view.GuaranteeEnabled);
            headerGuarantee.color = view.NextPullGuaranteed ? GuaranteeGold : MutedColor;

            for (int i = 0; i < rows.Count && i < view.Rows.Count; i++)
                RefreshRow(rows[i], view.Rows[i], view);

            singleButton.interactable = view.CanPullSingle;
            singleLabel.text = Texts.T("Losuj ×1") + "\n" + view.Currency.Format(view.CostSingle);
            multiButton.interactable = view.CanPullMulti;
            multiLabel.text = Texts.F("Losuj ×{0}", view.MultiCount) + "\n" + view.Currency.Format(view.CostMulti);

            RefreshResult();
            RefreshMessage(view);

            bannerText.text = BannerLine(view);

            if (materialPanel != null && materialPanel.IsVisible)
                RefreshMaterials();

            if (exchangePanel != null && exchangePanel.IsVisible)
                RefreshExchange();

            if (inventoryPanel != null && inventoryPanel.IsVisible)
                inventoryPanel.Refresh();
        }

        // Linia o banerze: nazwa i (gdy baner daje punkty) liczba punktów.
        private static string BannerLine(StatueView view)
        {
            if (string.IsNullOrEmpty(view.BannerName))
                return string.Empty;

            string line = Texts.T("Baner:") + " <b>" + view.BannerName + "</b>";
            if (view.PointsPerPull > 0)
                line += "  •  " + Texts.F("punkty: <b>{0}</b>  (+{1} za próbę)", view.BannerPoints, view.PointsPerPull);
            return line;
        }

        private void RefreshRow(RowUi row, StatueRowView data, StatueView view)
        {
            // Przy podbitej szansie (miękka gwarancja) pokazujemy szansę obowiązującą w następnej próbie.
            row.chance.text = view.NextPullGuaranteed ? data.NormalPercentText : data.CurrentPercentText;

            bool dim = view.NextPullGuaranteed && !data.EligibleForGuarantee;
            row.background.color = dim ? Dim(RowColor) : RowColor;
            row.name.color = dim ? Dim(row.rarityColor) : row.rarityColor;
            row.amount.color = dim ? Dim(Color.white) : Color.white;
            row.chance.color = dim ? Dim(MutedColor) : Color.white;
            row.icon.color = dim ? Dim(Color.white) : Color.white;
            row.frame.color = dim ? Dim(row.frameColor) : row.frameColor;

            row.guarantee.gameObject.SetActive(view.GuaranteeEnabled);
            if (view.GuaranteeEnabled)
            {
                row.guarantee.text = data.EligibleForGuarantee ? data.GuaranteedPercentText : "—";
                row.guarantee.color = view.NextPullGuaranteed && data.EligibleForGuarantee ? GuaranteeGold : MutedColor;
            }
        }

        // Krótki dopisek do podtytułu: poziom Ognika i mnożnik ilości (tylko gdy coś jest zmienione).
        private static string RateUpSubtitle(StatueView view)
        {
            string text = string.Empty;
            if (view.RateUps.Count > 0)
                text += "  •  " + view.LevelCaption;
            if (view.QuantityMultiplier > 1)
                text += "  •  " + Texts.F("ilość ×{0}", view.QuantityMultiplier);
            return text;
        }

        private static Color Dim(Color color)
        {
            return new Color(color.r, color.g, color.b, color.a * 0.4f);
        }

        private void RefreshResult()
        {
            if (lastOk == null)
            {
                resultLabel.text = Texts.T("Ostatni wynik");
                resultText.text = "<color=#9AA0AA>" + Texts.T("Tu pojawi się wynik losowania.") + "</color>";
                return;
            }

            int pulls = lastOk.Outcomes.Count;
            int visible = shownCount >= pulls ? pulls : Math.Max(0, shownCount);
            int draws = 0;
            foreach (PullOutcome outcome in lastOk.Outcomes)
            {
                if (!outcome.IsBonus)
                    draws++;
            }
            resultLabel.text = draws > 1 ? Texts.F("Ostatni wynik (seria ×{0})", draws) : Texts.T("Ostatni wynik");
            if (visible < pulls)
                resultLabel.text += "  " + visible + "/" + pulls;

            // W trakcie odsłaniania pokazujemy tylko nagrody, które już wyleciały.
            if (visible == 0)
            {
                resultText.text = "<color=#9AA0AA>" + Texts.T("Losowanie…") + "</color>";
                return;
            }

            IReadOnlyList<PullOutcome> shown = lastOk.Outcomes;
            if (visible < pulls)
            {
                var part = new List<PullOutcome>(visible);
                for (int i = 0; i < visible; i++)
                    part.Add(lastOk.Outcomes[i]);
                shown = part;
            }

            var text = new StringBuilder();
            foreach (RewardTally tally in OutcomeSummary.Group(shown))
            {
                if (text.Length > 0)
                    text.Append('\n');

                text.Append("<color=").Append(RarityColors.Hex(tally.Rarity)).Append('>')
                    .Append(tally.RewardName).Append("</color>   +").Append(tally.TotalAmount);

                if (draws > 1)
                    text.Append("   (").Append(tally.Count).Append(' ')
                        .Append(PolishText.Plural(tally.Count, "raz", "razy", "razy")).Append(')');

                if (tally.GuaranteedCount > 0)
                    text.Append("   <color=#FFD35A>" + Texts.T("gwarancja") + "</color>");

                if (tally.BonusCount > 0)
                    text.Append("   <color=#8CF2A0>" + Texts.T("bonus pory") + "</color>");
            }
            resultText.text = text.ToString();
        }

        // --- Oprawa losowania ---

        // Stan gracza jest już zmieniony i zapisany; tu tylko rozkładamy pokazywanie wyników w czasie i dajemy znać grze.
        private void BeginReveal(SessionPullResult result, bool fromMaterials, bool fromSpecialItem = false)
        {
            RevealDirector director = StatueEvents.Director;
            director.Timings = revealEnabled
                ? new RevealTimings(firstRewardDelay, rewardInterval, rarePause, maxRevealSeconds, highlightFrom)
                : RevealTimings.Instant;

            PullConfig config = session.Config;
            director.Begin(config.StatueId, config.StatueName, config.SeasonId, fromMaterials, result, fromSpecialItem);
        }

        private void OnPullStartedForWindow(PullStartedInfo info)
        {
            if (info.FromMaterials)
                return;

            shownCount = 0;
            if (IsOpen)
                RefreshResult();
        }

        private void OnRewardRevealedForWindow(RewardRevealedInfo info)
        {
            if (!info.FromMaterials)
            {
                shownCount = info.Index + 1;
                if (IsOpen)
                    RefreshResult();
            }

            // Pominięte nagrody (zamknięcie okna, kolejna seria) nie dostają efektu.
            if (revealEnabled && spawnEffects && !info.Skipped)
                SpawnEffect(info);
        }

        private void OnPullFinishedForWindow(PullFinishedInfo info)
        {
            if (info.FromMaterials)
                return;

            shownCount = int.MaxValue;
            if (IsOpen)
                RefreshResult();
        }

        private void SpawnEffect(RewardRevealedInfo info)
        {
            Sprite icon = null;
            RewardDefinition reward;
            if (lookup != null && lookup.TryGet(info.RewardId, out reward) && reward != null)
                icon = reward.Icon;

            RewardFlyEffect prefab = effectPrefabOverride != null ? effectPrefabOverride : flyEffectPrefab;
            Sprite frame = rarityFrames != null ? rarityFrames.For(info.Rarity) : null;
            bool tintFrame = rarityFrames != null && rarityFrames.TintWithRarityColor;
            RewardFlyEffect.Spawn(prefab, effectOrigin, info, icon, RarityColors.For(info.Rarity), frame, tintFrame);
        }

        private void RefreshMessage(StatueView view)
        {
            if (!string.IsNullOrEmpty(errorMessage))
            {
                messageText.text = errorMessage;
                messageText.color = ErrorColor;
            }
            else if (!view.PoolValid)
            {
                messageText.text = view.PoolMessage;
                messageText.color = ErrorColor;
            }
            else if (!view.CanPullSingle)
            {
                messageText.text = view.SingleBlockedReason;
                messageText.color = WarnColor;
            }
            else if (!view.CanPullMulti)
            {
                messageText.text = "×" + view.MultiCount + ": " + view.MultiBlockedReason;
                messageText.color = MutedColor;
            }
            else
            {
                messageText.text = string.Empty;
            }
        }

        // --- Budowa interfejsu ---

        // Mały obrazek (portret, ikona pory, obrazek banera). Zachowuje proporcje i nie blokuje klikania.
        private static Image CreateArtImage(string name, Transform parent)
        {
            Image image = UiBuilder.CreateImage(name, parent, Color.white, null, false);
            image.preserveAspect = true;
            image.gameObject.SetActive(false);
            return image;
        }

        // Własne tło okna i portret statuy. Bez nich wracamy do wspólnego wyglądu z komponentu okna.
        private void ApplyStatueArt(StatueDefinition statue)
        {
            Sprite background = statue.WindowBackground;
            UiBuilder.SetSprite(panelImage, background != null ? background : panelSprite);
            panelImage.color = background != null ? Color.white : PanelColor;

            Sprite portrait = statue.Portrait;
            if (portrait == null && statue.BasePool != null)
                portrait = statue.BasePool.Icon;
            UiBuilder.SetSprite(portraitImage, portrait);
        }

        // Aktywny baner tej statuy (definicja z grafiką) albo null.
        private BannerDefinition ActiveBanner()
        {
            if (currentStatue == null || holder == null)
                return null;

            string activeId = holder.ActiveBannerIdFor(currentStatue);
            if (string.IsNullOrEmpty(activeId))
                return null;

            foreach (BannerDefinition banner in currentStatue.Banners)
            {
                if (banner != null && banner.Id == activeId)
                    return banner;
            }
            return null;
        }

        private void BuildStaticUi()
        {
            Font usedFont = font != null ? font : UiBuilder.DefaultFont();
            Canvas canvas = UiBuilder.CreateCanvas("StatueWindowCanvas", transform, 100);

            // Podpowiedź przy statui (widoczna, gdy okno jest zamknięte).
            Image promptBackground = UiBuilder.CreateImage("Podpowiedz", canvas.transform,
                new Color(0f, 0f, 0f, 0.7f), null, false);
            RectTransform promptRect = promptBackground.rectTransform;
            promptRect.anchorMin = new Vector2(0.5f, 0f);
            promptRect.anchorMax = new Vector2(0.5f, 0f);
            promptRect.pivot = new Vector2(0.5f, 0f);
            promptRect.anchoredPosition = new Vector2(0f, 90f);
            promptRect.sizeDelta = new Vector2(640f, 60f);
            promptText = UiBuilder.CreateText("Tekst", promptBackground.transform, string.Empty, 28, Color.white,
                TextAnchor.MiddleCenter, usedFont);
            UiBuilder.Stretch(promptText.rectTransform, 8f, 4f, 8f, 4f);
            promptRoot = promptBackground.gameObject;
            promptRoot.SetActive(false);

            // Przyciemnione tło na cały ekran blokuje klikanie w świat pod oknem.
            Image dim = UiBuilder.CreateImage("Tlo", canvas.transform, new Color(0f, 0f, 0f, 0.55f), null, true);
            UiBuilder.Stretch(dim.rectTransform, 0f, 0f, 0f, 0f);
            root = dim.gameObject;

            panelImage = UiBuilder.CreateImage("Panel", root.transform, PanelColor, panelSprite, true);
            panel = panelImage.rectTransform;
            panel.anchorMin = new Vector2(0.5f, 0.5f);
            panel.anchorMax = new Vector2(0.5f, 0.5f);
            panel.pivot = new Vector2(0.5f, 0.5f);
            panel.anchoredPosition = Vector2.zero;
            panel.sizeDelta = new Vector2(PanelWidth, 800f);

            titleText = UiBuilder.CreateText("Tytul", panel, string.Empty, 38, Color.white,
                TextAnchor.MiddleCenter, usedFont);
            titleText.fontStyle = FontStyle.Bold;
            subtitleText = UiBuilder.CreateText("Podtytul", panel, string.Empty, 20, MutedColor,
                TextAnchor.MiddleCenter, usedFont);
            balanceText = UiBuilder.CreateText("Saldo", panel, string.Empty, 26, new Color(1f, 0.90f, 0.55f),
                TextAnchor.MiddleLeft, usedFont);
            costText = UiBuilder.CreateText("Koszt", panel, string.Empty, 22, Color.white,
                TextAnchor.MiddleRight, usedFont);

            guaranteeBanner = UiBuilder.CreateImage("Gwarancja", panel, BannerIdleColor, null, false);
            guaranteeText = UiBuilder.CreateText("Tekst", guaranteeBanner.transform, string.Empty, 20, Color.white,
                TextAnchor.MiddleCenter, usedFont);
            UiBuilder.Stretch(guaranteeText.rectTransform, 12f, 4f, 12f, 4f);

            headerRow = UiBuilder.CreateRect("Naglowek", panel);
            headerName = UiBuilder.CreateText("Nagroda", headerRow, "Nagroda", 18, MutedColor, TextAnchor.MiddleLeft, usedFont);
            headerAmount = UiBuilder.CreateText("Ilosc", headerRow, "Ilość", 18, MutedColor, TextAnchor.MiddleCenter, usedFont);
            headerChance = UiBuilder.CreateText("Szansa", headerRow, "Szansa", 18, MutedColor, TextAnchor.MiddleCenter, usedFont);
            headerGuarantee = UiBuilder.CreateText("Gwarancja", headerRow, "W gwarancji", 18, MutedColor,
                TextAnchor.MiddleCenter, usedFont);
            UiBuilder.PlaceTopLeft(headerName.rectTransform, ColName, 0f, ColNameWidth, 28f);
            UiBuilder.PlaceTopLeft(headerAmount.rectTransform, ColAmount, 0f, ColAmountWidth, 28f);
            UiBuilder.PlaceTopLeft(headerChance.rectTransform, ColChance, 0f, ColChanceWidth, 28f);
            UiBuilder.PlaceTopLeft(headerGuarantee.rectTransform, ColGuarantee, 0f, ColGuaranteeWidth, 28f);

            // Lista nagród w przewijanym oknie (kółko myszy), żeby długa pula nie wyszła poza panel.
            Image scrollImage = UiBuilder.CreateImage("ListaNagrod", panel, ViewportColor, null, true);
            scrollRoot = scrollImage.rectTransform;
            RectTransform viewport = UiBuilder.CreateRect("Okno", scrollRoot);
            UiBuilder.Stretch(viewport, 0f, 0f, 0f, 0f);
            viewport.gameObject.AddComponent<RectMask2D>();
            rowsContent = UiBuilder.CreateRect("Zawartosc", viewport);
            UiBuilder.PlaceTopLeft(rowsContent, 0f, 0f, PanelWidth - 2f * Pad, 10f);

            scrollRect = scrollRoot.gameObject.AddComponent<ScrollRect>();
            scrollRect.viewport = viewport;
            scrollRect.content = rowsContent;
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            scrollRect.scrollSensitivity = 30f;

            resultLabel = UiBuilder.CreateText("WynikEtykieta", panel, "Ostatni wynik", 20, MutedColor,
                TextAnchor.MiddleLeft, usedFont);
            resultText = UiBuilder.CreateText("Wynik", panel, string.Empty, 22, Color.white,
                TextAnchor.UpperLeft, usedFont);
            messageText = UiBuilder.CreateText("Komunikat", panel, string.Empty, 18, ErrorColor,
                TextAnchor.UpperLeft, usedFont);

            singleButton = UiBuilder.CreateButton("PrzyciskX1", panel, "Losuj ×1", 22, new Color(0.20f, 0.52f, 0.85f),
                buttonSprite, usedFont, () => DoPull(false), out singleLabel);
            multiButton = UiBuilder.CreateButton("PrzyciskX10", panel, "Losuj ×10", 22, new Color(0.55f, 0.35f, 0.85f),
                buttonSprite, usedFont, () => DoPull(true), out multiLabel);
            Text closeLabel;
            closeButton = UiBuilder.CreateButton("PrzyciskZamknij", panel, "Zamknij (Esc)", 22,
                new Color(0.36f, 0.38f, 0.44f), buttonSprite, usedFont, Close, out closeLabel);

            Text materialsLabel;
            materialsButton = UiBuilder.CreateButton("PrzyciskMaterialy", panel, "Materiały", 22,
                new Color(0.25f, 0.55f, 0.42f), buttonSprite, usedFont, ShowMaterials, out materialsLabel);

            bannerText = UiBuilder.CreateText("Baner", panel, string.Empty, 20, new Color(1f, 0.90f, 0.55f),
                TextAnchor.MiddleLeft, usedFont);
            Text exchangeLabel;
            exchangeButton = UiBuilder.CreateButton("PrzyciskWymiana", panel, "Wymiana", 20,
                new Color(0.25f, 0.55f, 0.42f), buttonSprite, usedFont, ShowExchange, out exchangeLabel);

            Text inventoryLabel;
            inventoryButton = UiBuilder.CreateButton("PrzyciskEkwipunek", panel, "Ekwipunek", 20,
                new Color(0.30f, 0.38f, 0.55f), buttonSprite, usedFont, ShowInventory, out inventoryLabel);

            portraitImage = CreateArtImage("Portret", panel);
            seasonIconImage = CreateArtImage("IkonaPory", panel);
            currencyIconImage = CreateArtImage("IkonaWaluty", panel);
            bannerArtImage = CreateArtImage("ObrazekBanera", panel);

            // Nakładki muszą powstać jako ostatnie, żeby były rysowane na wierzchu całego panelu.
            materialPanel = new MaterialPanel(panel, usedFont, buttonSprite, rowSprite, OnChangeMaterial, DoUseMaterials,
                DoRepeatMaterials, HideMaterials);
            exchangePanel = new ExchangePanel(panel, usedFont, buttonSprite, rowSprite, DoExchange, HideExchange);
            inventoryPanel = new InventoryPanel(panel, usedFont, buttonSprite, rowSprite, BuildInventoryRows, InventoryIcon,
                CanUseSpecialItem, DoUseSpecialItem, DoRefreshEventKeys, CanRefreshEventKeys, HideInventory);

            root.SetActive(false);
        }

        // Wiersze zależą od puli konkretnej statuy, więc budujemy je przy każdym otwarciu.
        private void BuildRows(StatueView view)
        {
            for (int i = rowsContent.childCount - 1; i >= 0; i--)
            {
                GameObject old = rowsContent.GetChild(i).gameObject;
                old.SetActive(false);
                Destroy(old);
            }
            rows.Clear();

            Font usedFont = font != null ? font : UiBuilder.DefaultFont();
            float innerWidth = PanelWidth - 2f * Pad;

            for (int i = 0; i < view.Rows.Count; i++)
            {
                StatueRowView data = view.Rows[i];
                Color rarityColor = RarityColors.For(data.Rarity);

                Image background = UiBuilder.CreateImage("Wiersz " + (i + 1), rowsContent, RowColor, rowSprite, false);
                UiBuilder.PlaceTopLeft(background.rectTransform, 0f, i * (RowHeight + RowGap), innerWidth, RowHeight);

                Image bar = UiBuilder.CreateImage("Rzadkosc", background.transform, rarityColor, null, false);
                UiBuilder.PlaceTopLeft(bar.rectTransform, 0f, 0f, 6f, RowHeight);

                Image icon = UiBuilder.CreateImage("Ikona", background.transform, Color.white, null, false);
                icon.preserveAspect = true;
                UiBuilder.PlaceTopLeft(icon.rectTransform, 14f, 2f, RowHeight - 4f, RowHeight - 4f);
                Sprite sprite = lookup != null ? lookup.IconOf(data.RewardId) : null;
                if (sprite != null)
                    icon.sprite = sprite;
                else
                    icon.enabled = false;

                // Własna ramka rzadkości leży na ikonie. Bez zestawu ramek albo bez sprite'a dla tej rzadkości jej nie ma.
                Image frame = UiBuilder.CreateImage("Ramka", background.transform, Color.white, null, false);
                UiBuilder.PlaceTopLeft(frame.rectTransform, 14f, 2f, RowHeight - 4f, RowHeight - 4f);
                Sprite frameSprite = rarityFrames != null ? rarityFrames.For(data.Rarity) : null;
                Color frameColor = rarityFrames != null && rarityFrames.TintWithRarityColor ? rarityColor : Color.white;
                if (frameSprite != null)
                {
                    UiBuilder.SetSprite(frame, frameSprite);
                    frame.color = frameColor;
                }
                else
                {
                    frame.enabled = false;
                }

                string rowName = data.RateUpBonusPercent > 0
                    ? data.RewardName + "  <color=#8CF2A0>+" + data.RateUpBonusPercent + " %</color>"
                    : data.RewardName;
                Text name = UiBuilder.CreateText("Nazwa", background.transform, rowName, 22, rarityColor,
                    TextAnchor.MiddleLeft, usedFont);
                UiBuilder.PlaceTopLeft(name.rectTransform, ColName, 0f, ColNameWidth, RowHeight);

                Text amount = UiBuilder.CreateText("Ilosc", background.transform, "×" + data.Amount, 22, Color.white,
                    TextAnchor.MiddleCenter, usedFont);
                UiBuilder.PlaceTopLeft(amount.rectTransform, ColAmount, 0f, ColAmountWidth, RowHeight);

                Text chance = UiBuilder.CreateText("Szansa", background.transform, string.Empty, 22, Color.white,
                    TextAnchor.MiddleCenter, usedFont);
                UiBuilder.PlaceTopLeft(chance.rectTransform, ColChance, 0f, ColChanceWidth, RowHeight);

                Text guarantee = UiBuilder.CreateText("Gwarancja", background.transform, string.Empty, 22, MutedColor,
                    TextAnchor.MiddleCenter, usedFont);
                UiBuilder.PlaceTopLeft(guarantee.rectTransform, ColGuarantee, 0f, ColGuaranteeWidth, RowHeight);

                rows.Add(new RowUi
                {
                    background = background,
                    icon = icon,
                    frame = frame,
                    frameColor = frameColor,
                    name = name,
                    amount = amount,
                    chance = chance,
                    guarantee = guarantee,
                    rarityColor = rarityColor
                });
            }

            float contentHeight = Mathf.Max(RowHeight, view.Rows.Count * (RowHeight + RowGap) - RowGap);
            UiBuilder.PlaceTopLeft(rowsContent, 0f, 0f, innerWidth, contentHeight);
            scrollRect.verticalNormalizedPosition = 1f;
        }

        // Ustawia elementy jeden pod drugim i dopasowuje wysokość panelu. Wołane raz przy otwarciu.
        private void Layout(StatueView view)
        {
            float innerWidth = PanelWidth - 2f * Pad;
            float y = Pad;

            // Statua z materiałami ma w prawym górnym rogu przycisk „Materiały”; tytuł robi dla niego miejsce po obu stronach.
            bool hasMaterials = session != null && session.HasMaterials;
            bool hasPortrait = portraitImage.sprite != null;
            float titleSide = Mathf.Max(hasMaterials ? 170f : 0f, hasPortrait ? 62f : 0f);
            portraitImage.gameObject.SetActive(hasPortrait);
            if (hasPortrait)
                UiBuilder.PlaceTopLeft(portraitImage.rectTransform, Pad, y, 50f, 50f);
            UiBuilder.PlaceTopLeft(titleText.rectTransform, Pad + titleSide, y, innerWidth - 2f * titleSide, 50f);
            materialsButton.gameObject.SetActive(hasMaterials);
            if (hasMaterials)
                UiBuilder.PlaceTopLeft((RectTransform)materialsButton.transform, PanelWidth - Pad - 160f, y + 4f, 160f, 42f);
            y += 50f;
            UiBuilder.PlaceTopLeft(subtitleText.rectTransform, Pad, y, innerWidth - 170f, 28f);
            UiBuilder.PlaceTopLeft((RectTransform)inventoryButton.transform, PanelWidth - Pad - 160f, y - 2f, 160f, 32f);
            Sprite seasonIcon = string.IsNullOrEmpty(view.SeasonId) || holder == null || holder.Seasons == null
                ? null
                : holder.Seasons.IconOf(view.SeasonId);
            UiBuilder.SetSprite(seasonIconImage, seasonIcon);
            seasonIconImage.gameObject.SetActive(seasonIcon != null);
            if (seasonIcon != null)
                UiBuilder.PlaceTopLeft(seasonIconImage.rectTransform, Pad, y, 28f, 28f);
            y += 28f + 10f;

            // Ikona waluty (jeśli statua ją ma) stoi przed saldem, a napis przesuwa się w prawo.
            Sprite currencyIcon = currentStatue != null && currentStatue.Currency != null ? currentStatue.Currency.Icon : null;
            UiBuilder.SetSprite(currencyIconImage, currencyIcon);
            currencyIconImage.gameObject.SetActive(currencyIcon != null);
            float balanceShift = 0f;
            if (currencyIcon != null)
            {
                UiBuilder.PlaceTopLeft(currencyIconImage.rectTransform, Pad, y + 4f, 32f, 32f);
                balanceShift = 38f;
            }
            UiBuilder.PlaceTopLeft(balanceText.rectTransform, Pad + balanceShift, y, 400f - balanceShift, 40f);
            UiBuilder.PlaceTopLeft(costText.rectTransform, Pad + 400f, y, innerWidth - 400f, 40f);
            y += 40f + 8f;

            // Wiersz banera: nazwa i punkty, a gdy baner ma oferty wymiany, także przycisk „Wymiana”.
            bool hasBanner = !string.IsNullOrEmpty(view.BannerName);
            bool hasOffers = hasBanner && view.ExchangeOffers.Count > 0;
            bannerText.gameObject.SetActive(hasBanner);
            exchangeButton.gameObject.SetActive(hasOffers);
            BannerDefinition activeBanner = hasBanner ? ActiveBanner() : null;
            Sprite bannerArt = activeBanner != null ? activeBanner.BannerArt : null;
            UiBuilder.SetSprite(bannerArtImage, bannerArt);
            bannerArtImage.gameObject.SetActive(bannerArt != null);
            if (hasBanner)
            {
                // Z własnym obrazkiem wiersz banera jest wyższy, a tekst przesuwa się w prawo.
                float rowHeight = bannerArt != null ? 56f : 40f;
                float artSpace = bannerArt != null ? 108f : 0f;
                float buttonSpace = hasOffers ? 172f : 0f;
                if (bannerArt != null)
                    UiBuilder.PlaceTopLeft(bannerArtImage.rectTransform, Pad, y, 100f, rowHeight);
                UiBuilder.PlaceTopLeft(bannerText.rectTransform, Pad + artSpace, y, innerWidth - buttonSpace - artSpace, rowHeight);
                if (hasOffers)
                    UiBuilder.PlaceTopLeft((RectTransform)exchangeButton.transform, PanelWidth - Pad - 160f, y + (rowHeight - 40f) * 0.5f, 160f, 40f);
                y += rowHeight + 8f;
            }

            if (view.GuaranteeEnabled)
            {
                UiBuilder.PlaceTopLeft(guaranteeBanner.rectTransform, Pad, y, innerWidth, 60f);
                y += 60f + 8f;
            }

            UiBuilder.PlaceTopLeft(headerRow, Pad, y, innerWidth, 28f);
            y += 28f;

            float contentHeight = rowsContent.sizeDelta.y;
            float viewHeight = Mathf.Min(contentHeight, MaxRowsViewHeight);
            bool scrollable = contentHeight > MaxRowsViewHeight;
            headerName.text = scrollable ? Texts.T("Nagroda (przewiń kółkiem myszy)") : Texts.T("Nagroda");
            UiBuilder.PlaceTopLeft(scrollRoot, Pad, y, innerWidth, viewHeight);
            y += viewHeight + 8f;

            UiBuilder.PlaceTopLeft(resultLabel.rectTransform, Pad, y, innerWidth, 28f);
            y += 28f;
            UiBuilder.PlaceTopLeft(resultText.rectTransform, Pad, y, innerWidth, ResultHeight);
            y += ResultHeight + 8f;

            UiBuilder.PlaceTopLeft(messageText.rectTransform, Pad, y, innerWidth, MessageHeight);
            y += MessageHeight + 8f;

            const float gap = 12f;
            const float closeWidth = 188f;
            float actionWidth = (innerWidth - closeWidth - 2f * gap) / 2f;
            UiBuilder.PlaceTopLeft((RectTransform)singleButton.transform, Pad, y, actionWidth, ButtonHeight);
            UiBuilder.PlaceTopLeft((RectTransform)multiButton.transform, Pad + actionWidth + gap, y, actionWidth, ButtonHeight);
            UiBuilder.PlaceTopLeft((RectTransform)closeButton.transform, Pad + 2f * (actionWidth + gap), y, closeWidth, ButtonHeight);
            y += ButtonHeight + Pad;

            panel.sizeDelta = new Vector2(PanelWidth, y);
        }
    }
}
