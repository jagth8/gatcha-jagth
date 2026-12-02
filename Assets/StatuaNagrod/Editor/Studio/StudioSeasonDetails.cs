using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace StatuaNagrod.EditorTools
{
    // Szczegóły jednej pory w zakładce „Pory roku”: status, kalendarz „od do”, dodatkowe nagrody i banery tej pory.
    internal static class StudioSeasonDetails
    {
        private const long TicksPerDay = TimeSpan.TicksPerDay;

        public static VisualElement Build(SeasonCatalog catalog, SeasonDefinition season)
        {
            VisualElement root = StudioUi.Div("sn-gap-top");
            Fill(root, catalog, season);
            return root;
        }

        private static void Fill(VisualElement root, SeasonCatalog catalog, SeasonDefinition season)
        {
            root.Clear();
            var so = new SerializedObject(season);
            Action refresh = () => Fill(root, catalog, season);

            root.Add(BuildStatus(catalog, season));
            root.Add(StudioUi.Text(Loc.T("Kiedy trwa (opcjonalnie)"), "sn-bold", "sn-gap-top"));
            root.Add(StudioUi.Wrapped(
                Loc.T("W tym okresie (czas UTC) pora włącza się sama, niezależnie od ręcznego przełączania. Puste pola = pora bez kalendarza."),
                "sn-muted"));
            root.Add(BuildLocalDays(so, season, refresh));
            var exact = new Foldout { text = Loc.T("Dokładne daty w UTC (zaawansowane)"), value = false };
            exact.Add(StudioUi.Wrapped(Loc.T("Używane tylko wtedy, gdy nie wybrano pierwszego dnia powyżej. Te same daty obowiązują wszystkich graczy."), "sn-muted"));
            exact.Add(StudioCalendarField.Build(Loc.T("Od"), season.StartUtc, v => { SetText(so, "startUtc", v); refresh(); }, "00:00"));
            exact.Add(StudioCalendarField.Build(Loc.T("Do"), season.EndUtc, v => { SetText(so, "endUtc", v); refresh(); }, "23:59"));
            root.Add(exact);

            root.Add(StudioUi.Text(Loc.T("Dodatkowe nagrody w tej porze"), "sn-bold", "sn-gap-top"));
            root.Add(StudioUi.Wrapped(
                Loc.T("Po każdym losowaniu statua rzuca osobno na każdą z tych nagród (poza zwykłą pulą), ale tylko gdy ta pora obowiązuje."),
                "sn-muted"));
            VisualElement bonusHost = StudioUi.Div();
            root.Add(bonusHost);
            BuildBonuses(bonusHost, so);
            root.Add(BuildRewardPicker(so, bonusHost));

            root.Add(StudioUi.Text(Loc.T("Banery w tej porze"), "sn-bold", "sn-gap-top"));
            root.Add(StudioUi.Wrapped(
                Loc.T("Zaznaczony baner jest widoczny tylko w zaznaczonych porach. Baner bez żadnego zaznaczenia jest widoczny zawsze."),
                "sn-muted"));
            root.Add(BuildBanners(so, season));

            var advanced = new Foldout { text = Loc.T("Wszystkie ustawienia pory"), value = false };
            advanced.Add(new InspectorElement(season));
            root.Add(advanced);
        }

        // Pierwszy dzień (kalendarz), liczba dni i godzina początku dnia: według zegara każdego gracza.
        private static VisualElement BuildLocalDays(SerializedObject so, SeasonDefinition season, Action refresh)
        {
            VisualElement box = StudioUi.Div();
            box.Add(StudioUi.Wrapped(
                Loc.T("Pora zaczyna się o ustalonej godzinie (domyślnie 7:00) czasu każdego gracza, według zegara jego urządzenia, i trwa tyle dni, ile wpiszesz."),
                "sn-muted"));
            box.Add(StudioCalendarField.Build(Loc.T("Pierwszy dzień"), season.StartDate, v =>
            {
                SetText(so, "startDate", string.IsNullOrEmpty(v) ? string.Empty : v.Substring(0, 10));
                refresh();
            }, "12:00", true));

            VisualElement row = StudioUi.Row("sn-gap-top");
            var days = new IntegerField(Loc.T("Ile dni trwa pora")) { value = season.DurationDays };
            days.tooltip = Loc.T("Czas rzeczywisty. 0 = pora bez końca.");
            days.RegisterValueChangedCallback(evt =>
            {
                SetInt(so, "durationDays", Math.Max(0, evt.newValue));
            });
            days.RegisterCallback<FocusOutEvent>(evt => refresh());
            row.Add(days);
            var hour = new IntegerField(Loc.T("Dzień zaczyna się o godzinie (0-23)")) { value = season.DayStartHour };
            hour.RegisterValueChangedCallback(evt => SetInt(so, "dayStartHour", Math.Max(0, Math.Min(23, evt.newValue))));
            hour.RegisterCallback<FocusOutEvent>(evt => refresh());
            row.Add(hour);
            box.Add(row);

            if (season.UsesLocalDays)
            {
                DateWindow window = season.Window;
                string from = window.HasStart ? new DateTime(window.StartTicks, DateTimeKind.Utc).ToLocalTime().ToString("yyyy-MM-dd HH:mm") : "…";
                string to = window.HasEnd ? new DateTime(window.EndTicks, DateTimeKind.Utc).ToLocalTime().ToString("yyyy-MM-dd HH:mm") : Loc.T("bez końca");
                box.Add(StudioUi.Callout(season.HasInvalidWindow ? CalloutKind.Warning : CalloutKind.Info,
                    Loc.F("U Ciebie pora trwa od {0} do {1} (zegar tego komputera).", from, to)));
            }
            return box;
        }

        private static void SetInt(SerializedObject so, string property, int value)
        {
            so.Update();
            so.FindProperty(property).intValue = value;
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(so.targetObject);
            AssetDatabase.SaveAssets();
        }


        private static VisualElement BuildStatus(SeasonCatalog catalog, SeasonDefinition season)
        {
            DateWindow window = season.Window;
            if (!window.HasStart && !window.HasEnd)
                return StudioUi.Callout(CalloutKind.Info, Loc.T("Ta pora nie ma kalendarza: włącza ją tylko ręczne przełączanie w grze."));

            string active = SeasonScheduler.Resolve(catalog.Windows(), string.Empty, DateTime.UtcNow.Ticks);
            if (active == season.Id)
                return StudioUi.Callout(CalloutKind.Ok, Loc.T("Ta pora trwa teraz (według kalendarza)."));

            long now = DateTime.UtcNow.Ticks;
            if (window.HasStart && now < window.StartTicks)
                return StudioUi.Callout(CalloutKind.Info, Loc.F("Ta pora jeszcze nie trwa. Zacznie się {0}.", DateWindow.ToText(window.StartTicks)));
            if (window.HasEnd && now > window.EndTicks)
                return StudioUi.Callout(CalloutKind.Info, Loc.F("Ta pora już się skończyła ({0}).", DateWindow.ToText(window.EndTicks)));
            return StudioUi.Callout(CalloutKind.Info, Loc.T("W tym okresie trwa inna pora z późniejszym początkiem."));
        }

        private static void SetText(SerializedObject so, string property, string value)
        {
            so.Update();
            so.FindProperty(property).stringValue = value ?? string.Empty;
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(so.targetObject);
            AssetDatabase.SaveAssets();
        }

        private static void BuildBonuses(VisualElement host, SerializedObject so)
        {
            host.Clear();
            so.Update();
            SerializedProperty list = so.FindProperty("bonusDrops");

            for (int i = 0; i < list.arraySize; i++)
            {
                SerializedProperty drop = list.GetArrayElementAtIndex(i);
                VisualElement row = StudioUi.Row("sn-ready-row");

                var reward = new ObjectField { objectType = typeof(RewardDefinition), allowSceneObjects = false };
                reward.BindProperty(drop.FindPropertyRelative("reward"));
                reward.style.flexGrow = 1;
                row.Add(reward);

                var amount = new IntegerField(Loc.T("Ilość"));
                amount.BindProperty(drop.FindPropertyRelative("amount"));
                row.Add(amount);

                var chance = new FloatField(Loc.T("Szansa %"));
                chance.BindProperty(drop.FindPropertyRelative("chancePercent"));
                row.Add(chance);

                int captured = i;
                row.Add(StudioUi.Btn(Loc.T("Usuń"), () =>
                {
                    so.Update();
                    so.FindProperty("bonusDrops").DeleteArrayElementAtIndex(captured);
                    so.ApplyModifiedProperties();
                    EditorUtility.SetDirty(so.targetObject);
                    BuildBonuses(host, so);
                }, null, false, true));
                host.Add(row);
            }

            if (list.arraySize == 0)
                host.Add(StudioUi.Wrapped(Loc.T("Ta pora nie ma dodatkowych nagród."), "sn-muted"));

            host.Add(StudioUi.Btn(Loc.T("Dodaj dodatkową nagrodę"), () =>
            {
                so.Update();
                SerializedProperty bonuses = so.FindProperty("bonusDrops");
                bonuses.arraySize++;
                SerializedProperty added = bonuses.GetArrayElementAtIndex(bonuses.arraySize - 1);
                added.FindPropertyRelative("reward").objectReferenceValue = null;
                added.FindPropertyRelative("amount").intValue = 1;
                added.FindPropertyRelative("chancePercent").floatValue = 100f;
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(so.targetObject);
                BuildBonuses(host, so);
            }, null, false, true));
        }

        // Szybkie dodawanie: wyszukiwarka nagród i przycisk „Dodaj” przy każdej (bez przeciągania z okna Project).
        private static VisualElement BuildRewardPicker(SerializedObject so, VisualElement bonusHost)
        {
            var foldout = new Foldout { text = Loc.T("Dodaj nagrodę z listy"), value = false };
            var search = new TextField(Loc.T("Szukaj nagrody"));
            VisualElement results = StudioUi.Div();
            foldout.Add(search);
            foldout.Add(results);
            List<RewardDefinition> all = StudioAssets.AllRewards();

            Action refreshList = () =>
            {
                results.Clear();
                string query = search.value ?? string.Empty;
                int shown = 0;
                foreach (RewardDefinition reward in all)
                {
                    if (!string.IsNullOrWhiteSpace(query) && !SearchText.Matches(query, reward.DisplayName, reward.Id))
                        continue;
                    if (shown++ >= 12)
                    {
                        results.Add(StudioUi.Wrapped(Loc.T("Są jeszcze inne nagrody: zawęź wyszukiwanie."), "sn-muted"));
                        break;
                    }

                    RewardDefinition captured = reward;
                    VisualElement row = StudioUi.Row("sn-ready-row");
                    row.Add(StudioUi.Wrapped(reward.DisplayName + " (" + reward.Rarity + ")", "sn-grow"));
                    row.Add(StudioUi.Btn(Loc.T("Dodaj"), () =>
                    {
                        so.Update();
                        SerializedProperty bonuses = so.FindProperty("bonusDrops");
                        bonuses.arraySize++;
                        SerializedProperty added = bonuses.GetArrayElementAtIndex(bonuses.arraySize - 1);
                        added.FindPropertyRelative("reward").objectReferenceValue = captured;
                        added.FindPropertyRelative("amount").intValue = 1;
                        added.FindPropertyRelative("chancePercent").floatValue = 100f;
                        so.ApplyModifiedProperties();
                        EditorUtility.SetDirty(so.targetObject);
                        BuildBonuses(bonusHost, so);
                    }, null, false, true));
                    results.Add(row);
                }
                if (all.Count == 0)
                    results.Add(StudioUi.Wrapped(Loc.T("W projekcie nie ma jeszcze nagród."), "sn-muted"));
            };
            search.RegisterValueChangedCallback(evt => refreshList());
            refreshList();
            return foldout;
        }

        private static VisualElement BuildBanners(SerializedObject so, SeasonDefinition season)
        {
            VisualElement host = StudioUi.Div();
            var banners = new List<BannerDefinition>();
            foreach (string guid in AssetDatabase.FindAssets("t:BannerDefinition"))
            {
                var banner = AssetDatabase.LoadAssetAtPath<BannerDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (banner != null)
                    banners.Add(banner);
            }

            if (banners.Count == 0)
            {
                host.Add(StudioUi.Wrapped(Loc.T("W projekcie nie ma jeszcze banerów. Utworzysz je w zakładce Bannery."), "sn-muted"));
                return host;
            }

            bool seasonHasWindow = season.Window.HasStart || season.Window.HasEnd;
            foreach (BannerDefinition banner in banners)
            {
                BannerDefinition captured = banner;
                VisualElement row = StudioUi.Row("sn-ready-row");
                var toggle = new Toggle(banner.DisplayName) { value = Contains(so, captured) };
                toggle.RegisterValueChangedCallback(evt => SetMembership(so, captured, evt.newValue));
                row.Add(toggle);
                Label windowLabel = StudioUi.Wrapped(WindowText(banner), "sn-muted", "sn-grow");
                row.Add(windowLabel);
                if (seasonHasWindow)
                {
                    row.Add(StudioUi.Btn(Loc.T("Termin banera = termin pory"), () =>
                    {
                        var bannerSo = new SerializedObject(captured);
                        DateWindow seasonWindow = season.Window;
                        bannerSo.FindProperty("startUtc").stringValue = seasonWindow.HasStart ? DateWindow.ToText(seasonWindow.StartTicks) : string.Empty;
                        bannerSo.FindProperty("endUtc").stringValue = seasonWindow.HasEnd ? DateWindow.ToText(seasonWindow.EndTicks) : string.Empty;
                        bannerSo.ApplyModifiedProperties();
                        EditorUtility.SetDirty(captured);
                        AssetDatabase.SaveAssets();
                        windowLabel.text = WindowText(captured);
                    }, Loc.T("Przepisuje daty tej pory do banera: baner będzie aktywny tylko w tym terminie."), false, true));
                }
                host.Add(row);
            }
            return host;
        }

        private static string WindowText(BannerDefinition banner)
        {
            DateWindow window = banner.Window;
            if (!window.HasStart && !window.HasEnd)
                return Loc.T("termin banera: bez limitu");
            return Loc.F("termin banera: {0} – {1}",
                window.HasStart ? DateWindow.ToText(window.StartTicks) : "…",
                window.HasEnd ? DateWindow.ToText(window.EndTicks) : "…");
        }

        private static bool Contains(SerializedObject so, BannerDefinition banner)
        {
            so.Update();
            SerializedProperty list = so.FindProperty("banners");
            for (int i = 0; i < list.arraySize; i++)
            {
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == banner)
                    return true;
            }
            return false;
        }

        private static void SetMembership(SerializedObject so, BannerDefinition banner, bool include)
        {
            so.Update();
            SerializedProperty list = so.FindProperty("banners");
            for (int i = list.arraySize - 1; i >= 0; i--)
            {
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == banner)
                {
                    // Wpis z referencją usuwa się dwa razy: pierwszy raz zeruje referencję, drugi usuwa element.
                    list.DeleteArrayElementAtIndex(i);
                    if (i < list.arraySize && list.GetArrayElementAtIndex(i).objectReferenceValue == banner)
                        list.DeleteArrayElementAtIndex(i);
                }
            }
            if (include)
            {
                list.arraySize++;
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = banner;
            }
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(so.targetObject);
            AssetDatabase.SaveAssets();
        }
    }
}
