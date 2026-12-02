using System.Collections.Generic;

namespace StatuaNagrod
{
    // Pora roku razem z jej oknem czasowym (kalendarz). Okno bez żadnej granicy znaczy „pora nie ma kalendarza”.
    public struct SeasonWindow
    {
        public readonly string Id;
        public readonly DateWindow Window;

        public SeasonWindow(string id, DateWindow window)
        {
            Id = id;
            Window = window;
        }

        public bool HasCalendar { get { return Window.HasStart || Window.HasEnd; } }
    }

    // Wybiera aktywną porę: pora z otwartym oknem kalendarza wygrywa z ręcznym cyklem.
    public static class SeasonScheduler
    {
        // Wśród pór z kalendarzem otwartych w chwili nowUtcTicks wygrywa ta z późniejszym początkiem
        // (brak początku = najwcześniejsza); przy remisie pierwsza z listy. Gdy żadna nie jest otwarta,
        // zwraca porę z ręcznego cyklu (cycleSeasonId).
        public static string Resolve(IReadOnlyList<SeasonWindow> windows, string cycleSeasonId, long nowUtcTicks)
        {
            string cycle = cycleSeasonId ?? string.Empty;
            if (windows == null)
                return cycle;

            int best = -1;
            long bestStart = long.MinValue;
            for (int i = 0; i < windows.Count; i++)
            {
                SeasonWindow candidate = windows[i];
                if (string.IsNullOrEmpty(candidate.Id) || !candidate.HasCalendar || !candidate.Window.IsOpenAt(nowUtcTicks))
                    continue;

                long start = candidate.Window.HasStart ? candidate.Window.StartTicks : long.MinValue;
                if (best < 0 || start > bestStart)
                {
                    best = i;
                    bestStart = start;
                }
            }

            return best >= 0 ? windows[best].Id : cycle;
        }
    }
}
