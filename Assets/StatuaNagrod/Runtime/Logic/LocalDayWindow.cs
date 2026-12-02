using System;
using System.Globalization;

namespace StatuaNagrod
{
    // Okno pory liczone po dniach według zegara gracza: zaczyna się o wybranej godzinie (domyślnie 7:00) pierwszego dnia
    // czasu lokalnego urządzenia i trwa podaną liczbę dni. Dla graczy w różnych strefach to różne chwile w UTC.
    public static class LocalDayWindow
    {
        public const string DateFormat = "yyyy-MM-dd";

        // dateText pusty = brak okna (nie błąd). Zła data = invalid. days <= 0 = okno bez końca.
        // Koniec to sekunda przed rozpoczęciem następnego dnia pory.
        public static DateWindow Create(string dateText, int days, int startHour, TimeZoneInfo zone, out bool invalid)
        {
            invalid = false;
            if (string.IsNullOrWhiteSpace(dateText))
                return DateWindow.Open;

            DateTime date;
            if (!DateTime.TryParseExact(dateText.Trim(), DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
            {
                invalid = true;
                return DateWindow.Open;
            }

            int hour = Math.Max(0, Math.Min(23, startHour));
            TimeZoneInfo tz = zone ?? TimeZoneInfo.Local;
            long start = ToUtcTicks(date.Date.AddHours(hour), tz);
            if (days <= 0)
                return DateWindow.FromTicks(true, start, false, 0);

            long end = ToUtcTicks(date.Date.AddDays(days).AddHours(hour), tz) - TimeSpan.TicksPerSecond;
            return DateWindow.FromTicks(true, start, true, end);
        }

        private static long ToUtcTicks(DateTime local, TimeZoneInfo zone)
        {
            DateTime unspecified = DateTime.SpecifyKind(local, DateTimeKind.Unspecified);
            if (zone.IsInvalidTime(unspecified))
                unspecified = unspecified.AddHours(1);
            return TimeZoneInfo.ConvertTimeToUtc(unspecified, zone).Ticks;
        }
    }
}
