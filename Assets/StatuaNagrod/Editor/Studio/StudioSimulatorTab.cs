using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace StatuaNagrod.EditorTools
{
    // Zakładka „Symulator”: losuje N razy na osobnym stanie (nie zużywa żetonów gracza) i pokazuje raport
    // z wykresem rozkładu: wynik symulacji kontra szansa puli dla każdej nagrody oraz podział na rzadkości.
    internal sealed class StudioSimulatorTab : StudioTab
    {
        private int trials = 100000;
        private int seed = 12345;
        private SimulationResult result;
        private StatueDefinition resultStatue;
        private string resultSeason = string.Empty;
        private VisualElement resultHost;
        private VisualElement sessionHost;

        // Ustawienia, przy których powstał bieżący wynik (do zapisu sesji i porównania).
        private string resultBannerId = string.Empty;
        private int resultOgnikLevel;
        private int resultQuantityMultiplier = 1;

        // Sesja wczytana z pliku (null = brak). Przeżywa przebudowę zakładki, więc można zmienić pulę i uruchomić symulację ponownie.
        private SimulationSession loadedSession;

        public StudioSimulatorTab(StudioContext context) : base(context)
        {
        }

        public override void OnSearchChanged()
        {
            RenderResult();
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

            if (result != null && (resultStatue != statue || resultSeason != Ctx.SeasonId))
                result = null;

            page.Add(StudioUi.Callout(CalloutKind.Info,
                Loc.T("Symulator losuje na osobnym, tymczasowym stanie: nie zużywa Twoich żetonów i niczego nie zapisuje. Używa tego samego kodu losowania co gra. To samo ziarno daje zawsze ten sam raport.")));

            if (Ctx.PreviewNote.Length > 0)
                page.Add(StudioUi.Callout(CalloutKind.Info, Ctx.PreviewNote));

            PullConfig config = PullConfigFactory.FromStatue(statue, Ctx.SeasonId, Ctx.Modifiers, Ctx.BannerId);
            if (config.Banner != null)
                page.Add(StudioUi.Callout(CalloutKind.Info, Loc.F("Symulator losuje z banerem „{0}” (wybranym w zakładce „Bannery”).", config.Banner.Name)));
            foreach (ValidationIssue issue in PoolValidator.Validate(config))
            {
                CalloutKind kind = issue.Severity == IssueSeverity.Error ? CalloutKind.Error : CalloutKind.Warning;
                page.Add(StudioUi.Callout(kind, issue.Message));
            }

            VisualElement body;
            VisualElement card = StudioUi.Card(Loc.T("Ustawienia symulacji"), out body);
            page.Add(card);

            VisualElement fields = StudioUi.Row();
            var trialsField = new IntegerField(Loc.T("Liczba prób"));
            trialsField.AddToClassList("sn-gap-right");
            trialsField.SetValueWithoutNotify(trials);
            fields.Add(trialsField);

            var seedField = new IntegerField(Loc.T("Ziarno (seed)"));
            seedField.SetValueWithoutNotify(seed);
            seedField.RegisterValueChangedCallback(evt => seed = evt.newValue);
            fields.Add(seedField);
            body.Add(fields);

            trialsField.RegisterValueChangedCallback(evt =>
            {
                trials = Mathf.Clamp(evt.newValue, 1, SimulationRunner.MaxTrials);
                if (trials != evt.newValue)
                    trialsField.SetValueWithoutNotify(trials);
            });

            VisualElement quick = StudioUi.Row("sn-gap-top");
            quick.Add(StudioUi.Text(Loc.T("Szybki wybór prób:"), "sn-muted", "sn-gap-right"));
            foreach (int preset in new[] { 1000, 10000, 100000, 1000000 })
            {
                int captured = preset;
                quick.Add(StudioUi.Btn(preset.ToString("N0", System.Globalization.CultureInfo.InvariantCulture).Replace(',', ' '),
                    () =>
                    {
                        trials = captured;
                        trialsField.SetValueWithoutNotify(captured);
                    }, null, false, true));
            }
            quick.Add(StudioUi.Div("sn-grow"));
            quick.Add(StudioUi.Btn(Loc.T("Losowe ziarno"), () =>
            {
                seed = new System.Random().Next();
                seedField.SetValueWithoutNotify(seed);
            }));
            body.Add(quick);

            VisualElement run = StudioUi.Row("sn-gap-top");
            run.Add(StudioUi.Btn(Loc.T("Uruchom symulację"), Run, null, true));
            run.Add(StudioUi.Div("sn-grow"));
            run.Add(StudioUi.Btn(Loc.T("Zapisz sesję…"), SaveSession,
                Loc.T("Zapisuje ustawienia i wynik ostatniej symulacji do pliku JSON, żeby do niego wrócić albo porównać go z inną symulacją."), false, true));
            run.Add(StudioUi.Btn(Loc.T("Wczytaj sesję…"), LoadSession,
                Loc.T("Wczytuje zapisaną sesję: ustawia liczbę prób i ziarno z pliku oraz pokazuje porównanie z bieżącym wynikiem."), false, true));
            body.Add(run);

            resultHost = StudioUi.Div();
            page.Add(resultHost);
            sessionHost = StudioUi.Div();
            page.Add(sessionHost);
            RenderResult();
            RenderSession();
        }

        // ---------------------------------------------------------------- symulacja

        private void Run()
        {
            StatueDefinition statue = Ctx.Statue;
            if (statue == null)
                return;

            PullConfig config = PullConfigFactory.FromStatue(statue, Ctx.SeasonId, Ctx.Modifiers, Ctx.BannerId);
            int count = Mathf.Clamp(trials, 1, SimulationRunner.MaxTrials);
            double lastUpdate = 0.0;

            Func<int, bool> progress = done =>
            {
                double now = EditorApplication.timeSinceStartup;
                if (now - lastUpdate < 0.1)
                    return true;

                lastUpdate = now;
                bool cancelRequested = EditorUtility.DisplayCancelableProgressBar(
                    Loc.T("Symulator Statuy Nagród"), Loc.F("Próba {0} z {1}", done, count), (float)done / count);
                return !cancelRequested;
            };

            try
            {
                result = SimulationRunner.Run(config, count, seed, progress);
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            resultStatue = statue;
            resultSeason = Ctx.SeasonId;
            resultBannerId = Ctx.BannerId ?? string.Empty;
            resultOgnikLevel = Ctx.OgnikLevel;
            resultQuantityMultiplier = Ctx.QuantityMultiplier;
            RenderResult();
            RenderSession();
        }

        // ---------------------------------------------------------------- zapis i odczyt sesji

        private static string ProjectFolder()
        {
            return Path.GetDirectoryName(Application.dataPath);
        }

        private void SaveSession()
        {
            if (result == null || !result.Success || result.Report == null)
            {
                EditorUtility.DisplayDialog(Loc.T("Zapis sesji"), Loc.T("Najpierw uruchom symulację, potem zapisz jej sesję."), Loc.T("OK"));
                return;
            }

            SimulationReport report = result.Report;
            string suggested = "sesja_" + (report.StatueId.Length == 0 ? "statua" : report.StatueId) + "_" + report.Seed;
            string path = EditorUtility.SaveFilePanel(Loc.T("Zapisz sesję symulatora"), ProjectFolder(), suggested, "json");
            if (string.IsNullOrEmpty(path))
                return;

            string savedAt = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture) + " UTC";
            SimulationSession session = SimulationSession.FromReport(report, resultBannerId, resultOgnikLevel, resultQuantityMultiplier, savedAt);

            try
            {
                File.WriteAllText(path, SimulationSessionCodec.Encode(session), new UTF8Encoding(false));
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                EditorUtility.DisplayDialog(Loc.T("Zapis sesji"), Loc.F("Nie udało się zapisać pliku: {0}", ex.Message), Loc.T("OK"));
                return;
            }

            Debug.Log(Loc.F("Statua Nagród: sesja symulatora zapisana: {0}", path));
        }

        private void LoadSession()
        {
            string path = EditorUtility.OpenFilePanel(Loc.T("Wczytaj sesję symulatora"), ProjectFolder(), "json");
            if (string.IsNullOrEmpty(path))
                return;

            string json;
            try
            {
                json = File.ReadAllText(path, Encoding.UTF8);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                EditorUtility.DisplayDialog(Loc.T("Wczytanie sesji"), Loc.F("Nie udało się odczytać pliku: {0}", ex.Message), Loc.T("OK"));
                return;
            }

            SimulationSession session;
            string error;
            if (!SimulationSessionCodec.TryDecode(json, out session, out error))
            {
                EditorUtility.DisplayDialog(Loc.T("Wczytanie sesji"), error, Loc.T("OK"));
                return;
            }

            loadedSession = session;
            trials = Mathf.Clamp(session.requestedTrials > 0 ? session.requestedTrials : session.completedTrials, 1, SimulationRunner.MaxTrials);
            seed = session.seed;
            Rebuild();
        }

        private void RenderSession()
        {
            if (sessionHost == null)
                return;

            sessionHost.Clear();
            if (loadedSession == null)
                return;

            SimulationSession saved = loadedSession;
            string season = saved.seasonId.Length == 0 ? Loc.T("pula podstawowa") : Loc.F("pora {0}", saved.seasonId);
            string banner = saved.bannerId.Length == 0 ? Loc.T("brak") : saved.bannerId;

            VisualElement body;
            VisualElement card = StudioUi.Card(Loc.F("Wczytana sesja: statua „{0}”, pula „{1}”, {2}", saved.statueName, saved.poolName, season), out body);
            sessionHost.Add(card);

            body.Add(StudioUi.Wrapped(Loc.F("Zapisano: {0}", saved.savedAtUtc), "sn-muted"));
            body.Add(StudioUi.Wrapped(Loc.F("Baner: {0}  •  poziom: {1}  •  mnożnik ilości: ×{2}", banner, saved.ognikLevel, saved.quantityMultiplier), "sn-muted"));
            body.Add(StudioUi.Wrapped(Loc.F("Próby: {0}, ziarno: {1}", saved.completedTrials, saved.seed), "sn-muted"));

            VisualElement stats = StudioUi.Div("sn-stats", "sn-gap-top");
            stats.Add(StudioUi.Stat(StudioUi.Percent(saved.rareOrBetterPercent),
                Loc.F("Rzadkie lub lepsze ({0}+)", EditorText.Rarity((Rarity)Mathf.Clamp(saved.guaranteeMinRarity, 0, 3)))));
            stats.Add(StudioUi.Stat(StudioUi.Percent(saved.normalRareOrBetterPercent), Loc.T("Szansa samej puli")));
            body.Add(stats);

            if (result == null || !result.Success || result.Report == null)
            {
                body.Add(StudioUi.Callout(CalloutKind.Info,
                    Loc.T("Liczba prób i ziarno zostały ustawione z pliku. Uruchom symulację, żeby zobaczyć porównanie z zapisaną sesją.")));
            }
            else
            {
                SessionComparison comparison = SessionComparison.Compare(saved, result.Report, resultBannerId, resultOgnikLevel, resultQuantityMultiplier);
                if (!comparison.SameSetup)
                {
                    body.Add(StudioUi.Callout(CalloutKind.Warning,
                        Loc.T("Zapisana sesja ma inne ustawienia (statua, pora, baner, poziom albo mnożnik) niż bieżący raport, więc różnice mogą wynikać także z nich.")));
                }
                BuildComparison(body, comparison);
            }

            VisualElement buttons = StudioUi.Row("sn-gap-top");
            buttons.Add(StudioUi.Btn(Loc.T("Kopiuj zapisany raport do schowka"), () => EditorGUIUtility.systemCopyBuffer = saved.reportText, null, false, true));
            buttons.Add(StudioUi.Btn(Loc.T("Zamknij wczytaną sesję"), () =>
            {
                loadedSession = null;
                RenderSession();
            }, null, false, true));
            body.Add(buttons);
        }

        private static string Delta(double? value)
        {
            if (!value.HasValue)
                return "—";

            return (value.Value >= 0.0 ? "+" : string.Empty) + StudioUi.Number(value.Value, 2) + " " + Loc.T("pkt proc.");
        }

        private static void BuildComparison(VisualElement body, SessionComparison comparison)
        {
            body.Add(StudioUi.Wrapped(
                Loc.F("Rzadkie lub lepsze: zapisane {0}, teraz {1} ({2})",
                    StudioUi.Percent(comparison.SavedRareOrBetterPercent),
                    StudioUi.Percent(comparison.CurrentRareOrBetterPercent),
                    Delta(comparison.RareOrBetterDelta)), "sn-bold", "sn-gap-top"));

            VisualElement head = StudioUi.Div("sn-table-row", "sn-table-head");
            head.Add(StudioUi.Text(Loc.T("Nagroda"), "sn-cell-name"));
            head.Add(StudioUi.Text(Loc.T("Zapisane"), "sn-cell-num"));
            head.Add(StudioUi.Text(Loc.T("Teraz"), "sn-cell-num"));
            head.Add(StudioUi.Text(Loc.T("Różnica"), "sn-cell-num"));
            body.Add(head);

            foreach (SessionRowComparison row in comparison.Rows)
            {
                VisualElement line = StudioUi.Div("sn-table-row");
                line.Add(StudioUi.Text(row.RewardName + " ×" + row.Amount + " (" + EditorText.Rarity(row.Rarity) + ")", "sn-cell-name"));
                line.Add(StudioUi.Text(row.SavedPercent.HasValue ? StudioUi.Percent(row.SavedPercent.Value) : "—", "sn-cell-num"));
                line.Add(StudioUi.Text(row.CurrentPercent.HasValue ? StudioUi.Percent(row.CurrentPercent.Value) : "—", "sn-cell-num"));
                line.Add(StudioUi.Text(Delta(row.Delta), "sn-cell-num"));
                body.Add(line);
            }
        }

        // ---------------------------------------------------------------- raport

        private void RenderResult()
        {
            if (resultHost == null)
                return;

            resultHost.Clear();
            if (result == null)
                return;

            if (!result.Success)
            {
                resultHost.Add(StudioUi.Callout(CalloutKind.Error, Loc.T("Symulacja się nie uruchomiła:") + "\n" + result.ErrorMessage));
                return;
            }

            SimulationReport report = result.Report;
            string season = report.SeasonId.Length == 0 ? Loc.T("pula podstawowa") : Loc.F("pora {0}", report.SeasonId);

            VisualElement summaryBody;
            VisualElement summary = StudioUi.Card(Loc.F("Raport: statua „{0}”, pula „{1}”, {2}", report.StatueName, report.PoolName, season),
                out summaryBody);
            resultHost.Add(summary);

            summaryBody.Add(StudioUi.Wrapped(
                report.Canceled
                    ? Loc.F("Próby: {0} z {1} (przerwano), ziarno: {2}", report.CompletedTrials, report.RequestedTrials, report.Seed)
                    : Loc.F("Próby: {0}, ziarno: {1}", report.CompletedTrials, report.Seed), "sn-muted"));

            if (report.Canceled)
            {
                summaryBody.Add(StudioUi.Callout(CalloutKind.Warning,
                    Loc.T("Symulacja została przerwana, więc raport obejmuje tylko wykonane próby.")));
            }

            VisualElement stats = StudioUi.Div("sn-stats", "sn-gap-top");
            stats.Add(StudioUi.Stat(StudioUi.Percent(report.RareOrBetterPercent),
                Loc.F("Rzadkie lub lepsze ({0}+)", EditorText.Rarity(report.GuaranteeMinRarity)),
                Loc.T("Odsetek prób, w których wypadła nagroda rzadka lub lepsza (po gwarancji).")));
            stats.Add(StudioUi.Stat(StudioUi.Percent(report.NormalRareOrBetterPercent), Loc.T("Szansa samej puli"),
                Loc.T("To samo, ale bez gwarancji: wynik czystej puli.")));
            if (report.GuaranteeEnabled)
            {
                stats.Add(StudioUi.Stat(report.GuaranteesTriggered + " (" + StudioUi.Percent(report.GuaranteesPercent) + ")",
                    Loc.T("Gwarancja zadziałała")));
            }
            if (report.SoftPityEnabled)
            {
                stats.Add(StudioUi.Stat(report.SoftBoostedPulls.ToString(), Loc.T("Próby z podbitą szansą"),
                    Loc.F("Miękka gwarancja: ile prób miało zwiększoną szansę na rzadką nagrodę (od {0} nietrafień z rzędu). Przez nią wynik „Rzadkie lub lepsze” jest wyższy niż „Szansa samej puli”.", report.SoftPityStart)));
            }
            summaryBody.Add(stats);

            BuildRarityBars(summaryBody, report);
            BuildRewardChart(report);
            BuildTable(report);

            resultHost.Add(StudioUi.Btn(Loc.T("Kopiuj raport do schowka"), () => EditorGUIUtility.systemCopyBuffer = report.ToText()));
        }

        // Dwa paski „podział na rzadkości”: wynik symulacji i szansa samej puli.
        private static void BuildRarityBars(VisualElement parent, SimulationReport report)
        {
            var observed = new double[4];
            var pool = new double[4];
            foreach (SimulationRow row in report.Rows)
            {
                int index = Mathf.Clamp((int)row.Rarity, 0, 3);
                observed[index] += row.ObservedPercent;
                pool[index] += row.NormalChancePercent;
            }

            parent.Add(StudioUi.Text(Loc.T("Podział na rzadkości"), "sn-bold", "sn-gap-top"));
            parent.Add(StudioUi.Text(Loc.T("Wynik symulacji"), "sn-muted", "sn-mini", "sn-gap-top"));
            parent.Add(StackedBar(observed));
            parent.Add(StudioUi.Text(Loc.T("Szansa samej puli"), "sn-muted", "sn-mini", "sn-gap-top"));
            parent.Add(StackedBar(pool));

            VisualElement legend = StudioUi.Row("sn-gap-top");
            for (int i = 0; i < 4; i++)
            {
                Label chip;
                VisualElement chipRoot = StudioUi.Chip((Rarity)i, out chip);
                chipRoot.AddToClassList("sn-gap-right");
                legend.Add(chipRoot);
            }
            parent.Add(legend);
        }

        private static VisualElement StackedBar(double[] percents)
        {
            VisualElement bar = StudioUi.Div("sn-stacked");
            for (int i = 0; i < percents.Length; i++)
            {
                if (percents[i] <= 0.0)
                    continue;

                VisualElement segment = StudioUi.Div("sn-seg");
                StudioUi.SetRarityClass(segment, (Rarity)i);
                segment.style.flexGrow = (float)percents[i];
                segment.tooltip = EditorText.RarityCapitalized((Rarity)i) + ": " + StudioUi.Percent(percents[i]);
                bar.Add(segment);
            }
            return bar;
        }

        // Dla każdej nagrody: pasek wyniku symulacji i biała kreska szansy puli.
        private void BuildRewardChart(SimulationReport report)
        {
            VisualElement body;
            VisualElement card = StudioUi.Card(Loc.T("Wykres rozkładu: wynik kontra szansa puli (biała kreska)"), out body);
            resultHost.Add(card);

            double scale = 0.0;
            foreach (SimulationRow row in report.Rows)
                scale = Math.Max(scale, Math.Max(row.ObservedPercent, row.NormalChancePercent));
            if (scale <= 0.0)
                scale = 1.0;

            foreach (SimulationRow row in report.Rows)
            {
                if (!SearchText.Matches(Ctx.Search, row.RewardName, row.RewardId, EditorText.Rarity(row.Rarity)))
                    continue;

                VisualElement line = StudioUi.Row("sn-chart-row");
                line.Add(StudioUi.Text(row.RewardName + " ×" + row.Amount, "sn-chart-name"));

                VisualElement track = StudioUi.Div("sn-track");
                VisualElement fill = StudioUi.Div("sn-track-fill");
                StudioUi.SetRarityClass(fill, row.Rarity);
                StudioUi.SetFill(fill, row.ObservedPercent / scale * 100.0);
                track.Add(fill);

                VisualElement marker = StudioUi.Div("sn-track-marker");
                marker.style.left = Length.Percent((float)Math.Min(100.0, row.NormalChancePercent / scale * 100.0));
                track.Add(marker);
                line.Add(track);

                line.Add(StudioUi.Text(Loc.F("{0} (pula {1})", StudioUi.Percent(row.ObservedPercent), StudioUi.Percent(row.NormalChancePercent)),
                    "sn-chart-value"));
                body.Add(line);
            }
        }

        private void BuildTable(SimulationReport report)
        {
            var foldout = new Foldout { text = Loc.T("Tabela szczegółowa"), value = false };
            foldout.AddToClassList("sn-card");
            resultHost.Add(foldout);

            VisualElement head = StudioUi.Div("sn-table-row", "sn-table-head");
            head.Add(StudioUi.Text(Loc.T("Nagroda"), "sn-cell-name"));
            head.Add(StudioUi.Text(Loc.T("Ilość"), "sn-cell-num"));
            head.Add(StudioUi.Text(Loc.T("Szansa w puli"), "sn-cell-num"));
            head.Add(StudioUi.Text(Loc.T("Trafienia"), "sn-cell-num"));
            head.Add(StudioUi.Text(Loc.T("Wynik"), "sn-cell-num"));
            head.Add(StudioUi.Text(Loc.T("Z gwarancji"), "sn-cell-num"));
            foldout.Add(head);

            foreach (SimulationRow row in report.Rows)
            {
                VisualElement line = StudioUi.Div("sn-table-row");
                line.Add(StudioUi.Text(row.RewardName + " (" + EditorText.Rarity(row.Rarity) + ")", "sn-cell-name"));
                line.Add(StudioUi.Text(row.Amount.ToString(), "sn-cell-num"));
                line.Add(StudioUi.Text(StudioUi.Percent(row.NormalChancePercent), "sn-cell-num"));
                line.Add(StudioUi.Text(row.Hits.ToString(), "sn-cell-num"));
                line.Add(StudioUi.Text(StudioUi.Percent(row.ObservedPercent), "sn-cell-num"));
                line.Add(StudioUi.Text(row.GuaranteedHits.ToString(), "sn-cell-num"));
                foldout.Add(line);
            }
        }
    }
}
