using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace StatuaNagrod.EditorTools
{
    // Zakładka „Kalkulator”: ile prób (i żetonów) trzeba średnio na wybraną nagrodę, z uwzględnieniem gwarancji.
    // Liczy dokładnie (łańcuch stanów licznika gwarancji), a nie losuje. Pokazuje krzywą szansy i rozkład pierwszego trafienia.
    internal sealed class StudioCalculatorTab : StudioTab
    {
        private const int AnyRareChoice = -1;
        private const int MaxCurvePoints = 300;
        private const int HistogramBins = 120;

        private static readonly double[] MilestoneChances = { 0.5, 0.75, 0.9, 0.99 };

        // -1 = „dowolna rzadka lub lepsza”, inaczej numer wpisu puli.
        private int targetEntry = AnyRareChoice;
        private int startMisses;
        private int ownedTokens;
        private VisualElement resultHost;
        private PullConfig config;
        private List<int> choiceEntries = new List<int>();

        public StudioCalculatorTab(StudioContext context) : base(context)
        {
        }

        public override void OnSearchChanged()
        {
            // Kalkulator nie ma listy do filtrowania.
        }

        public override void Rebuild()
        {
            Content.Clear();
            VisualElement page = StudioUi.Div("sn-page");
            Content.Add(page);

            StatueDefinition statue = Ctx.Statue;
            if (statue == null)
            {
                page.Add(StudioUi.Text(Loc.T("Najpierw utwórz statuę (Tools → Statua Nagród → Utwórz przykładowe dane)."), "sn-empty"));
                return;
            }

            config = PullConfigFactory.FromStatue(statue, Ctx.SeasonId, Ctx.Modifiers);

            page.Add(StudioUi.Callout(CalloutKind.Info,
                Loc.T("Kalkulator odpowiada na pytanie „ile prób, żeby trafić nagrodę?”. Liczy dokładnie, nie losuje, więc wynik nie zależy od szczęścia. Uwzględnia gwarancję, czyli licznik nietrafień.")));

            if (Ctx.PreviewNote.Length > 0)
                page.Add(StudioUi.Callout(CalloutKind.Info, Ctx.PreviewNote));

            bool hasError = false;
            foreach (ValidationIssue issue in PoolValidator.Validate(config))
            {
                if (issue.Severity == IssueSeverity.Error)
                {
                    hasError = true;
                    page.Add(StudioUi.Callout(CalloutKind.Error, issue.Message));
                }
            }

            if (hasError)
            {
                page.Add(StudioUi.Text(Loc.T("Napraw błędy puli (zakładka „Pula”), a kalkulator zacznie liczyć."), "sn-muted"));
                return;
            }

            BuildChoices();

            VisualElement body;
            VisualElement card = StudioUi.Card(Loc.T("Co chcesz trafić?"), out body);
            page.Add(card);

            List<string> labels = new List<string>();
            int selectedIndex = 0;
            for (int i = 0; i < choiceEntries.Count; i++)
            {
                int entry = choiceEntries[i];
                labels.Add(ChoiceLabel(entry));
                if (entry == targetEntry)
                    selectedIndex = i;
            }

            var targetField = new DropdownField(Loc.T("Nagroda docelowa"), labels, selectedIndex);
            targetField.RegisterValueChangedCallback(evt =>
            {
                int chosen = targetField.index;
                if (chosen >= 0 && chosen < choiceEntries.Count)
                    targetEntry = choiceEntries[chosen];
                RenderResult();
            });
            body.Add(targetField);

            GuaranteeRule rule = config.Guarantee;
            if (rule.Enabled && rule.Threshold > 1)
            {
                startMisses = Mathf.Clamp(startMisses, 0, rule.Threshold - 1);
                var missesField = new IntegerField(Loc.T("Licznik gwarancji (nietrafione próby z rzędu)"));
                missesField.tooltip = Loc.T("Ile prób z rzędu gracz już zrobił bez rzadkiej nagrody. 0 oznacza świeży start.");
                missesField.SetValueWithoutNotify(startMisses);
                missesField.RegisterValueChangedCallback(evt =>
                {
                    startMisses = Mathf.Clamp(evt.newValue, 0, rule.Threshold - 1);
                    if (startMisses != evt.newValue)
                        missesField.SetValueWithoutNotify(startMisses);
                    RenderResult();
                });
                body.Add(missesField);
            }
            else
            {
                startMisses = 0;
            }

            var tokensField = new IntegerField(Loc.T("Mam żetonów (opcjonalnie)"));
            tokensField.tooltip = Loc.T("Wpisz, ile żetonów ma gracz. Kalkulator powie, jaka jest szansa na cel z taką ilością.");
            tokensField.SetValueWithoutNotify(ownedTokens);
            tokensField.RegisterValueChangedCallback(evt =>
            {
                ownedTokens = Mathf.Max(0, evt.newValue);
                if (ownedTokens != evt.newValue)
                    tokensField.SetValueWithoutNotify(ownedTokens);
                RenderResult();
            });
            body.Add(tokensField);

            resultHost = StudioUi.Div();
            page.Add(resultHost);
            RenderResult();
        }

        // ---------------------------------------------------------------- wybór celu

        private void BuildChoices()
        {
            choiceEntries = new List<int>();
            choiceEntries.Add(AnyRareChoice);
            for (int i = 0; i < config.Entries.Count; i++)
                choiceEntries.Add(i);

            if (!choiceEntries.Contains(targetEntry))
                targetEntry = AnyRareChoice;
        }

        private Rarity MinRarityForAny()
        {
            return config.Guarantee.Enabled ? config.Guarantee.MinRarity : Rarity.Rare;
        }

        private string ChoiceLabel(int entry)
        {
            if (entry == AnyRareChoice)
                return Loc.F("Dowolna {0} lub lepsza", EditorText.Rarity(MinRarityForAny()));

            PoolEntrySnapshot snapshot = config.Entries[entry];
            return snapshot.RewardName + " ×" + snapshot.Amount + " (" + EditorText.Rarity(snapshot.Rarity) + ")";
        }

        private List<int> CurrentTargets()
        {
            var targets = new List<int>();
            if (targetEntry != AnyRareChoice)
            {
                targets.Add(targetEntry);
                return targets;
            }

            Rarity minimum = MinRarityForAny();
            for (int i = 0; i < config.Entries.Count; i++)
            {
                if ((int)config.Entries[i].Rarity >= (int)minimum)
                    targets.Add(i);
            }
            return targets;
        }

        // ---------------------------------------------------------------- wynik

        private void RenderResult()
        {
            if (resultHost == null || config == null)
                return;

            resultHost.Clear();

            List<int> targets = CurrentTargets();
            if (targets.Count == 0)
            {
                resultHost.Add(StudioUi.Callout(CalloutKind.Warning,
                    Loc.T("W tej puli nie ma żadnej nagrody tej rzadkości, więc nie ma czego trafić.")));
                return;
            }

            PullCalculation calculation = PullCalculator.Calculate(config, targets, startMisses);
            if (!calculation.Success)
            {
                resultHost.Add(StudioUi.Callout(CalloutKind.Error, calculation.ErrorMessage));
                return;
            }

            if (!calculation.Reachable)
            {
                resultHost.Add(StudioUi.Callout(CalloutKind.Warning,
                    Loc.T("Tego celu nie da się trafić: jego waga wynosi 0 (a gwarancja go nie obejmuje). Zwiększ wagę wpisu w zakładce „Pula”.")));
                return;
            }

            int cost = Math.Max(0, config.CostPerPull);

            if (config.Guarantee.SoftEnabled)
            {
                resultHost.Add(StudioUi.Callout(CalloutKind.Info,
                    Loc.F("Miękka gwarancja jest włączona: od {0} nietrafień z rzędu szansa na rzadką nagrodę rośnie o {1} na próbę. Kalkulator to uwzględnia, a „Szansa w jednej próbie” dotyczy próby bez podbicia.",
                        config.Guarantee.SoftStart,
                        PoolChances.FormatPercent(config.Guarantee.SoftStepBasisPoints / 100.0).Replace(" %", " " + Loc.T("pkt proc.")))));
            }

            VisualElement body;
            VisualElement card = StudioUi.Card(Loc.T("Wynik"), out body);
            resultHost.Add(card);

            VisualElement stats = StudioUi.Div("sn-stats");
            stats.Add(StudioUi.Stat(StudioUi.Percent(calculation.NormalChance * 100.0), Loc.T("Szansa w jednej próbie"),
                Loc.T("Zwykła próba, gdy gwarancja jeszcze nie działa.")));
            if (config.Guarantee.Enabled)
            {
                stats.Add(StudioUi.Stat(StudioUi.Percent(calculation.GuaranteedChance * 100.0), Loc.T("Szansa w próbie gwarantowanej"),
                    Loc.T("Próba, w której gwarancja już działa i losuje tylko wśród uprawnionych nagród.")));
            }

            string expected = ExpectedText(calculation);
            stats.Add(StudioUi.Stat(expected, Loc.T("Średnio prób do trafienia"),
                Loc.T("Średnia liczba prób do pierwszego trafienia celu. Połowa graczy trafi wcześniej, połowa później.")));
            if (cost > 0)
            {
                stats.Add(StudioUi.Stat(TokensText(calculation.ExpectedPulls, cost, calculation.Truncated),
                    Loc.T("Średnio żetonów"), Loc.F("Średnia liczba prób razy koszt jednej próby ({0} żetonów).", cost)));
            }
            body.Add(stats);

            if (calculation.Truncated)
            {
                body.Add(StudioUi.Callout(CalloutKind.Warning,
                    Loc.T("Szansa jest tak mała, że kalkulator przerwał liczenie i resztę oszacował. Wynik jest przybliżony.")));
            }

            BuildMilestones(resultHost, calculation, cost);
            BuildOwnedTokens(resultHost, calculation, cost);
            BuildCharts(resultHost, calculation);
        }

        private static string ExpectedText(PullCalculation calculation)
        {
            if (double.IsInfinity(calculation.ExpectedPulls) || double.IsNaN(calculation.ExpectedPulls))
                return "∞";

            string prefix = calculation.Truncated ? "≈ " : string.Empty;
            return prefix + StudioUi.Number(calculation.ExpectedPulls, calculation.ExpectedPulls < 10.0 ? 2 : 1);
        }

        private static string TokensText(double pulls, int cost, bool approximate)
        {
            if (double.IsInfinity(pulls) || double.IsNaN(pulls))
                return "∞";

            double tokens = pulls * cost;
            string prefix = approximate ? "≈ " : string.Empty;
            return prefix + StudioUi.Number(tokens, tokens < 10.0 ? 1 : 0);
        }

        // Ile prób trzeba, żeby mieć 50, 75, 90 i 99 % pewności trafienia.
        private static void BuildMilestones(VisualElement parent, PullCalculation calculation, int cost)
        {
            VisualElement body;
            VisualElement card = StudioUi.Card(Loc.T("Ile prób, żeby mieć pewność?"), out body);
            parent.Add(card);

            VisualElement head = StudioUi.Div("sn-table-row", "sn-table-head");
            head.Add(StudioUi.Text(Loc.T("Pewność trafienia"), "sn-cell-name"));
            head.Add(StudioUi.Text(Loc.T("Prób"), "sn-cell-num"));
            head.Add(StudioUi.Text(Loc.T("Żetonów"), "sn-cell-num"));
            body.Add(head);

            foreach (double chance in MilestoneChances)
            {
                int pulls = calculation.PullsForChance(chance);
                VisualElement line = StudioUi.Div("sn-table-row");
                line.Add(StudioUi.Text(Mathf.RoundToInt((float)(chance * 100.0)) + " %", "sn-cell-name"));
                line.Add(StudioUi.Text(pulls < 0 ? "—" : pulls.ToString(), "sn-cell-num"));
                line.Add(StudioUi.Text(pulls < 0 || cost <= 0 ? "—" : ((long)pulls * cost).ToString(), "sn-cell-num"));
                body.Add(line);
            }

            body.Add(StudioUi.Wrapped(
                Loc.T("Przykład: przy 90 % pewności dziewięciu na dziesięciu graczy trafi cel w tylu próbach lub szybciej."), "sn-muted", "sn-mini", "sn-gap-top"));
        }

        private void BuildOwnedTokens(VisualElement parent, PullCalculation calculation, int cost)
        {
            if (ownedTokens <= 0)
                return;

            if (cost <= 0)
            {
                parent.Add(StudioUi.Callout(CalloutKind.Info, Loc.T("Próba tej statuy nic nie kosztuje, więc liczba żetonów nie ma znaczenia.")));
                return;
            }

            int pulls = ownedTokens / cost;
            if (pulls <= 0)
            {
                parent.Add(StudioUi.Callout(CalloutKind.Warning,
                    Loc.F("Z {0} żetonami gracz nie zrobi ani jednej próby (jedna kosztuje {1}).", ownedTokens, cost)));
                return;
            }

            double chance = calculation.ChanceWithin(pulls) * 100.0;
            CalloutKind kind = chance >= 90.0 ? CalloutKind.Ok : (chance >= 50.0 ? CalloutKind.Info : CalloutKind.Warning);
            parent.Add(StudioUi.Callout(kind,
                Loc.F("Z {0} żetonami gracz zrobi {1} prób (koszt jednej: {2}). Szansa, że trafi cel przynajmniej raz: {3}.",
                    ownedTokens, pulls, cost, StudioUi.Percent(chance))));
        }

        // ---------------------------------------------------------------- wykresy

        private static void BuildCharts(VisualElement parent, PullCalculation calculation)
        {
            int pulls99 = calculation.PullsForChance(0.99);
            int range = pulls99 > 0 ? (int)Math.Ceiling(pulls99 * 1.1) : calculation.Horizon;
            range = Mathf.Clamp(range, 10, Math.Max(10, calculation.Horizon));
            range = Math.Min(range, Math.Max(1, calculation.Horizon));

            var markers = new List<KeyValuePair<float, Color>>();
            AddMarker(markers, calculation.PullsForChance(0.5), range, new Color(1f, 0.82f, 0.30f, 0.9f));
            AddMarker(markers, calculation.PullsForChance(0.9), range, new Color(0.45f, 0.85f, 0.50f, 0.9f));

            VisualElement curveBody;
            VisualElement curveCard = StudioUi.Card(Loc.T("Szansa narastająca: trafienie przynajmniej raz"), out curveBody);
            parent.Add(curveCard);

            int step = Math.Max(1, (int)Math.Ceiling(range / (double)MaxCurvePoints));
            var curve = new List<float>();
            for (int pulls = step; pulls <= range; pulls += step)
                curve.Add((float)(calculation.ChanceWithin(pulls) * 100.0));
            if (curve.Count == 0)
                curve.Add((float)(calculation.ChanceWithin(1) * 100.0));

            var curveChart = new SeriesChart(SeriesChart.ChartKind.Line);
            curveChart.AddToClassList("sn-chart-tall");
            curveChart.SetData(curve.ToArray(), 100f, "100 %", Loc.T("0 prób"), Loc.F("{0} prób", range), markers);
            curveBody.Add(curveChart);
            curveBody.Add(StudioUi.Wrapped(Loc.T("Żółta linia: 50 % pewności. Zielona linia: 90 % pewności."), "sn-muted", "sn-mini"));

            VisualElement histogramBody;
            VisualElement histogramCard = StudioUi.Card(Loc.T("Kiedy wypada pierwsze trafienie?"), out histogramBody);
            parent.Add(histogramCard);

            int bins = Math.Min(HistogramBins, range);
            int binSize = Math.Max(1, (int)Math.Ceiling(range / (double)bins));
            var histogram = new List<float>();
            float highest = 0f;
            for (int start = 1; start <= range; start += binSize)
            {
                double sum = 0.0;
                int end = Math.Min(range, start + binSize - 1);
                for (int pulls = start; pulls <= end; pulls++)
                    sum += calculation.FirstHitAt(pulls);

                float value = (float)(sum * 100.0);
                histogram.Add(value);
                if (value > highest)
                    highest = value;
            }

            var histogramChart = new SeriesChart(SeriesChart.ChartKind.Bars);
            histogramChart.AddToClassList("sn-chart-tall");
            histogramChart.SetData(histogram.ToArray(), highest,
                binSize > 1
                    ? Loc.F("{0} na {1} prób", StudioUi.Percent(highest), binSize)
                    : Loc.F("{0} na próbę", StudioUi.Percent(highest)),
                Loc.T("1. próba"), Loc.F("{0}. próba", range), markers);
            histogramBody.Add(histogramChart);
            histogramBody.Add(StudioUi.Wrapped(
                Loc.T("Wysokość słupka to szansa, że pierwsze trafienie wypadnie właśnie w tym przedziale prób. Przy gwarancji rozkład ma wyraźny koniec, bo po progu trafienie rzadkiej nagrody jest pewne."), "sn-muted", "sn-mini"));
        }

        private static void AddMarker(List<KeyValuePair<float, Color>> markers, int pulls, int range, Color color)
        {
            if (pulls <= 0 || range <= 0 || pulls > range)
                return;

            markers.Add(new KeyValuePair<float, Color>(pulls / (float)range, color));
        }
    }
}
