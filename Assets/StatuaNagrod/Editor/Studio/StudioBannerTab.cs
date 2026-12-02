using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace StatuaNagrod.EditorTools
{
    // Zakładka „Bannery”: wybór banera statuy, jego pola (wyróżnione nagrody, udział, 50/50, punkty, wymiana)
    // oraz analiza „ile losowań do wyróżnionej nagrody” (50 / 90 / 99 % graczy).
    internal sealed class StudioBannerTab : StudioTab
    {
        private static readonly int[] Milestones = { 10, 30, 50, 80, 100, 150, 200, 300, 500 };

        private int trials = 5000;
        private int maxPulls = 1000;
        private int seed = 12345;
        private SerializedObject bannerSerialized;
        private VisualElement resultHost;
        private bool creating;
        private string notice = string.Empty;

        public StudioBannerTab(StudioContext context) : base(context)
        {
        }

        public override void OnSearchChanged()
        {
            // Zakładka nie ma listy do filtrowania.
        }

        public override void Rebuild()
        {
            Content.Clear();
            VisualElement page = StudioUi.Div("sn-page");
            Content.Add(page);

            if (Ctx.StartBannerCreator)
            {
                creating = true;
                Ctx.StartBannerCreator = false;
            }

            StatueDefinition statue = Ctx.Statue;
            if (statue == null)
            {
                creating = false;
                page.Add(StudioUi.Text(Loc.T("Najpierw utwórz statuę (Tools → Statua Nagród → Utwórz przykładowe dane)."), "sn-empty"));
                return;
            }

            if (creating)
            {
                page.Add(new StudioBannerCreator(statue, OnBannerCreated, () =>
                {
                    creating = false;
                    ScheduleRebuild();
                }).Build());
                return;
            }

            VisualElement top = StudioUi.Row("sn-gap-bottom");
            top.Add(StudioUi.Btn(Loc.T("Dodaj nowy baner"), () =>
            {
                creating = true;
                notice = string.Empty;
                ScheduleRebuild();
            }, Loc.T("Otwiera formularz: nazwa, obrazek, wyróżnione dropy, punkty i gwarancja 50/50."), true));
            page.Add(top);

            if (!string.IsNullOrEmpty(notice))
                page.Add(StudioUi.Callout(CalloutKind.Ok, notice));

            page.Add(StudioUi.Callout(CalloutKind.Info,
                Loc.T("Baner to oferta statuy z wyróżnionymi nagrodami (jak „pickup” w grach gacha). Gra wybiera aktywny baner przez SetActiveBanner(id). Tu go ustawiasz i sprawdzasz, ile losowań potrzeba do wyróżnionej nagrody. Kalkulator nie uwzględnia banerów, więc do banerów używaj tej zakładki i Symulatora.")));

            var banners = new List<BannerDefinition>();
            foreach (BannerDefinition banner in statue.Banners)
            {
                if (banner != null)
                    banners.Add(banner);
            }

            if (banners.Count == 0)
            {
                page.Add(StudioUi.Text(
                    Loc.T("Ta statua nie ma jeszcze banerów. Kliknij „Dodaj nowy baner”, żeby utworzyć pierwszy."),
                    "sn-empty"));
                Ctx.BannerId = string.Empty;
                return;
            }

            BannerDefinition selected = banners.Find(banner => banner.Id == Ctx.BannerId);
            if (selected == null)
            {
                selected = banners[0];
                Ctx.BannerId = selected.Id ?? string.Empty;
            }

            var names = new List<string>();
            foreach (BannerDefinition banner in banners)
                names.Add(banner.DisplayName);

            var dropdown = new DropdownField(Loc.T("Baner"), names, banners.IndexOf(selected));
            dropdown.RegisterValueChangedCallback(evt =>
            {
                int index = dropdown.index;
                if (index < 0 || index >= banners.Count)
                    return;

                Ctx.BannerId = banners[index].Id ?? string.Empty;
                notice = string.Empty;
                Rebuild();
            });
            page.Add(dropdown);

            BuildFields(page, selected);
            BuildAnalysis(page, statue, selected);
        }

        private void OnBannerCreated(BannerDefinition banner, string message)
        {
            creating = false;
            notice = message;
            Ctx.BannerId = banner != null && banner.Id != null ? banner.Id : string.Empty;
            ScheduleRebuild();
        }

        // Przebudowa po zakończeniu bieżącego zdarzenia, bo klikany przycisk leży w przebudowywanej zawartości.
        private void ScheduleRebuild()
        {
            Root.schedule.Execute(Rebuild);
        }

        private void BuildFields(VisualElement page, BannerDefinition banner)
        {
            VisualElement body;
            VisualElement card = StudioUi.Card(Loc.T("Ustawienia banera"), out body);
            page.Add(card);

            bannerSerialized = new SerializedObject(banner);
            AddField(body, "id", Loc.T("ID banera"), Loc.T("Stałe ID banera. Trafia do zapisu gry, więc po starcie gry go nie zmieniaj."));
            AddField(body, "displayName", Loc.T("Nazwa"), Loc.T("Nazwa pokazywana graczowi."));
            AddField(body, "bannerArt", Loc.T("Obrazek banera"), Loc.T("Własny obrazek banera w pasku banera i w panelu wymiany. Puste = sam tekst. Więcej grafik ustawisz w zakładce Grafiki."));
            AddField(body, "pool", Loc.T("Pula banera"), Loc.T("Pula tego banera. Puste = zwykła pula statuy dla aktualnej pory."));
            AddField(body, "featuredRewards", Loc.T("Wyróżnione nagrody"), Loc.T("Muszą być w puli banera (albo w puli statuy, gdy pole puli jest puste)."));
            AddField(body, "featuredSharePercent", Loc.T("Udział wyróżnionych (%)"), Loc.T("Jaka część szansy na „rzadką lub lepszą” nagrodę przypada na wyróżnione. 0 = baner nie zmienia szans."));
            AddField(body, "minRarity", Loc.T("Najniższa rzadkość"), Loc.T("Najniższa rzadkość, od której nagroda liczy się do udziału wyróżnionych."));
            AddField(body, "guaranteeFeatured", Loc.T("Gwarancja 50/50"), Loc.T("Jeśli ostatnia taka nagroda nie była wyróżniona, następna na pewno będzie."));
            body.Add(StudioUi.Wrapped(SeasonsLine(banner), "sn-muted"));
            AddCalendar(body, "startUtc", Loc.T("Początek trwania"), "00:00");
            AddCalendar(body, "endUtc", Loc.T("Koniec trwania"), "23:59");
            AddField(body, "requiredEventKeyId", Loc.T("Wymaga klucza eventowego (ID)"), Loc.T("ID klucza z serwera, który odblokowuje ten baner. Puste = baner jest zawsze dostępny."));
            AddField(body, "pointsPerPull", Loc.T("Punkty za próbę"), Loc.T("Ile punktów banera gracz dostaje za każdą próbę losowania za żetony. 0 = baner bez punktów i bez wymiany."));
            AddField(body, "exchangeOffers", Loc.T("Oferty wymiany"), Loc.T("Za co gracz może wymienić punkty (nagroda, ilość sztuk, koszt w punktach)."));

            // Zmiana w polach banera odświeża analizę (wynik z poprzednich ustawień byłby nieaktualny).
            body.TrackSerializedObjectValue(bannerSerialized, changed =>
            {
                if (resultHost != null)
                    resultHost.Clear();
            });
        }

        // „Pory: Zima, Wiosna” albo informacja, że baner jest widoczny w każdej porze. Przypisanie ustawisz w zakładce „Pory roku”.
        private static string SeasonsLine(BannerDefinition banner)
        {
            var names = new System.Collections.Generic.List<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:SeasonDefinition"))
            {
                var season = AssetDatabase.LoadAssetAtPath<SeasonDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (season == null)
                    continue;
                foreach (BannerDefinition assigned in season.Banners)
                {
                    if (assigned == banner)
                    {
                        names.Add(season.DisplayName);
                        break;
                    }
                }
            }

            return names.Count == 0
                ? Loc.T("Pory: baner jest widoczny w każdej porze. Przypiszesz go do pór w zakładce „Pory roku”.")
                : Loc.F("Pory: {0}. Zmienisz to w zakładce „Pory roku”.", string.Join(", ", names));
        }

        private void AddField(VisualElement parent, string propertyName, string label, string tooltip)
        {
            SerializedProperty property = bannerSerialized.FindProperty(propertyName);
            if (property == null)
                return;

            var field = new PropertyField(property, label);
            field.Bind(bannerSerialized);
            field.tooltip = tooltip;
            parent.Add(field);
            field.schedule.Execute(() => field.Query<VisualElement>().ForEach(element => element.tooltip = tooltip));
        }

        private void AddCalendar(VisualElement parent, string propertyName, string label, string defaultTime)
        {
            SerializedProperty property = bannerSerialized.FindProperty(propertyName);
            if (property == null)
                return;

            parent.Add(StudioCalendarField.Build(label, property.stringValue, value =>
            {
                bannerSerialized.Update();
                property.stringValue = value ?? string.Empty;
                bannerSerialized.ApplyModifiedProperties();
            }, defaultTime));
        }

        private void BuildAnalysis(VisualElement page, StatueDefinition statue, BannerDefinition banner)
        {
            VisualElement body;
            VisualElement card = StudioUi.Card(Loc.T("Ile losowań do wyróżnionej nagrody"), out body);
            page.Add(card);

            body.Add(StudioUi.Wrapped(
                Loc.T("Symulacja losuje dokładnie tak jak gra i pokazuje, ile losowań potrzeba graczowi, żeby dostać wyróżnioną nagrodę. Nie zużywa żetonów i niczego nie zapisuje. Wystarczy kliknąć „Policz”."),
                "sn-muted"));

            var advanced = new Foldout { text = Loc.T("Ustawienia analizy (zwykle zostaw bez zmian)"), value = false };
            advanced.AddToClassList("sn-gap-top");
            body.Add(advanced);
            VisualElement fields = StudioUi.Row("sn-gap-top");
            var trialsField = new IntegerField(Loc.T("Liczba prób"));
            trialsField.AddToClassList("sn-gap-right");
            trialsField.SetValueWithoutNotify(trials);
            trialsField.RegisterValueChangedCallback(evt =>
            {
                trials = Mathf.Clamp(evt.newValue, 1, FeaturedAnalyzer.MaxTrials);
                if (trials != evt.newValue)
                    trialsField.SetValueWithoutNotify(trials);
            });
            fields.Add(trialsField);

            var limitField = new IntegerField(Loc.T("Limit losowań na próbę"));
            limitField.AddToClassList("sn-gap-right");
            limitField.SetValueWithoutNotify(maxPulls);
            limitField.RegisterValueChangedCallback(evt =>
            {
                maxPulls = Mathf.Clamp(evt.newValue, 1, FeaturedAnalyzer.MaxMaxPulls);
                if (maxPulls != evt.newValue)
                    limitField.SetValueWithoutNotify(maxPulls);
            });
            fields.Add(limitField);

            var seedField = new IntegerField(Loc.T("Ziarno (seed)"));
            seedField.SetValueWithoutNotify(seed);
            seedField.RegisterValueChangedCallback(evt => seed = evt.newValue);
            fields.Add(seedField);
            advanced.Add(fields);

            VisualElement run = StudioUi.Row("sn-gap-top");
            run.Add(StudioUi.Btn(Loc.T("Policz"), () => Run(statue), null, true));
            body.Add(run);

            resultHost = StudioUi.Div("sn-gap-top");
            body.Add(resultHost);
        }

        private void Run(StatueDefinition statue)
        {
            resultHost.Clear();

            PullConfig config = PullConfigFactory.FromStatue(statue, Ctx.SeasonId, Ctx.Modifiers, Ctx.BannerId);
            FeaturedDistribution result;
            try
            {
                EditorUtility.DisplayProgressBar(Loc.T("Analiza banera"), Loc.T("Liczę…"), 0.5f);
                result = FeaturedAnalyzer.Analyze(config, trials, seed, maxPulls);
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            if (!result.Success)
            {
                resultHost.Add(StudioUi.Callout(CalloutKind.Error, result.Message));
                return;
            }

            if (FeaturedAnalyzer.IsTrivial(config))
            {
                resultHost.Add(StudioUi.Callout(CalloutKind.Info,
                    Loc.T("Pula banera ma tylko wyróżnione nagrody, więc wyróżniona wypada już w pierwszym losowaniu. Dodaj do puli zwykłe nagrody, żeby analiza coś pokazywała.")));
            }

            string half = result.PullsForPercent(50) < 0 ? ">" + result.MaxPulls : result.PullsForPercent(50).ToString();
            string nine = result.PullsForPercent(90) < 0 ? ">" + result.MaxPulls : result.PullsForPercent(90).ToString();
            string ninetyNine = result.PullsForPercent(99) < 0 ? ">" + result.MaxPulls : result.PullsForPercent(99).ToString();
            resultHost.Add(StudioUi.Wrapped(
                Loc.F("Połowa graczy dostanie wyróżnioną najpóźniej w {0}. losowaniu, 9 na 10 w {1}., a 99 na 100 w {2}.", half, nine, ninetyNine),
                "sn-bold"));

            VisualElement stats = StudioUi.Row("sn-gap-top");
            stats.Add(StudioUi.Stat(StudioUi.Number(result.Mean, 1), Loc.T("Średnio losowań"),
                Loc.T("Średnia liczba losowań do wyróżnionej nagrody (tylko z prób, w których wypadła).")));
            stats.Add(PullsStat(result, 50));
            stats.Add(PullsStat(result, 90));
            stats.Add(PullsStat(result, 99));
            resultHost.Add(stats);

            if (result.NotReached > 0)
            {
                resultHost.Add(StudioUi.Callout(CalloutKind.Warning,
                    Loc.F("W {0} z {1} prób wyróżniona nie wypadła w {2} losowaniach. Zwiększ limit losowań albo sprawdź szanse w puli.",
                        result.NotReached, result.Trials, result.MaxPulls)));
            }

            resultHost.Add(StudioUi.Text(Loc.T("Ilu graczy ma już wyróżnioną po N losowaniach:"), "sn-muted", "sn-gap-top"));
            foreach (int milestone in Milestones)
            {
                if (milestone > result.MaxPulls)
                    break;

                VisualElement row = StudioUi.Row();
                row.Add(StudioUi.Text(Loc.F("do {0} losowań", milestone), "sn-gap-right"));
                VisualElement fill;
                Label label;
                VisualElement bar = StudioUi.PercentBar(out fill, out label);
                bar.AddToClassList("sn-grow");
                double percent = result.PercentWithin(milestone);
                StudioUi.SetFill(fill, percent);
                label.text = StudioUi.Percent(percent);
                row.Add(bar);
                resultHost.Add(row);
            }
        }

        private static VisualElement PullsStat(FeaturedDistribution result, int percent)
        {
            int pulls = result.PullsForPercent(percent);
            string value = pulls < 0 ? "> " + result.MaxPulls : pulls.ToString();
            string caption = percent == 50 ? Loc.T("losowań wystarczy połowie graczy")
                : (percent == 90 ? Loc.T("losowań wystarczy 9 na 10 graczom") : Loc.T("losowań wystarczy 99 na 100 graczom"));
            return StudioUi.Stat(value, caption,
                Loc.F("Po tylu losowaniach wyróżnioną ma co najmniej {0} % graczy.", percent));
        }
    }
}
