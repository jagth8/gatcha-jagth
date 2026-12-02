using UnityEngine;

namespace StatuaNagrod
{
    // Jedna pora roku, np. Wiosna. Tworzysz ją w Project: prawy klik > Create > Statua Nagród > Pora roku.
    // Statuy łączą się z porą przez jej ID (pole Season Id w slotach pór), więc nazwę, opis i kolor możesz zmieniać swobodnie.
    // Dodatkowa nagroda pory: po każdym udanym losowaniu statua rzuca na nią osobno.
    [System.Serializable]
    public class SeasonBonusDrop
    {
        public RewardDefinition reward;
        [Min(1)] public int amount = 1;
        [Range(0f, 100f)] public float chancePercent = 100f;
    }

    [CreateAssetMenu(fileName = "Pora_", menuName = "Statua Nagród/Pora roku", order = 4)]
    public class SeasonDefinition : ScriptableObject
    {
        [Tooltip("Stałe ID pory, np. A. Trafia do zapisu gry i do slotów pór w statuach, więc po starcie gry go nie zmieniaj.")]
        [SerializeField] private string id;

        [Tooltip("Nazwa pokazywana graczowi, np. Wiosna.")]
        [SerializeField] private string displayName;

        [Tooltip("Opis pory (klimat, potwory, rzeczy do zdobycia). Pokazuje się w edytorze.")]
        [SerializeField, TextArea(2, 5)] private string description;

        [Tooltip("Ikona pory pokazywana obok jej nazwy w oknie statuy i w HUD. Puste = sam tekst.")]
        [SerializeField] private Sprite icon;

        [Tooltip("Kolor pory w edytorze i w oknie gracza.")]
        [SerializeField] private Color color = Color.white;

        [Tooltip("Początek kalendarza pory (UTC, rrrr-MM-ddTHH:mm:ssZ). Puste = bez początku. Gdy pora ma kalendarz, włącza się sama w tym okresie.")]
        [SerializeField] private string startUtc;

        [Tooltip("Koniec kalendarza pory (UTC, rrrr-MM-ddTHH:mm:ssZ). Puste = bez końca.")]
        [SerializeField] private string endUtc;

        [Tooltip("Banery widoczne w tej porze. Baner bez przypisania do żadnej pory jest widoczny zawsze.")]
        [SerializeField] private System.Collections.Generic.List<BannerDefinition> banners = new System.Collections.Generic.List<BannerDefinition>();

        public System.Collections.Generic.IReadOnlyList<BannerDefinition> Banners => banners;

        [Tooltip("Dodatkowe nagrody, które w tej porze wypadają ze statuy po każdym losowaniu (poza zwykłą pulą).")]
        [SerializeField] private System.Collections.Generic.List<SeasonBonusDrop> bonusDrops = new System.Collections.Generic.List<SeasonBonusDrop>();

        public System.Collections.Generic.IReadOnlyList<SeasonBonusDrop> BonusDrops => bonusDrops;

        // Dropy w postaci do losowania; wpisy bez nagrody albo z szansą 0 są pomijane.
        public System.Collections.Generic.List<BonusDropSnapshot> BonusSnapshots()
        {
            var result = new System.Collections.Generic.List<BonusDropSnapshot>();
            foreach (SeasonBonusDrop drop in bonusDrops)
            {
                if (drop == null || drop.reward == null || string.IsNullOrEmpty(drop.reward.Id) || drop.chancePercent <= 0f)
                    continue;
                result.Add(new BonusDropSnapshot(drop.reward.Id, drop.reward.DisplayName, drop.reward.Rarity, drop.amount, drop.chancePercent));
            }
            return result;
        }

        [Tooltip("Pierwszy dzień pory (rrrr-MM-dd), liczony według zegara gracza. Dzień zaczyna się o godzinie z pola Day Start Hour. Puste = używane są daty UTC niżej.")]
        [SerializeField] private string startDate;

        [Tooltip("Ile dni trwa pora (czas rzeczywisty). 0 = bez końca.")]
        [SerializeField, Min(0)] private int durationDays;

        [Tooltip("Godzina (0-23) czasu lokalnego gracza, o której zaczyna się dzień pory. Domyślnie 7.")]
        [SerializeField, Range(0, 23)] private int dayStartHour = 7;

        public string StartDate => startDate ?? string.Empty;
        public int DurationDays => durationDays;
        public int DayStartHour => dayStartHour;
        public bool UsesLocalDays => !string.IsNullOrWhiteSpace(startDate);

        // Czy któraś z dat jest niepoprawna (zły format albo koniec przed początkiem).
        public bool HasInvalidWindow
        {
            get
            {
                bool invalid;
                if (UsesLocalDays)
                {
                    LocalDayWindow.Create(startDate, durationDays, dayStartHour, System.TimeZoneInfo.Local, out invalid);
                    return invalid;
                }
                DateWindow.Parse(startUtc, endUtc, out invalid);
                return invalid;
            }
        }

        public string StartUtc => startUtc ?? string.Empty;
        public string EndUtc => endUtc ?? string.Empty;

        // Okno kalendarza pory. Niepoprawne daty dają okno bez granic (pora bez kalendarza), a edytor ostrzega.
        public DateWindow Window
        {
            get
            {
                bool invalid;
                if (UsesLocalDays)
                    return LocalDayWindow.Create(startDate, durationDays, dayStartHour, System.TimeZoneInfo.Local, out invalid);
                return DateWindow.Parse(startUtc, endUtc, out invalid);
            }
        }

        public string Id => id;
        public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? name : displayName;
        public string Description => description ?? string.Empty;
        public Sprite Icon => icon;
        public Color Color => color;

        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(id))
                Debug.LogWarning($"Pora „{name}”: brak ID. Wpisz stałe ID, np. A.", this);
        }
    }
}
