using System.Collections.Generic;
using UnityEngine;

namespace StatuaNagrod
{
    // Jedna oferta wymiany: za tyle punktów banera gracz dostaje wybraną nagrodę.
    [System.Serializable]
    public class BannerExchangeOffer
    {
        public RewardDefinition reward;

        [Tooltip("Ile sztuk nagrody gracz dostaje za jedną wymianę.")]
        [Min(1)] public int amount = 1;

        [Tooltip("Ile punktów banera kosztuje jedna wymiana.")]
        [Min(1)] public int pointCost = 100;
    }

    // Banner: czasowa oferta statuy z wyróżnionymi nagrodami (jak „pickup” w grach gacha).
    // Tworzysz go w Project: prawy klik > Create > Statua Nagród > Banner. Statua wskazuje swoje bannery,
    // a gra wybiera aktywny przez PlayerStateHolder.SetActiveBanner("id"), tak jak porę roku.
    [CreateAssetMenu(fileName = "Banner_", menuName = "Statua Nagród/Banner", order = 5)]
    public class BannerDefinition : ScriptableObject
    {
        [Tooltip("Stałe ID banera, np. wiosenny_pickup. Trafia do zapisu gry, więc po starcie gry go nie zmieniaj.")]
        [SerializeField] private string id;

        [Tooltip("Nazwa pokazywana graczowi.")]
        [SerializeField] private string displayName;

        [Tooltip("Opis banera (widoczny w edytorze).")]
        [SerializeField, TextArea(2, 5)] private string description;

        [Tooltip("Własny obrazek banera (np. grafika z postacią). Pokazuje się w pasku banera w oknie statuy i w panelu wymiany. Puste = sam tekst.")]
        [SerializeField] private Sprite bannerArt;

        [Tooltip("Pula tego banera. Puste = zwykła pula statuy dla aktualnej pory.")]
        [SerializeField] private RewardPool pool;

        [Tooltip("Wyróżnione nagrody. Muszą być w puli banera (albo w puli statuy, gdy pole puli jest puste).")]
        [SerializeField] private List<RewardDefinition> featuredRewards = new List<RewardDefinition>();

        [Tooltip("Jaka część szansy na „rzadką lub lepszą” nagrodę przypada na wyróżnione (0-100). " +
                 "0 = baner nie zmienia szans. Wyróżnione dostają tylko tyle, żeby osiągnąć ten udział, nigdy mniej niż w puli.")]
        [SerializeField, Range(0, 100)] private int featuredSharePercent = 50;

        [Tooltip("Najniższa rzadkość, od której nagroda liczy się do udziału wyróżnionych.")]
        [SerializeField] private Rarity minRarity = Rarity.Rare;

        [Tooltip("Gwarancja 50/50: jeśli ostatnia taka nagroda nie była wyróżniona, następna na pewno będzie.")]
        [SerializeField] private bool guaranteeFeatured = true;

        [Tooltip("Ile punktów banera gracz dostaje za każdą próbę losowania za żetony. 0 = baner bez punktów i bez wymiany.")]
        [SerializeField, Min(0)] private int pointsPerPull = 1;

        [Tooltip("Za co gracz może wymienić punkty (np. wyróżniona nagroda za 300 punktów).")]
        [SerializeField] private List<BannerExchangeOffer> exchangeOffers = new List<BannerExchangeOffer>();

        [Tooltip("ID klucza eventowego z serwera, który odblokowuje ten baner. Puste = baner jest zawsze dostępny.")]
        [SerializeField] private string requiredEventKeyId;

        [Tooltip("Początek trwania banera (czas UTC, np. 2026-12-01T00:00:00Z). Puste = bez początku.")]
        [SerializeField] private string startUtc;

        [Tooltip("Koniec trwania banera (czas UTC, np. 2026-12-31T23:59:59Z). Puste = bez końca.")]
        [SerializeField] private string endUtc;

        public string StartUtc => startUtc ?? string.Empty;
        public string EndUtc => endUtc ?? string.Empty;

        // Okno z assetu (nieprawidłowe daty dają okno zawsze otwarte).
        public DateWindow Window
        {
            get
            {
                bool invalid;
                return DateWindow.Parse(startUtc, endUtc, out invalid);
            }
        }

        public bool IsInWindow(long nowUtcTicks)
        {
            return Window.IsOpenAt(nowUtcTicks);
        }

        public string RequiredEventKeyId => requiredEventKeyId ?? string.Empty;
        public int PointsPerPull => Mathf.Max(0, pointsPerPull);
        public IReadOnlyList<BannerExchangeOffer> ExchangeOffers => exchangeOffers;

        public string Id => id;
        public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? name : displayName;
        public string Description => description ?? string.Empty;
        public Sprite BannerArt => bannerArt;
        public RewardPool Pool => pool;
        public IReadOnlyList<RewardDefinition> FeaturedRewards => featuredRewards;
        public int FeaturedSharePercent => Mathf.Clamp(featuredSharePercent, 0, 100);
        public Rarity MinRarity => minRarity;
        public bool GuaranteeFeatured => guaranteeFeatured;

        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(id))
                Debug.LogWarning($"Banner „{name}”: brak ID. Wpisz stałe ID.", this);
        }
    }
}
