using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;

namespace StatuaNagrod.EditorTools
{
    // Pole daty z kalendarzem (czas UTC): przycisk z aktualną datą, po kliknięciu siatka miesiąca, godzina i „Bez limitu”.
    // Wartość to tekst ISO (DateWindow.ToText) albo pusty tekst = bez limitu.
    internal static class StudioCalendarField
    {
        public static VisualElement Build(string label, string valueUtc, Action<string> onChanged, string defaultTime, bool dateOnly = false)
        {
            VisualElement root = StudioUi.Div("sn-gap-top");
            string value = valueUtc ?? string.Empty;
            if (dateOnly && value.Length == 10)
                value += "T12:00:00Z";
            DateTime shown = DateTime.UtcNow;
            long ticks;
            if (DateWindow.TryParseTicks(value, out ticks))
                shown = new DateTime(ticks, DateTimeKind.Utc);
            int viewYear = shown.Year;
            int viewMonth = shown.Month;
            string timeText = string.IsNullOrWhiteSpace(defaultTime) ? "00:00" : defaultTime;
            if (DateWindow.TryParseTicks(value, out ticks))
                timeText = new DateTime(ticks, DateTimeKind.Utc).ToString("HH:mm", CultureInfo.InvariantCulture);

            VisualElement header = StudioUi.Row();
            header.Add(StudioUi.Text(label, "sn-bold", "sn-gap-right"));
            Label current = StudioUi.Text(string.Empty, "sn-grow");
            header.Add(current);
            var toggle = new Button { text = Loc.T("Wybierz datę") };
            header.Add(toggle);
            var clear = new Button { text = Loc.T("Bez limitu") };
            header.Add(clear);
            root.Add(header);

            VisualElement panel = StudioUi.Div("sn-gap-top");
            panel.style.display = DisplayStyle.None;
            root.Add(panel);

            Action refreshLabel = () =>
            {
                long t;
                current.text = DateWindow.TryParseTicks(value, out t)
                    ? (dateOnly
                        ? new DateTime(t, DateTimeKind.Utc).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                        : new DateTime(t, DateTimeKind.Utc).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + " UTC")
                    : Loc.T("Bez limitu");
            };

            Action rebuildPanel = null;
            rebuildPanel = () =>
            {
                panel.Clear();

                VisualElement nav = StudioUi.Row();
                var previous = new Button(() =>
                {
                    DateTime d = new DateTime(viewYear, viewMonth, 1).AddMonths(-1);
                    viewYear = d.Year;
                    viewMonth = d.Month;
                    rebuildPanel();
                }) { text = "<" };
                nav.Add(previous);
                nav.Add(StudioUi.Text(viewYear.ToString("0000", CultureInfo.InvariantCulture) + "-" + viewMonth.ToString("00", CultureInfo.InvariantCulture), "sn-bold", "sn-grow"));
                var next = new Button(() =>
                {
                    DateTime d = new DateTime(viewYear, viewMonth, 1).AddMonths(1);
                    viewYear = d.Year;
                    viewMonth = d.Month;
                    rebuildPanel();
                }) { text = ">" };
                nav.Add(next);
                panel.Add(nav);

                string[] names =
                {
                    Loc.T("Pn"), Loc.T("Wt"), Loc.T("Śr"), Loc.T("Cz"), Loc.T("Pt"), Loc.T("So"), Loc.T("Nd")
                };
                VisualElement weekdays = StudioUi.Row();
                foreach (string name in names)
                {
                    Label weekday = StudioUi.Text(name, "sn-muted");
                    weekday.style.width = 40;
                    weekday.style.unityTextAlign = TextAnchor.MiddleCenter;
                    weekdays.Add(weekday);
                }
                panel.Add(weekdays);

                var first = new DateTime(viewYear, viewMonth, 1);
                int offset = ((int)first.DayOfWeek + 6) % 7;
                int days = DateTime.DaysInMonth(viewYear, viewMonth);
                int day = 1 - offset;
                while (day <= days)
                {
                    VisualElement week = StudioUi.Row();
                    for (int i = 0; i < 7; i++, day++)
                    {
                        if (day < 1 || day > days)
                        {
                            var empty = new VisualElement();
                            empty.style.width = 40;
                            week.Add(empty);
                            continue;
                        }

                        int captured = day;
                        var button = new Button(() =>
                        {
                            TimeSpan time;
                            if (!TimeSpan.TryParseExact((timeText ?? string.Empty).Trim(), "hh\\:mm", CultureInfo.InvariantCulture, out time))
                                time = TimeSpan.Zero;
                            var chosen = new DateTime(viewYear, viewMonth, captured, time.Hours, time.Minutes,
                                string.Equals(timeText, "23:59", StringComparison.Ordinal) ? 59 : 0, DateTimeKind.Utc);
                            value = DateWindow.ToText(chosen.Ticks);
                            if (onChanged != null)
                                onChanged(value);
                            refreshLabel();
                            panel.style.display = DisplayStyle.None;
                        }) { text = captured.ToString(CultureInfo.InvariantCulture) };
                        button.style.width = 40;
                        week.Add(button);
                    }
                    panel.Add(week);
                }

                if (!dateOnly)
                {
                    var timeField = new TextField(Loc.T("Godzina (HH:mm, UTC)")) { value = timeText };
                    timeField.RegisterValueChangedCallback(evt => timeText = evt.newValue ?? string.Empty);
                    panel.Add(timeField);
                }
            };

            toggle.clicked += () =>
            {
                bool opening = panel.style.display == DisplayStyle.None;
                panel.style.display = opening ? DisplayStyle.Flex : DisplayStyle.None;
                if (opening)
                    rebuildPanel();
            };
            clear.clicked += () =>
            {
                value = string.Empty;
                if (onChanged != null)
                    onChanged(value);
                refreshLabel();
            };

            refreshLabel();
            return root;
        }
    }
}
