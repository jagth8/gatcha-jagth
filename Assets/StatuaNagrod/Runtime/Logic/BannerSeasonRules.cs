using System.Collections.Generic;

namespace StatuaNagrod
{
    // Które banery są przypisane do których pór: ID banera -> ID pór, w których baner jest widoczny.
    public sealed class SeasonBannerMap
    {
        private readonly Dictionary<string, HashSet<string>> seasonsByBanner = new Dictionary<string, HashSet<string>>();

        public void Add(string seasonId, string bannerId)
        {
            if (string.IsNullOrEmpty(seasonId) || string.IsNullOrEmpty(bannerId))
                return;

            HashSet<string> seasons;
            if (!seasonsByBanner.TryGetValue(bannerId, out seasons))
            {
                seasons = new HashSet<string>();
                seasonsByBanner[bannerId] = seasons;
            }
            seasons.Add(seasonId);
        }

        public bool IsAssigned(string bannerId)
        {
            return !string.IsNullOrEmpty(bannerId) && seasonsByBanner.ContainsKey(bannerId);
        }

        public bool IsInSeason(string bannerId, string seasonId)
        {
            HashSet<string> seasons;
            return !string.IsNullOrEmpty(bannerId) && seasonsByBanner.TryGetValue(bannerId, out seasons) && seasons.Contains(seasonId ?? string.Empty);
        }
    }

    public static class BannerSeasonRules
    {
        // Baner bez przypisania do żadnej pory jest widoczny zawsze. Przypisany jest widoczny tylko w swoich porach.
        public static bool IsVisible(string bannerId, string activeSeasonId, SeasonBannerMap map)
        {
            if (map == null || !map.IsAssigned(bannerId))
                return true;
            return map.IsInSeason(bannerId, activeSeasonId);
        }
    }
}
