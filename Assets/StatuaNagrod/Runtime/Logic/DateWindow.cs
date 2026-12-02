using System;
using System.Globalization;

namespace StatuaNagrod
{
    // Okno czasowe „od do” w UTC. Pusty początek albo koniec = brak granicy. Zły tekst daty albo koniec przed początkiem
    // to okno nieprawidłowe: wtedy jest zawsze otwarte (nic nie znika przez literówkę), a edytor ostrzega.
    public struct DateWindow
    {
        public const string Format = "yyyy-MM-ddTHH:mm:ssZ";

        private readonly bool hasStart;
        private readonly bool hasEnd;
        private readonly long startTicks;
        private readonly long endTicks;

        private DateWindow(bool hasStart, long startTicks, bool hasEnd, long endTicks)
        {
            this.hasStart = hasStart;
            this.startTicks = startTicks;
            this.hasEnd = hasEnd;
            this.endTicks = endTicks;
        }

        public bool HasStart { get { return hasStart; } }
        public bool HasEnd { get { return hasEnd; } }
        public long StartTicks { get { return startTicks; } }
        public long EndTicks { get { return endTicks; } }

        public static DateWindow Open { get { return new DateWindow(false, 0, false, 0); } }

        public static DateWindow FromTicks(bool hasStart, long startTicks, bool hasEnd, long endTicks)
        {
            return new DateWindow(hasStart, startTicks, hasEnd, endTicks);
        }

        public static DateWindow Parse(string startUtc, string endUtc, out bool invalid)
        {
            invalid = false;
            long start = 0;
            long end = 0;
            bool hasStart = !string.IsNullOrWhiteSpace(startUtc);
            bool hasEnd = !string.IsNullOrWhiteSpace(endUtc);

            if (hasStart && !TryParseTicks(startUtc, out start))
                invalid = true;
            if (hasEnd && !TryParseTicks(endUtc, out end))
                invalid = true;
            if (!invalid && hasStart && hasEnd && end < start)
                invalid = true;

            return invalid ? Open : new DateWindow(hasStart, start, hasEnd, end);
        }

        // Początek włącznie, koniec włącznie (do ostatniej sekundy podanej daty).
        public bool IsOpenAt(long nowUtcTicks)
        {
            if (hasStart && nowUtcTicks < startTicks)
                return false;
            if (hasEnd && nowUtcTicks > endTicks)
                return false;
            return true;
        }

        public static bool TryParseTicks(string text, out long ticks)
        {
            ticks = 0;
            if (string.IsNullOrWhiteSpace(text))
                return false;

            DateTime parsed;
            if (!DateTime.TryParseExact(text.Trim(), Format, CultureInfo.InvariantCulture,
                    DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out parsed))
                return false;

            ticks = parsed.Ticks;
            return true;
        }

        public static string ToText(long ticks)
        {
            return new DateTime(ticks, DateTimeKind.Utc).ToString(Format, CultureInfo.InvariantCulture);
        }
    }
}
