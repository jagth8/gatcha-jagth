using System.Collections.Generic;
using UnityEngine;

namespace StatuaNagrod
{
    // Lista pór roku w kolejności, w jakiej następują po sobie. Tworzysz ją w Project:
    // prawy klik > Create > Statua Nagród > Katalog pór roku, potem przeciągasz do niej pory.
    // Katalog dodaje nazwy i kolory do ID pór; samo losowanie działa tylko na ID.
    [CreateAssetMenu(fileName = "Katalog_Por", menuName = "Statua Nagród/Katalog pór roku", order = 5)]
    public class SeasonCatalog : ScriptableObject
    {
        [Tooltip("Pory w kolejności następowania. Po ostatniej wraca pierwsza.")]
        [SerializeField] private List<SeasonDefinition> seasons = new List<SeasonDefinition>();

        public IReadOnlyList<SeasonDefinition> Seasons => seasons;

        // Pierwsza pora o takim ID. Puste ID, wpisy bez przypisanej pory i pory bez ID są pomijane.
        public SeasonDefinition FindById(string seasonId)
        {
            if (string.IsNullOrEmpty(seasonId))
                return null;

            foreach (SeasonDefinition season in seasons)
            {
                if (season != null && season.Id == seasonId)
                    return season;
            }
            return null;
        }

        public bool Contains(string seasonId)
        {
            return FindById(seasonId) != null;
        }

        // Nazwa pory dla gracza. Nieznane ID zwraca bez zmian (nic nie znika), puste daje pusty tekst.
        public string NameOf(string seasonId)
        {
            SeasonDefinition season = FindById(seasonId);
            return season != null ? season.DisplayName : (seasonId ?? string.Empty);
        }

        // Ikona pory albo null, gdy pora jej nie ma (albo ID jest nieznane).
        public Sprite IconOf(string seasonId)
        {
            SeasonDefinition season = FindById(seasonId);
            return season != null ? season.Icon : null;
        }

        public Color ColorOf(string seasonId, Color fallback)
        {
            SeasonDefinition season = FindById(seasonId);
            return season != null ? season.Color : fallback;
        }

        // ID wszystkich pór w kolejności, bez pustych i bez powtórzeń.
        public List<string> Ids()
        {
            var ids = new List<string>();
            foreach (SeasonDefinition season in seasons)
            {
                if (season == null || string.IsNullOrEmpty(season.Id) || ids.Contains(season.Id))
                    continue;
                ids.Add(season.Id);
            }
            return ids;
        }

        // ID pory, która następuje po podanej (po ostatniej wraca pierwsza).
        // Gdy podane ID jest puste albo nieznane, zwraca pierwszą porę; gdy katalog jest pusty, zwraca pusty tekst.
        public string NextId(string currentSeasonId)
        {
            List<string> ids = Ids();
            if (ids.Count == 0)
                return string.Empty;

            int index = string.IsNullOrEmpty(currentSeasonId) ? -1 : ids.IndexOf(currentSeasonId);
            return ids[(index + 1) % ids.Count];
        }

        // Okna kalendarza wszystkich pór (w kolejności katalogu) do SeasonScheduler.
        public List<SeasonWindow> Windows()
        {
            var result = new List<SeasonWindow>();
            foreach (SeasonDefinition season in seasons)
            {
                if (season != null && !string.IsNullOrEmpty(season.Id))
                    result.Add(new SeasonWindow(season.Id, season.Window));
            }
            return result;
        }

        // Mapa „baner -> pory” zbudowana z list banerów w porach.
        public SeasonBannerMap BannerMap()
        {
            var map = new SeasonBannerMap();
            foreach (SeasonDefinition season in seasons)
            {
                if (season == null || string.IsNullOrEmpty(season.Id))
                    continue;
                foreach (BannerDefinition banner in season.Banners)
                {
                    if (banner != null)
                        map.Add(season.Id, banner.Id);
                }
            }
            return map;
        }

        private void OnValidate()
        {
            var seen = new HashSet<string>();
            foreach (SeasonDefinition season in seasons)
            {
                if (season == null || string.IsNullOrEmpty(season.Id))
                    continue;
                if (!seen.Add(season.Id))
                    Debug.LogWarning($"Katalog pór „{name}”: powtórzone ID pory „{season.Id}”. Gra użyje pierwszej z nich.", this);
            }
        }
    }
}
