using System;
using System.Collections.Generic;
using UnityEngine;

namespace StatuaNagrod
{
    // Pula przypisana do jednej pory roku. Pusta pula oznacza: używamy puli podstawowej.
    [Serializable]
    public class SeasonPoolSlot
    {
        [Tooltip("Tymczasowe ID pory (A-D). Nazwy pór dodasz później, ID zostają.")]
        public string seasonId;

        public RewardPool pool;
    }

    // Gwarancja rzadkiej nagrody. Samo działanie dojdzie w etapie B.
    [Serializable]
    public class GuaranteeSettings
    {
        public bool enabled = false;

        [Tooltip("N: po N-1 kolejnych nietrafieniach próba numer N przyznaje nagrodę rzadką lub lepszą.")]
        [Min(2)] public int threshold = 20;

        [Tooltip("Najniższa rzadkość, która liczy się jako trafienie (rzadka lub lepsza).")]
        public Rarity minRarity = Rarity.Rare;

        [Tooltip("Włączone: po kilku nietrafieniach z rzędu szansa na nagrodę rzadką lub lepszą zaczyna rosnąć, " +
                 "jeszcze zanim zadziała twarda gwarancja.")]
        public bool softEnabled = false;

        [Tooltip("Po ilu nietrafieniach z rzędu zaczyna rosnąć szansa. Musi być mniejsze niż N-1, inaczej twarda gwarancja ją wyprzedzi.")]
        [Min(1)] public int softStart = 10;

        [Tooltip("O ile punktów procentowych rośnie szansa na rzadką lub lepszą z każdym kolejnym nietrafieniem (np. 5 = o 5 punktów).")]
        [Range(0.01f, 100f)] public float softStepPercent = 5f;
    }

    // Jedna reguła zwiększonej szansy: ta nagroda dostaje więcej wagi z każdym poziomem.
    [Serializable]
    public class RateUpRule
    {
        public RewardDefinition reward;

        [Tooltip("O ile procent rośnie waga tej nagrody z każdym poziomem (np. 10: poziom 3 = waga razy 1,3).")]
        [Min(0)] public int percentPerLevel = 10;
    }

    // Zwiększona szansa wybranych nagród zależna od poziomu (np. rozwoju towarzysza). Poziom podaje gra (PullModifiers),
    // a ta sekcja mówi, KTÓRE nagrody i JAK mocno rosną. Dotyczy losowania za żetony.
    [Serializable]
    public class RateUpSettings
    {
        public bool enabled = false;

        [Tooltip("Twoja nazwa poziomu, np. imię towarzysza. Pokazuje się w oknie gracza i w Studio. Puste = „Poziom”.")]
        public string levelName = string.Empty;

        [Tooltip("Poziom powyżej tej wartości nie daje już większej szansy.")]
        [Min(1)] public int maxLevel = 10;

        public List<RateUpRule> rules = new List<RateUpRule>();
    }

    // Definicja statuy. Dane ustawiasz tutaj, a stan gracza (żetony, liczniki) jest zapisywany osobno.
    // Tworzysz ją w Project: prawy klik > Create > Statua Nagród > Statua.
    [CreateAssetMenu(fileName = "Statua_", menuName = "Statua Nagród/Statua", order = 2)]
    public class StatueDefinition : ScriptableObject
    {
        public static readonly string[] DefaultSeasonIds = { "A", "B", "C", "D" };

        // Tyle różnych materiałów można włożyć do statuy naraz (górna granica ustawienia „Maks. materiałów”).
        public const int MaxMaterialsLimit = 5;

        [Tooltip("Stałe ID statuy, np. statue_testowa. Trafia do zapisu, więc po starcie gry go nie zmieniaj.")]
        [SerializeField] private string id;

        [SerializeField] private string displayName;

        [Header("Grafika (opcjonalna)")]
        [Tooltip("Portret statuy obok tytułu okna. Puste = ikona puli (jeśli ją ma), a bez niej nic.")]
        [SerializeField] private Sprite portrait;

        [Tooltip("Tło okna tej statuy zamiast wspólnego „Panel Sprite” z komponentu okna. Puste = wspólne tło.")]
        [SerializeField] private Sprite windowBackground;

        [Header("Cost")]
        [Tooltip("Waluta, którą gracz płaci za losowanie (nazwa i ikona). Puste = żetony.")]
        [SerializeField] private CurrencyDefinition currency;
        [SerializeField, Min(1)] private int tokenCostPerPull = 1;
        [SerializeField, Min(2)] private int multiPullCount = 10;

        [Header("Pools")]
        [SerializeField] private RewardPool basePool;
        [Tooltip("Pula na każdą porę. Puste pole oznacza użycie puli podstawowej.")]
        [SerializeField] private List<SeasonPoolSlot> seasonPools = new List<SeasonPoolSlot>();

        [Tooltip("Bannery tej statuy (wyróżnione nagrody). Gra wybiera aktywny przez SetActiveBanner. Puste = brak bannerów.")]
        [SerializeField] private List<BannerDefinition> banners = new List<BannerDefinition>();

        [Header("Guarantee")]
        [SerializeField] private GuaranteeSettings guarantee = new GuaranteeSettings();

        [Header("Increased chance (rate-up)")]
        [SerializeField] private RateUpSettings rateUp = new RateUpSettings();

        [Header("Monster materials")]
        [Tooltip("Włączone: statua sama przyjmuje wszystkie materiały z projektu (lista poniżej uzupełnia się przy wejściu " +
                 "w Play, przy budowaniu i w oknie edytora). Wyłącz, żeby wybrać materiały ręcznie.")]
        [SerializeField] private bool acceptAllMaterials = true;

        [Tooltip("Materiały, które ta statua przyjmuje. Puste = statua nie ma okna materiałów.")]
        [SerializeField] private List<MaterialDefinition> acceptedMaterials = new List<MaterialDefinition>();

        [Tooltip("Ręcznie ustawione pule dla dokładnych zestawów materiałów. Wygrywają z pulą liczoną automatycznie.")]
        [SerializeField] private List<MaterialCombination> manualCombinations = new List<MaterialCombination>();

        [Tooltip("Ile różnych materiałów można włożyć naraz (1-5).")]
        [SerializeField, Range(1, MaxMaterialsLimit)] private int maxMaterials = MaxMaterialsLimit;

        [Tooltip("Ile sztuk wszystkich materiałów razem można włożyć naraz (np. 5 jednego albo po 5 z dwóch).")]
        [SerializeField, Min(1)] private int maxPieces = 10;

        [Tooltip("Ile losowań przypada na każdą włożoną sztukę materiału. Losowanie z materiałów jest darmowe.")]
        [SerializeField, Min(1)] private int drawsPerMaterial = 1;

        public string Id => id;
        public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? name : displayName;
        public Sprite Portrait => portrait;
        public Sprite WindowBackground => windowBackground;
        public CurrencyDefinition Currency => currency;
        public string CurrencyId => currency != null ? currency.Id : string.Empty;
        public CurrencyName CurrencyNames => currency != null ? currency.Names : CurrencyName.Tokens;
        public int TokenCostPerPull => tokenCostPerPull;
        public int MultiPullCount => multiPullCount;
        public int MultiPullCost => tokenCostPerPull * multiPullCount;
        public RewardPool BasePool => basePool;
        public IReadOnlyList<SeasonPoolSlot> SeasonPools => seasonPools;
        public IReadOnlyList<BannerDefinition> Banners => banners;
        public GuaranteeSettings Guarantee => guarantee;
        public RateUpSettings RateUp => rateUp;
        public bool AcceptAllMaterials => acceptAllMaterials;
        public IReadOnlyList<MaterialDefinition> AcceptedMaterials => acceptedMaterials;
        public IReadOnlyList<MaterialCombination> ManualCombinations => manualCombinations;
        public int MaxMaterials => Mathf.Clamp(maxMaterials, 1, MaxMaterialsLimit);
        public int MaxPieces => Mathf.Max(1, maxPieces);
        public int DrawsPerMaterial => Mathf.Max(1, drawsPerMaterial);

        // Czy statua przyjmuje jakiekolwiek materiały (wtedy okno gracza pokazuje przycisk „Materiały”).
        public bool AcceptsMaterials
        {
            get
            {
                if (acceptedMaterials == null)
                    return false;

                foreach (MaterialDefinition material in acceptedMaterials)
                {
                    if (material != null)
                        return true;
                }
                return false;
            }
        }

        // Baner o danym ID albo null (puste ID i nieznane ID = brak banera).
        public BannerDefinition GetBanner(string bannerId)
        {
            if (string.IsNullOrEmpty(bannerId) || banners == null)
                return null;

            foreach (BannerDefinition banner in banners)
            {
                if (banner != null && banner.Id == bannerId)
                    return banner;
            }
            return null;
        }

        // Zwraca pulę dla pory. Gdy slot pory jest pusty albo pula nie ma wpisów, zwraca pulę podstawową.
        public RewardPool GetPoolForSeason(string seasonId)
        {
            if (!string.IsNullOrEmpty(seasonId))
            {
                foreach (var slot in seasonPools)
                {
                    if (slot != null && slot.seasonId == seasonId && slot.pool != null && !slot.pool.IsEmpty)
                        return slot.pool;
                }
            }
            return basePool;
        }

        // Tworzy cztery sloty A-D, jeśli lista jest pusta.
        public void EnsureSeasonSlots()
        {
            if (seasonPools.Count > 0) return;
            foreach (var seasonId in DefaultSeasonIds)
                seasonPools.Add(new SeasonPoolSlot { seasonId = seasonId });
        }

        private void Reset()
        {
            EnsureSeasonSlots();
        }

        // Lekkie ostrzeżenia w Console. Pełna walidacja pojawi się w etapie C.
        private void OnValidate()
        {
            EnsureSeasonSlots();

            if (string.IsNullOrWhiteSpace(id))
                Debug.LogWarning($"Statua „{name}”: brak ID. Wpisz stałe ID, np. statue_testowa.", this);

            if (basePool == null)
                Debug.LogWarning($"Statua „{name}”: nie przypisano puli podstawowej.", this);

            var seen = new HashSet<string>();
            foreach (var slot in seasonPools)
            {
                if (slot == null) continue;
                if (!seen.Add(slot.seasonId ?? string.Empty))
                    Debug.LogWarning($"Statua „{name}”: powtórzone ID pory „{slot.seasonId}”.", this);
            }
        }
    }
}
