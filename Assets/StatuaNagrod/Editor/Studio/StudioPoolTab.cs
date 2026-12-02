using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace StatuaNagrod.EditorTools
{
    // Zakładka „Pula”: wpisy puli wybranej statuy i pory (nagroda, ilość, waga), szanse na żywo, gwarancja
    // i ustawienia statuy. Wszystko idzie przez SerializedObject, więc Ctrl+Z działa.
    internal sealed class StudioPoolTab : StudioTab
    {
        private sealed class EntryRow
        {
            public VisualElement Root;
            public VisualElement Strip;
            public Label ChipLabel;
            public VisualElement BarFill;
            public Label BarLabel;
            public Label GuaranteeLabel;
            public VisualElement Details;
            public VisualElement GuaranteeBlock;
            public Button DetailsButton;
        }

        private readonly List<EntryRow> rows = new List<EntryRow>();
        private readonly List<RewardDefinition> rewardChoices = new List<RewardDefinition>();
        private readonly List<string> rewardLabels = new List<string>();
        private readonly HashSet<RewardDefinition> openRewards = new HashSet<RewardDefinition>();
        private readonly List<SerializedObject> extraSerialized = new List<SerializedObject>();

        private VisualElement page;
        private VisualElement issuesHost;
        private VisualElement guaranteeHeader;
        private VisualElement guaranteeInfo;
        private Label weightSumLabel;
        private Label emptySearchLabel;
        private SerializedObject poolSerialized;
        private SerializedObject statueSerialized;
        private RewardPool pool;
        private PullConfig config;

        public StudioPoolTab(StudioContext context) : base(context)
        {
        }

        public override void Dispose()
        {
            DisposeSerialized();
        }

        public override void OnSearchChanged()
        {
            ApplySearch();
        }

        // ---------------------------------------------------------------- budowa

        public override void Rebuild()
        {
            Content.Clear();
            rows.Clear();
            DisposeSerialized();

            page = StudioUi.Div("sn-page");
            Content.Add(page);

            StatueDefinition statue = Ctx.Statue;
            if (statue == null)
            {
                page.Add(StudioUi.Text(
                    Loc.T("W projekcie nie ma jeszcze żadnej statuy. Utwórz ją (prawy klik w oknie Project → Create → Statua Nagród → Statua) albo wybierz Tools → Statua Nagród → Utwórz przykładowe dane."), "sn-empty"));
                return;
            }

            LoadRewardChoices();
            pool = statue.GetPoolForSeason(Ctx.SeasonId);
            statueSerialized = new SerializedObject(statue);
            config = PullConfigFactory.FromStatue(statue, Ctx.SeasonId);

            BuildSummary(statue);

            issuesHost = StudioUi.Div();
            page.Add(issuesHost);

            if (pool != null)
            {
                poolSerialized = new SerializedObject(pool);
                BuildEntriesCard();
            }
            else
            {
                page.Add(StudioUi.Callout(CalloutKind.Warning,
                    Loc.T("Ta statua nie ma przypisanej puli. Przypisz ją w polu Base Pool (sekcja „Ustawienia statuy” poniżej).")));
            }

            page.Add(StudioLookCard.Build(statue, extraSerialized));

            BuildGuaranteeCard();
            BuildRateUpCard();
            BuildSettings(statue);

            page.Add(StudioUi.Btn(Loc.T("Zapisz zmiany na dysk (jak Ctrl+S)"), () => AssetDatabase.SaveAssets()));

            // Zmiany statuy (np. podmiana puli w ustawieniach) i puli spoza tego okna odświeżają widok.
            // Jeden element może śledzić tylko jeden SerializedObject, więc pula ma własny, niewidoczny element.
            page.TrackSerializedObjectValue(statueSerialized, OnStatueChanged);
            if (poolSerialized != null)
            {
                var poolTracker = new VisualElement();
                poolTracker.style.display = DisplayStyle.None;
                page.Add(poolTracker);
                poolTracker.TrackSerializedObjectValue(poolSerialized, OnPoolChanged);
            }

            UpdateLive();
        }

        private void BuildSummary(StatueDefinition statue)
        {
            VisualElement body;
            VisualElement card = StudioUi.Card(null, out body);
            page.Add(card);

            VisualElement top = StudioUi.Row();
            top.Add(StudioUi.Text(statue.DisplayName, "sn-card-title", "sn-grow"));
            if (pool != null)
                top.Add(StudioUi.Btn(Loc.T("Pokaż pulę w Project"), () => StudioUi.Ping(pool), null, false, true));
            top.Add(StudioUi.Btn(Loc.T("Nowa statua"), () =>
            {
                Ctx.StartStatueCreator = true;
                Root.schedule.Execute(() =>
                {
                    if (Ctx.GoToTab != null)
                        Ctx.GoToTab(StudioTabIndex.Start);
                });
            }, Loc.T("Otwiera formularz nowej statuy z własną pulą dropów, bannerami i ceną."), false, true));
            body.Add(top);

            body.Add(StudioUi.Wrapped(
                Loc.F("Koszt: {0} za próbę. Przycisk ×{1} kosztuje {2}. Edytowana pula: {3}.",
                    config.Currency.Format(config.CostPerPull), config.MultiPullCount, config.Currency.Format(config.MultiPullCost),
                    pool != null ? pool.DisplayName : Loc.T("brak")), "sn-muted"));

            if (!string.IsNullOrEmpty(Ctx.SeasonId) && pool != null && pool == statue.BasePool)
            {
                body.Add(StudioUi.Callout(CalloutKind.Info,
                    Loc.F("Pora {0} nie ma własnej puli, więc gra używa puli podstawowej. Zmiany poniżej dotyczą puli podstawowej. Własną pulę pory przypiszesz w „Ustawienia statuy” (Season Pools).", Ctx.SeasonId)));
            }
        }

        private void BuildEntriesCard()
        {
            VisualElement body;
            VisualElement card = StudioUi.Card(Loc.T("Nagrody w puli"), out body);
            page.Add(card);

            VisualElement head = StudioUi.Div("sn-entries-head");
            head.Add(StudioUi.Text(Loc.T("Nagroda"), "sn-col-name"));
            head.Add(StudioUi.Text(Loc.T("Rzadkość"), "sn-col-rarity"));
            head.Add(StudioUi.Text(Loc.T("Ilość"), "sn-col-num"));
            head.Add(StudioUi.Text(Loc.T("Waga"), "sn-col-num"));
            head.Add(StudioUi.Text(Loc.T("Szansa"), "sn-col-chance"));
            guaranteeHeader = StudioUi.Text(Loc.T("Z gwarancją"), "sn-col-guar");
            head.Add(guaranteeHeader);
            head.Add(StudioUi.Div("sn-col-actions"));
            body.Add(head);

            SerializedProperty entries = poolSerialized.FindProperty("entries");
            for (int i = 0; i < entries.arraySize; i++)
            {
                EntryRow row = BuildRow(i);
                rows.Add(row);
                body.Add(row.Root);
            }

            emptySearchLabel = StudioUi.Text(Loc.T("Żaden wpis nie pasuje do wyszukiwania."), "sn-muted");
            emptySearchLabel.style.display = DisplayStyle.None;
            body.Add(emptySearchLabel);

            VisualElement footer = StudioUi.Row("sn-gap-top");
            footer.Add(StudioUi.Btn(Loc.T("Dodaj wpis"), AddEmptyEntry));
            footer.Add(StudioUi.Btn(Loc.T("Nowa nagroda"), AddNewRewardEntry,
                Loc.T("Tworzy nową nagrodę (plik w Project) z unikalnym ID i od razu dodaje ją do tej puli.")));
            footer.Add(StudioUi.Div("sn-grow"));
            weightSumLabel = StudioUi.Text(string.Empty, "sn-muted");
            footer.Add(weightSumLabel);
            body.Add(footer);

            body.Add(StudioUi.Wrapped(
                Loc.T("Szansa = waga ÷ suma wag. Wagi 7, 2 i 1 dają te same szanse co 70, 20 i 10. Okno, symulator i gra liczą szanse tą samą regułą."), "sn-muted", "sn-mini", "sn-gap-top"));
        }

        private EntryRow BuildRow(int index)
        {
            SerializedProperty entry = poolSerialized.FindProperty("entries").GetArrayElementAtIndex(index);
            var rewardNow = entry.FindPropertyRelative("reward").objectReferenceValue as RewardDefinition;

            var row = new EntryRow();
            row.Root = StudioUi.Div("sn-entry");
            VisualElement line = StudioUi.Div("sn-entry-line");
            row.Root.Add(line);

            row.Strip = StudioUi.Div("sn-entry-strip");
            line.Add(row.Strip);

            // Nagroda: lista rozwijana z nazwami wszystkich nagród z projektu (bez okna wyboru obiektu).
            var rewardDropdown = new DropdownField();
            rewardDropdown.AddToClassList("sn-col-name");
            rewardDropdown.choices = rewardLabels;
            rewardDropdown.SetValueWithoutNotify(rewardLabels[ChoiceIndex(rewardNow)]);
            rewardDropdown.RegisterValueChangedCallback(evt =>
            {
                int chosen = rewardDropdown.index;
                RewardDefinition picked = chosen > 0 && chosen <= rewardChoices.Count ? rewardChoices[chosen - 1] : null;
                Edit(so => so.FindProperty("entries").GetArrayElementAtIndex(index)
                    .FindPropertyRelative("reward").objectReferenceValue = picked);

                if (row.Details != null && row.Details.style.display == DisplayStyle.Flex)
                    BuildDetails(row, index);
            });
            line.Add(rewardDropdown);

            VisualElement chipHost = StudioUi.Div("sn-col-rarity");
            Label chipLabel;
            chipHost.Add(StudioUi.Chip(rewardNow != null ? rewardNow.Rarity : Rarity.Common, out chipLabel));
            row.ChipLabel = chipLabel;
            line.Add(chipHost);

            line.Add(NumberField(entry.FindPropertyRelative("amount").intValue, 1, index, "amount"));
            line.Add(NumberField(entry.FindPropertyRelative("weight").intValue, 0, index, "weight"));

            VisualElement chance = StudioUi.PercentBar(out row.BarFill, out row.BarLabel);
            chance.AddToClassList("sn-col-chance");
            line.Add(chance);

            row.GuaranteeLabel = StudioUi.Text("—", "sn-col-guar", "sn-muted");
            line.Add(row.GuaranteeLabel);

            VisualElement actions = StudioUi.Div("sn-col-actions");
            row.DetailsButton = StudioUi.Btn(Loc.T("Szczegóły"), () => ToggleDetails(row, index), Loc.T("Dane nagrody i własna siła w gwarancji."), false, true);
            actions.Add(row.DetailsButton);
            Button remove = StudioUi.Btn("×", () => RemoveEntry(index), Loc.T("Usuń wpis z puli (Ctrl+Z go przywróci)."), false, true);
            remove.AddToClassList("sn-button-danger");
            actions.Add(remove);
            line.Add(actions);

            row.Details = StudioUi.Div("sn-entry-details");
            row.Details.style.display = DisplayStyle.None;
            row.Root.Add(row.Details);

            if (rewardNow != null && openRewards.Contains(rewardNow))
                ShowDetails(row, index);

            return row;
        }

        private IntegerField NumberField(int value, int minimum, int index, string propertyName)
        {
            var field = new IntegerField();
            field.AddToClassList("sn-col-num");
            field.SetValueWithoutNotify(value);
            field.RegisterValueChangedCallback(evt =>
            {
                int clamped = Math.Max(minimum, evt.newValue);
                if (clamped != evt.newValue)
                    field.SetValueWithoutNotify(clamped);

                Edit(so => so.FindProperty("entries").GetArrayElementAtIndex(index)
                    .FindPropertyRelative(propertyName).intValue = clamped);
            });
            return field;
        }

        // ---------------------------------------------------------------- szczegóły wpisu

        private void ToggleDetails(EntryRow row, int index)
        {
            if (row.Details.style.display == DisplayStyle.Flex)
            {
                var reward = CurrentReward(index);
                if (reward != null)
                    openRewards.Remove(reward);
                row.Details.style.display = DisplayStyle.None;
                row.Details.Clear();
                return;
            }

            ShowDetails(row, index);
        }

        private void ShowDetails(EntryRow row, int index)
        {
            var reward = CurrentReward(index);
            if (reward != null)
                openRewards.Add(reward);

            row.Details.style.display = DisplayStyle.Flex;
            BuildDetails(row, index);
        }

        private void BuildDetails(EntryRow row, int index)
        {
            row.Details.Clear();
            row.GuaranteeBlock = null;

            RewardDefinition reward = CurrentReward(index);
            if (reward == null)
            {
                row.Details.Add(StudioUi.Text(Loc.T("Wybierz nagrodę z listy, żeby edytować jej dane."), "sn-muted"));
                return;
            }

            openRewards.Add(reward);

            var rewardSerialized = new SerializedObject(reward);
            extraSerialized.Add(rewardSerialized);
            foreach (string name in new[] { "id", "displayName", "icon", "rarity" })
            {
                var field = new PropertyField(rewardSerialized.FindProperty(name));
                field.Bind(rewardSerialized);
                row.Details.Add(field);
            }
            row.Details.TrackSerializedObjectValue(rewardSerialized, changed => UpdateLive());

            // Własna siła w próbie gwarantowanej: suwak 0-100 (zapisany w setnych, 10000 = 100).
            VisualElement block = StudioUi.Div("sn-gap-top");
            row.GuaranteeBlock = block;
            SerializedProperty entry = poolSerialized.FindProperty("entries").GetArrayElementAtIndex(index);
            bool custom = entry.FindPropertyRelative("customGuaranteeWeight").boolValue;
            int strength = entry.FindPropertyRelative("guaranteeWeight").intValue;

            block.Add(StudioUi.Text(Loc.T("Gwarancja"), "sn-bold"));

            var slider = new Slider(0f, 100f) { showInputField = true };
            slider.SetValueWithoutNotify(strength / 100f);
            slider.SetEnabled(custom);
            slider.RegisterValueChangedCallback(evt =>
            {
                int hundredths = Mathf.RoundToInt(evt.newValue * 100f);
                Edit(so => so.FindProperty("entries").GetArrayElementAtIndex(index)
                    .FindPropertyRelative("guaranteeWeight").intValue = hundredths);
            });

            var toggle = new Toggle(Loc.T("Własna siła tej nagrody w próbie gwarantowanej")) { value = custom };
            toggle.RegisterValueChangedCallback(evt =>
            {
                slider.SetEnabled(evt.newValue);
                Edit(so => so.FindProperty("entries").GetArrayElementAtIndex(index)
                    .FindPropertyRelative("customGuaranteeWeight").boolValue = evt.newValue);
            });

            block.Add(toggle);
            block.Add(slider);
            block.Add(StudioUi.Wrapped(
                Loc.T("Odznaczone: siła liczona ze zwykłej wagi. Szansa w gwarancji = siła ÷ suma sił uprawnionych nagród (podgląd w kolumnie „Z gwarancją”)."), "sn-muted", "sn-mini"));
            row.Details.Add(block);
        }

        // ---------------------------------------------------------------- edycja

        // Jedna zmiana w puli: odśwież dane, zmień, zapisz do SerializedObject (z cofaniem), odśwież widok.
        private void Edit(Action<SerializedObject> change)
        {
            if (poolSerialized == null)
                return;

            poolSerialized.Update();
            change(poolSerialized);
            poolSerialized.ApplyModifiedProperties();
            UpdateLive();
        }

        private void AddEmptyEntry()
        {
            Edit(so => AddEntry(so.FindProperty("entries"), null));
            ScheduleRebuild();
        }

        private void AddNewRewardEntry()
        {
            RewardDefinition created = StatuaNagrodWindow.CreateNewReward(pool);
            if (created == null)
                return;

            Edit(so => AddEntry(so.FindProperty("entries"), created));
            openRewards.Add(created);
            ScheduleRebuild();
        }

        private void RemoveEntry(int index)
        {
            Edit(so => so.FindProperty("entries").DeleteArrayElementAtIndex(index));
            ScheduleRebuild();
        }

        // Dodaje wpis na koniec puli. Wartości ustawiamy wprost, bo Unity kopiuje do nowego elementu poprzedni wpis.
        private static void AddEntry(SerializedProperty entries, RewardDefinition reward)
        {
            int at = entries.arraySize;
            entries.InsertArrayElementAtIndex(at);
            SerializedProperty added = entries.GetArrayElementAtIndex(at);
            added.FindPropertyRelative("reward").objectReferenceValue = reward;
            added.FindPropertyRelative("amount").intValue = 1;
            added.FindPropertyRelative("weight").intValue = 1;
            added.FindPropertyRelative("customGuaranteeWeight").boolValue = false;
            added.FindPropertyRelative("guaranteeWeight").intValue = 0;
        }

        private void ScheduleRebuild()
        {
            Root.schedule.Execute(Rebuild);
        }

        private void OnStatueChanged(SerializedObject changed)
        {
            StatueDefinition statue = Ctx.Statue;
            if (statue == null)
                return;

            if (statue.GetPoolForSeason(Ctx.SeasonId) != pool)
            {
                ScheduleRebuild();
                return;
            }

            UpdateLive();
        }

        private void OnPoolChanged(SerializedObject changed)
        {
            if (poolSerialized == null)
                return;

            if (poolSerialized.FindProperty("entries").arraySize != rows.Count)
            {
                ScheduleRebuild();
                return;
            }

            UpdateLive();
        }

        // ---------------------------------------------------------------- gwarancja i ustawienia

        private void BuildGuaranteeCard()
        {
            VisualElement body;
            VisualElement card = StudioUi.Card(Loc.T("Gwarancja"), out body);
            page.Add(card);

            // Pola rysowane po jednym, żeby etykiety i podpowiedzi przechodziły przez Loc (atrybuty [Header] i [Tooltip] danych są po polsku).
            SerializedProperty guarantee = statueSerialized.FindProperty("guarantee");
            AddField(body, guarantee, "enabled", Loc.T("Włączona"), Loc.T("Włącza twardą gwarancję rzadkiej nagrody."));
            AddField(body, guarantee, "threshold", Loc.T("Próg (N)"), Loc.T("N: po N-1 kolejnych nietrafieniach próba numer N przyznaje nagrodę rzadką lub lepszą."));
            AddField(body, guarantee, "minRarity", Loc.T("Najniższa rzadkość"), Loc.T("Najniższa rzadkość, która liczy się jako trafienie (rzadka lub lepsza)."));
            body.Add(StudioUi.Text(Loc.T("Miękka gwarancja (działa tylko przy włączonej gwarancji)"), "sn-muted", "sn-gap-top"));
            AddField(body, guarantee, "softEnabled", Loc.T("Miękka gwarancja włączona"), Loc.T("Włączone: po kilku nietrafieniach z rzędu szansa na nagrodę rzadką lub lepszą zaczyna rosnąć, jeszcze zanim zadziała twarda gwarancja."));
            AddField(body, guarantee, "softStart", Loc.T("Start po nietrafieniach"), Loc.T("Po ilu nietrafieniach z rzędu zaczyna rosnąć szansa. Musi być mniejsze niż N-1, inaczej twarda gwarancja ją wyprzedzi."));
            AddField(body, guarantee, "softStepPercent", Loc.T("Krok (pkt proc.)"), Loc.T("O ile punktów procentowych rośnie szansa na rzadką lub lepszą z każdym kolejnym nietrafieniem (np. 5 = o 5 punktów)."));

            guaranteeInfo = StudioUi.Div("sn-gap-top");
            body.Add(guaranteeInfo);
        }

        // Zwiększona szansa wybranych nagród zależna od poziomu Ognika (poziom podaje gra, podgląd jest w nagłówku okna).
        private void BuildRateUpCard()
        {
            VisualElement body;
            VisualElement card = StudioUi.Card(Loc.F("Zwiększona szansa (poziom: {0})", Ctx.LevelName), out body);
            page.Add(card);

            body.Add(StudioUi.Wrapped(
                Loc.T("Wybrane nagrody dostają więcej wagi z każdym poziomem. Poziom ustawia gra (PlayerStateHolder.SetOgnikLevel). Tabela powyżej pokazuje czystą pulę; efekt zobaczysz w Kalkulatorze i Symulatorze po wpisaniu poziomu w nagłówku okna."),
                "sn-muted"));

            SerializedProperty rateUp = statueSerialized.FindProperty("rateUp");
            AddField(body, rateUp, "levelName", Loc.T("Nazwa poziomu"), Loc.T("Twoja nazwa poziomu, np. imię towarzysza. Pokazuje się w oknie gracza i w Studio. Puste = „Poziom”."));
            AddField(body, rateUp, "enabled", Loc.T("Włączona"), Loc.T("Włącza zwiększoną szansę wybranych nagród."));
            AddField(body, rateUp, "maxLevel", Loc.T("Maks. poziom"), Loc.T("Poziom powyżej tej wartości nie daje już większej szansy."));
            AddField(body, rateUp, "rules", Loc.T("Reguły"), Loc.T("Które nagrody rosną i o ile procent na poziom."));
        }

        // Jedno pole z własną (przetłumaczoną) etykietą i podpowiedzią. Podpowiedź trafia też do elementów wewnątrz pola,
        // bo Unity podpina tam polskie [Tooltip] z danych.
        private void AddField(VisualElement parent, SerializedProperty owner, string name, string label, string tooltip)
        {
            SerializedProperty property = owner.FindPropertyRelative(name);
            if (property == null)
                return;

            var field = new PropertyField(property, label);
            field.Bind(statueSerialized);
            field.tooltip = tooltip;
            parent.Add(field);
            field.schedule.Execute(() => field.Query<VisualElement>().ForEach(element => element.tooltip = tooltip));
        }

        private void BuildSettings(StatueDefinition statue)
        {
            var foldout = new Foldout { text = Loc.T("Ustawienia statuy (ID, nazwa, koszt, pule, pory, materiały)"), value = false };
            foldout.AddToClassList("sn-card");
            foldout.Add(new InspectorElement(statue));
            page.Add(foldout);
        }

        // ---------------------------------------------------------------- odświeżanie widoku

        // Przelicza szanse, kolory, kolumnę gwarancji i listę problemów, bez przebudowy wierszy
        // (żeby pole, w którym akurat piszesz, nie traciło fokusu).
        private void UpdateLive()
        {
            StatueDefinition statue = Ctx.Statue;
            if (statue == null || statueSerialized == null)
                return;

            config = PullConfigFactory.FromStatue(statue, Ctx.SeasonId);
            GuaranteeRule rule = config.Guarantee;
            double[] normal = PoolChances.ForNormalPull(config);
            double[] guaranteed = PoolChances.ForGuaranteedPull(config);
            bool aligned = config.Entries.Count == rows.Count;

            if (guaranteeHeader != null)
                guaranteeHeader.style.display = rule.Enabled ? DisplayStyle.Flex : DisplayStyle.None;

            long totalWeight = 0;
            for (int i = 0; i < config.Entries.Count; i++)
                totalWeight += Math.Max(0, config.Entries[i].Weight);

            for (int i = 0; i < rows.Count; i++)
            {
                EntryRow row = rows[i];
                RewardDefinition reward = CurrentReward(i);
                Rarity rarity = reward != null ? reward.Rarity : Rarity.Common;

                StudioUi.SetRarityClass(row.Strip, rarity);
                StudioUi.SetRarityClass(row.ChipLabel, rarity);
                StudioUi.SetRarityClass(row.BarFill, rarity);
                row.ChipLabel.text = reward != null ? EditorText.RarityCapitalized(rarity) : "—";

                double percent = aligned ? normal[i] : 0.0;
                StudioUi.SetFill(row.BarFill, percent);
                row.BarLabel.text = aligned ? StudioUi.Percent(percent) : "-";

                bool eligible = rule.Enabled && reward != null && rule.IsRareOrBetter(rarity);
                row.GuaranteeLabel.style.display = rule.Enabled ? DisplayStyle.Flex : DisplayStyle.None;
                row.GuaranteeLabel.text = eligible && aligned ? StudioUi.Percent(guaranteed[i]) : "—";
                row.GuaranteeLabel.tooltip = eligible
                    ? Loc.T("Szansa tej nagrody w próbie gwarantowanej.")
                    : Loc.T("Ta nagroda nie wypada z gwarancji: rzadkość niższa niż minimalna albo brak nagrody.");

                if (row.GuaranteeBlock != null)
                    row.GuaranteeBlock.style.display = eligible ? DisplayStyle.Flex : DisplayStyle.None;
            }

            if (weightSumLabel != null)
                weightSumLabel.text = Loc.F("Suma wag: {0}", totalWeight);

            RefreshGuaranteeInfo(rule);
            RefreshIssues(statue);
            ApplySearch();
        }

        private void RefreshGuaranteeInfo(GuaranteeRule rule)
        {
            guaranteeInfo.Clear();
            if (rule.Enabled)
            {
                guaranteeInfo.Add(StudioUi.Callout(CalloutKind.Info,
                    Loc.F("Włączona: próba nr {0} po {1} nietrafieniach z rzędu przyznaje nagrodę {2} lub lepszą. Licznik jest osobny dla każdej statuy i przechodzi między porami.",
                        rule.Threshold, rule.Threshold - 1, EditorText.Rarity(rule.MinRarity))));
            }
            else
            {
                guaranteeInfo.Add(StudioUi.Text(Loc.T("Wyłączona. Włączysz ją polem Enabled."), "sn-muted"));
            }
        }

        private void RefreshIssues(StatueDefinition statue)
        {
            issuesHost.Clear();
            List<ValidationIssue> issues = PoolValidator.Validate(config);
            if (issues.Count == 0)
            {
                issuesHost.Add(StudioUi.Callout(CalloutKind.Ok, Loc.T("Pula jest poprawna: losowanie i symulacja ruszą bez błędów.")));
                return;
            }

            foreach (ValidationIssue issue in issues)
            {
                CalloutKind kind = issue.Severity == IssueSeverity.Error ? CalloutKind.Error : CalloutKind.Warning;
                UnityEngine.Object target = ProjectValidator.ResolveTarget(statue, pool, issue);
                issuesHost.Add(StudioUi.CalloutWithPing(kind, issue.Message, target));
            }
        }

        private void ApplySearch()
        {
            int visible = 0;
            for (int i = 0; i < rows.Count; i++)
            {
                RewardDefinition reward = CurrentReward(i);
                bool show = reward == null
                    ? string.IsNullOrWhiteSpace(Ctx.Search)
                    : SearchText.Matches(Ctx.Search, reward.DisplayName, reward.Id, EditorText.Rarity(reward.Rarity));

                rows[i].Root.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
                if (show)
                    visible++;
            }

            if (emptySearchLabel != null)
            {
                bool nothing = rows.Count > 0 && visible == 0;
                emptySearchLabel.style.display = nothing ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }

        // ---------------------------------------------------------------- pomocnicze

        private RewardDefinition CurrentReward(int index)
        {
            if (poolSerialized == null)
                return null;

            SerializedProperty entries = poolSerialized.FindProperty("entries");
            if (index < 0 || index >= entries.arraySize)
                return null;

            return entries.GetArrayElementAtIndex(index).FindPropertyRelative("reward").objectReferenceValue as RewardDefinition;
        }

        private void LoadRewardChoices()
        {
            rewardChoices.Clear();
            rewardLabels.Clear();

            foreach (string guid in AssetDatabase.FindAssets("t:RewardDefinition"))
            {
                var reward = AssetDatabase.LoadAssetAtPath<RewardDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (reward != null)
                    rewardChoices.Add(reward);
            }

            rewardChoices.Sort((a, b) =>
            {
                int byName = string.Compare(a.DisplayName, b.DisplayName, StringComparison.OrdinalIgnoreCase);
                return byName != 0 ? byName : string.Compare(a.Id, b.Id, StringComparison.OrdinalIgnoreCase);
            });

            // Nagrody już użyte w puli, a spoza listy (np. wczytane inaczej), też muszą być do wyboru.
            RewardPool current = Ctx.Statue != null ? Ctx.Statue.GetPoolForSeason(Ctx.SeasonId) : null;
            if (current != null)
            {
                foreach (PoolEntry entry in current.Entries)
                {
                    if (entry != null && entry.reward != null && !rewardChoices.Contains(entry.reward))
                        rewardChoices.Add(entry.reward);
                }
            }

            rewardLabels.Add(Loc.T("(wybierz nagrodę)"));
            var used = new HashSet<string>(StringComparer.Ordinal) { rewardLabels[0] };
            foreach (RewardDefinition reward in rewardChoices)
            {
                string id = string.IsNullOrWhiteSpace(reward.Id) ? Loc.T("brak ID") : reward.Id;
                string label = reward.DisplayName + "  ·  " + id;
                while (!used.Add(label))
                    label += " ";
                rewardLabels.Add(label);
            }
        }

        private int ChoiceIndex(RewardDefinition reward)
        {
            if (reward == null)
                return 0;

            int index = rewardChoices.IndexOf(reward);
            return index >= 0 ? index + 1 : 0;
        }

        private void DisposeSerialized()
        {
            if (poolSerialized != null)
            {
                poolSerialized.Dispose();
                poolSerialized = null;
            }

            if (statueSerialized != null)
            {
                statueSerialized.Dispose();
                statueSerialized = null;
            }

            foreach (SerializedObject item in extraSerialized)
                item.Dispose();
            extraSerialized.Clear();
        }
    }
}
