using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace StatuaNagrod.EditorTools
{
    // Okno do edycji pul i testowania szans: Tools → Statua Nagród → Okno edytora.
    //
    // Zakładki:
    //  - Pula: wybór statuy i pory, edycja wpisów (nagroda, ilość, waga), szanse na żywo, błędy z nazwą statuy i puli.
    //  - Materiały: materiały z pokonanych potworów, ich dropy, materiały statuy, podgląd puli kombinacji (MaterialsTab).
    //  - Symulator: losuje N razy na osobnym stanie (nie zużywa żetonów gracza) i pokazuje raport.
    //  - Kontrola projektu: sprawdza wszystkie statuy i nagrody naraz.
    //
    // Szanse liczy PoolChances (reguła waga / suma wag), czyli tak samo jak gra i symulator.
    public sealed class StatuaNagrodWindow : EditorWindow
    {
        private const int TabPool = 0;
        private const int TabMaterials = 1;
        private const int TabSimulator = 2;
        private const int TabCheck = 3;

        private static readonly string[] TabNames = { "Pula", "Materiały", "Symulator", "Kontrola projektu" };

        [SerializeField] private int tab;
        [SerializeField] private StatueDefinition selectedStatue;
        [SerializeField] private string selectedSeasonId = string.Empty;
        [SerializeField] private int simTrials = 100000;
        [SerializeField] private int simSeed = 12345;
        [SerializeField] private bool showStatueSettings;

        private readonly List<StatueDefinition> statues = new List<StatueDefinition>();
        private readonly HashSet<RewardDefinition> expandedRewards = new HashSet<RewardDefinition>();

        private SerializedObject poolSerialized;
        private SerializedObject statueSerialized;
        private readonly MaterialsTab materialsTab = new MaterialsTab();

        private Vector2 poolScroll;
        private Vector2 simScroll;
        private Vector2 checkScroll;

        private SimulationResult simResult;
        private bool simQueued;
        private List<ProjectIssue> projectIssues;

        private GUIStyle boldLabel;
        private GUIStyle rightLabel;
        private GUIStyle wrapLabel;

        [MenuItem("Tools/Statua Nagród/Okno edytora")]
        public static void ShowWindow()
        {
            Open(TabPool);
        }

        [MenuItem("Tools/Statua Nagród/Symulator")]
        public static void ShowSimulator()
        {
            Open(TabSimulator);
        }

        private static void Open(int tabIndex)
        {
            var window = GetWindow<StatuaNagrodWindow>(false, "Statua Nagród");
            window.minSize = new Vector2(700, 460);
            window.tab = tabIndex;

            var selected = Selection.activeObject as StatueDefinition;
            if (selected != null)
            {
                window.selectedStatue = selected;
                window.selectedSeasonId = string.Empty;
            }

            window.RefreshStatues();
            window.Show();
        }

        private void OnEnable()
        {
            RefreshStatues();
            Undo.undoRedoPerformed += OnUndoRedo;
        }

        private void OnDisable()
        {
            Undo.undoRedoPerformed -= OnUndoRedo;
            DisposeSerialized();
            materialsTab.Dispose();
        }

        // Ctrl+Z / Ctrl+Y zmienia pulę poza naszym paskiem „Cofnij usunięcie”, więc pasek chowamy,
        // żeby przycisk nie przywrócił wpisu, który Ctrl+Z już przywrócił (byłby duplikat).
        private void OnUndoRedo()
        {
            removedEntries.Clear();
            materialsTab.OnUndoRedo();
            Repaint();
        }

        private void OnProjectChange()
        {
            RefreshStatues();
            materialsTab.OnProjectChange();
            projectIssues = null;
            Repaint();
        }

        private void OnSelectionChange()
        {
            var selected = Selection.activeObject as StatueDefinition;
            if (selected != null && statues.Contains(selected) && selected != selectedStatue)
            {
                selectedStatue = selected;
                selectedSeasonId = string.Empty;
                Repaint();
            }
        }

        // ---------------------------------------------------------------- OnGUI

        private void OnGUI()
        {
            EnsureStyles();

            if (statues.Count > 0 && selectedStatue != null)
                DrawStatuePicker();

            tab = GUILayout.Toolbar(tab, TabNames);
            GUILayout.Space(4);

            switch (tab)
            {
                case TabMaterials:
                    materialsTab.Draw(selectedStatue);
                    break;
                case TabSimulator:
                    DrawSimulatorTab();
                    break;
                case TabCheck:
                    DrawCheckTab();
                    break;
                default:
                    DrawPoolTab();
                    break;
            }
        }

        private void EnsureStyles()
        {
            if (boldLabel != null)
                return;

            boldLabel = new GUIStyle(EditorStyles.boldLabel);
            rightLabel = new GUIStyle(EditorStyles.label) { alignment = TextAnchor.MiddleRight };
            wrapLabel = new GUIStyle(EditorStyles.label) { wordWrap = true };
        }

        private void DrawNoStatue()
        {
            EditorGUILayout.HelpBox(
                "W projekcie nie ma jeszcze żadnej statuy. Utwórz ją: prawy klik w oknie Project → Create → Statua Nagród → Statua, " +
                "albo wybierz Tools → Statua Nagród → Utwórz przykładowe dane.", MessageType.Info);
            if (GUILayout.Button("Odśwież listę statu", GUILayout.Width(160)))
                RefreshStatues();
        }

        // ---------------------------------------------------------------- wybór statuy i pory

        private void RefreshStatues()
        {
            statues.Clear();

            var paths = new List<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:StatueDefinition"))
                paths.Add(AssetDatabase.GUIDToAssetPath(guid));
            paths.Sort(string.CompareOrdinal);

            foreach (string path in paths)
            {
                StatueDefinition statue = AssetDatabase.LoadAssetAtPath<StatueDefinition>(path);
                if (statue != null)
                    statues.Add(statue);
            }

            if (selectedStatue == null || !statues.Contains(selectedStatue))
            {
                selectedStatue = statues.Count > 0 ? statues[0] : null;
                selectedSeasonId = string.Empty;
                DisposeSerialized();
            }
        }

        private void DrawStatuePicker()
        {
            var labels = new string[statues.Count];
            for (int i = 0; i < labels.Length; i++)
            {
                string id = statues[i].Id;
                labels[i] = statues[i].DisplayName.Replace('/', '-') + " (" + (string.IsNullOrWhiteSpace(id) ? "brak ID" : id) + ")";
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                int current = Mathf.Max(0, statues.IndexOf(selectedStatue));
                int next = EditorGUILayout.Popup("Statua", current, labels);
                if (next != current)
                {
                    selectedStatue = statues[next];
                    selectedSeasonId = string.Empty;
                    DisposeSerialized();
                }

                if (GUILayout.Button("Odśwież", GUILayout.Width(70)))
                    RefreshStatues();
                if (GUILayout.Button("Pokaż w Project", GUILayout.Width(110)))
                    SelectAndPing(selectedStatue);
            }

            DrawSeasonPicker();
        }

        private void DrawSeasonPicker()
        {
            var ids = new List<string> { string.Empty };
            var labels = new List<string> { "Pula podstawowa (bez pory)" };

            foreach (SeasonPoolSlot slot in selectedStatue.SeasonPools)
            {
                if (slot == null || string.IsNullOrEmpty(slot.seasonId) || ids.Contains(slot.seasonId))
                    continue;

                bool hasOwnPool = slot.pool != null && !slot.pool.IsEmpty;
                ids.Add(slot.seasonId);
                labels.Add("Pora " + slot.seasonId + (hasOwnPool ? string.Empty : " (bez własnej puli, używa podstawowej)"));
            }

            int current = Mathf.Max(0, ids.IndexOf(selectedSeasonId ?? string.Empty));
            int next = EditorGUILayout.Popup("Pora", current, labels.ToArray());
            selectedSeasonId = ids[next];
        }

        private static void SelectAndPing(UnityEngine.Object target)
        {
            if (target == null)
                return;

            Selection.activeObject = target;
            EditorGUIUtility.PingObject(target);
        }

        // ---------------------------------------------------------------- zakładka Pula

        private void DrawPoolTab()
        {
            if (selectedStatue == null)
            {
                DrawNoStatue();
                return;
            }

            PullConfig config = PullConfigFactory.FromStatue(selectedStatue, selectedSeasonId);
            RewardPool pool = selectedStatue.GetPoolForSeason(selectedSeasonId);

            using (var scroll = new EditorGUILayout.ScrollViewScope(poolScroll))
            {
                poolScroll = scroll.scrollPosition;

                DrawSummary(config, pool);
                DrawIssues(config, pool);

                if (pool != null)
                {
                    DrawEntries(config, pool);
                }
                else
                {
                    EditorGUILayout.HelpBox(
                        "Ta statua nie ma przypisanej puli. Przypisz ją w polu Base Pool (sekcja „Ustawienia statuy” poniżej).",
                        MessageType.Warning);
                }

                GUILayout.Space(8);
                DrawGuaranteeBox(config);
                GUILayout.Space(8);
                DrawStatueSettings();
            }
        }

        private void DrawSummary(PullConfig config, RewardPool pool)
        {
            EditorGUILayout.LabelField(
                "Koszt: " + config.CostPerPull + " żeton(ów) za próbę. Przycisk ×" + config.MultiPullCount +
                " kosztuje " + config.MultiPullCost + ".", wrapLabel);

            if (pool != null)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField("Edytowana pula: " + pool.DisplayName, boldLabel);
                    if (GUILayout.Button("Pokaż w Project", GUILayout.Width(110)))
                        SelectAndPing(pool);
                }
            }

            if (!string.IsNullOrEmpty(selectedSeasonId) && pool != null && pool == selectedStatue.BasePool)
            {
                EditorGUILayout.HelpBox(
                    "Pora " + selectedSeasonId + " nie ma własnej puli, więc gra używa puli podstawowej. " +
                    "Zmiany poniżej dotyczą puli podstawowej. Własną pulę pory przypiszesz w „Ustawienia statuy” (Season Pools).",
                    MessageType.Info);
            }
        }

        // Błędy i ostrzeżenia dla wybranej statuy i pory. Każdy komunikat wskazuje statuę, pulę (i porę).
        private void DrawIssues(PullConfig config, RewardPool pool)
        {
            List<ValidationIssue> issues = PoolValidator.Validate(config);
            if (issues.Count == 0)
            {
                EditorGUILayout.HelpBox("Pula jest poprawna: losowanie i symulacja ruszą bez błędów.", MessageType.Info);
                return;
            }

            foreach (ValidationIssue issue in issues)
            {
                MessageType type = issue.Severity == IssueSeverity.Error ? MessageType.Error : MessageType.Warning;
                EditorGUILayout.HelpBox(issue.Message, type);

                UnityEngine.Object target = ProjectValidator.ResolveTarget(selectedStatue, pool, issue);
                if (target != null)
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        GUILayout.FlexibleSpace();
                        if (GUILayout.Button("Pokaż w Project", GUILayout.Width(110)))
                            SelectAndPing(target);
                    }
                }
            }
        }

        private const float GuaranteeColumnWidth = 88f;

        // Wpis usunięty przyciskiem „×”: pamiętamy go, żeby dało się go przywrócić przyciskiem „Cofnij usunięcie”.
        private sealed class RemovedEntry
        {
            public RewardPool pool;
            public int index;
            public RewardDefinition reward;
            public int amount;
            public int weight;
            public bool customGuaranteeWeight;
            public int guaranteeWeight;
        }

        private readonly List<RemovedEntry> removedEntries = new List<RemovedEntry>();

        private int FindRemoved(RewardPool pool)
        {
            for (int i = removedEntries.Count - 1; i >= 0; i--)
            {
                if (removedEntries[i].pool == pool)
                    return i;
            }
            return -1;
        }

        private int CountRemoved(RewardPool pool)
        {
            int count = 0;
            foreach (RemovedEntry removed in removedEntries)
            {
                if (removed.pool == pool)
                    count++;
            }
            return count;
        }

        private void DrawEntries(PullConfig config, RewardPool pool)
        {
            SerializedObject so = GetPoolSerialized(pool);
            so.Update();
            SerializedProperty entries = so.FindProperty("entries");

            double[] normal = PoolChances.ForNormalPull(config);
            double[] guaranteed = PoolChances.ForGuaranteedPull(config);
            bool aligned = config.Entries.Count == entries.arraySize;
            bool showGuarantee = config.Guarantee.Enabled;
            GuaranteeRule rule = config.Guarantee;

            var weights = new int[config.Entries.Count];
            for (int i = 0; i < weights.Length; i++)
                weights[i] = config.Entries[i].Weight;
            long totalWeight = PoolMath.TotalWeight(weights);

            // Nagrody, które rzadkością mogą wypaść z gwarancji (numery wpisów w puli). Tylko ich szanse da się edytować.
            var guaranteeSlots = new List<int>();
            bool anyCustomGuarantee = false;
            int customInSlots = 0;
            for (int i = 0; i < entries.arraySize; i++)
            {
                SerializedProperty candidate = entries.GetArrayElementAtIndex(i);
                bool custom = candidate.FindPropertyRelative("customGuaranteeWeight").boolValue;
                anyCustomGuarantee |= custom;

                var candidateReward = candidate.FindPropertyRelative("reward").objectReferenceValue as RewardDefinition;
                if (showGuarantee && candidateReward != null && rule.IsRareOrBetter(candidateReward.Rarity))
                {
                    guaranteeSlots.Add(i);
                    if (custom)
                        customInSlots++;
                }
            }

            // Pasek „Cofnij usunięcie” po skasowaniu wpisu przyciskiem „×”.
            bool restoreRequested = false;
            int removedSlot = FindRemoved(pool);
            if (removedSlot >= 0)
            {
                RemovedEntry last = removedEntries[removedSlot];
                int removedCount = CountRemoved(pool);
                string removedName = last.reward != null ? last.reward.DisplayName : "pusty wpis";
                string removedText = "Usunięto z puli: „" + removedName + "”" +
                                     (removedCount > 1 ? " (usuniętych wpisów: " + removedCount + ")" : string.Empty) + ".";

                using (new EditorGUILayout.HorizontalScope(EditorStyles.helpBox))
                {
                    GUILayout.Label(removedText, GUILayout.ExpandWidth(true));
                    if (GUILayout.Button(new GUIContent("Cofnij usunięcie",
                            "Przywraca ostatnio usunięty wpis na jego miejsce. Ctrl+Z też działa."), GUILayout.Width(130)))
                        restoreRequested = true;
                    if (GUILayout.Button(new GUIContent("Ukryj", "Ukrywa ten pasek. Ctrl+Z nadal cofnie usunięcie."),
                            GUILayout.Width(52)))
                        removedEntries.RemoveAll(removed => removed.pool == pool);
                }
            }

            GUILayout.Space(4);
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("Nagroda", boldLabel, GUILayout.MinWidth(140));
                GUILayout.Label("Rzadkość", boldLabel, GUILayout.Width(76));
                GUILayout.Label("Ilość", boldLabel, GUILayout.Width(50));
                GUILayout.Label("Waga", boldLabel, GUILayout.Width(56));
                GUILayout.Label("Szansa", boldLabel, GUILayout.Width(110));
                if (showGuarantee)
                    GUILayout.Label("Z gwarancją", boldLabel, GUILayout.Width(GuaranteeColumnWidth));
                GUILayout.Space(96);
            }

            int removeIndex = -1;
            for (int i = 0; i < entries.arraySize; i++)
            {
                SerializedProperty entry = entries.GetArrayElementAtIndex(i);
                SerializedProperty rewardProp = entry.FindPropertyRelative("reward");
                SerializedProperty amountProp = entry.FindPropertyRelative("amount");
                SerializedProperty weightProp = entry.FindPropertyRelative("weight");
                var reward = rewardProp.objectReferenceValue as RewardDefinition;
                bool detailsOpen;

                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.PropertyField(rewardProp, GUIContent.none, GUILayout.MinWidth(140));
                    GUILayout.Label(reward != null ? reward.Rarity.ToString() : "-", GUILayout.Width(76));
                    EditorGUILayout.PropertyField(amountProp, GUIContent.none, GUILayout.Width(50));
                    EditorGUILayout.PropertyField(weightProp, GUIContent.none, GUILayout.Width(56));

                    double percent = aligned ? normal[i] : 0.0;
                    Rect bar = GUILayoutUtility.GetRect(110, 18, GUILayout.Width(110));
                    EditorGUI.ProgressBar(bar, Mathf.Clamp01((float)(percent / 100.0)),
                        aligned ? PoolChances.FormatPercent(percent) : "-");

                    if (showGuarantee)
                        DrawGuaranteeCell(guaranteeSlots.Contains(i), aligned ? guaranteed[i] : 0.0, aligned, rule);

                    bool canExpand = reward != null;
                    detailsOpen = canExpand && expandedRewards.Contains(reward);
                    using (new EditorGUI.DisabledScope(!canExpand))
                    {
                        bool newOpen = GUILayout.Toggle(detailsOpen, "Szczegóły", EditorStyles.miniButton, GUILayout.Width(66));
                        if (canExpand && newOpen != detailsOpen)
                        {
                            if (newOpen)
                                expandedRewards.Add(reward);
                            else
                                expandedRewards.Remove(reward);
                        }
                    }

                    if (GUILayout.Button(new GUIContent("×", "Usuń wpis z puli (potem możesz go cofnąć)"),
                            EditorStyles.miniButton, GUILayout.Width(24)))
                        removeIndex = i;
                }

                // Używamy stanu sprzed kliknięcia: dopiero następne odświeżenie okna pokaże lub schowa szczegóły.
                if (detailsOpen)
                    DrawRewardDetails(reward);
            }

            if (removeIndex >= 0)
            {
                SerializedProperty doomed = entries.GetArrayElementAtIndex(removeIndex);
                removedEntries.Add(new RemovedEntry
                {
                    pool = pool,
                    index = removeIndex,
                    reward = doomed.FindPropertyRelative("reward").objectReferenceValue as RewardDefinition,
                    amount = doomed.FindPropertyRelative("amount").intValue,
                    weight = doomed.FindPropertyRelative("weight").intValue,
                    customGuaranteeWeight = doomed.FindPropertyRelative("customGuaranteeWeight").boolValue,
                    guaranteeWeight = doomed.FindPropertyRelative("guaranteeWeight").intValue
                });
                if (removedEntries.Count > 30)
                    removedEntries.RemoveAt(0);

                entries.DeleteArrayElementAtIndex(removeIndex);
            }

            if (restoreRequested && removedSlot >= 0 && removedSlot < removedEntries.Count)
            {
                RemovedEntry back = removedEntries[removedSlot];
                removedEntries.RemoveAt(removedSlot);

                int at = Mathf.Clamp(back.index, 0, entries.arraySize);
                entries.InsertArrayElementAtIndex(at);
                SerializedProperty restored = entries.GetArrayElementAtIndex(at);
                restored.FindPropertyRelative("reward").objectReferenceValue = back.reward;
                restored.FindPropertyRelative("amount").intValue = back.amount;
                restored.FindPropertyRelative("weight").intValue = back.weight;
                restored.FindPropertyRelative("customGuaranteeWeight").boolValue = back.customGuaranteeWeight;
                restored.FindPropertyRelative("guaranteeWeight").intValue = back.guaranteeWeight;
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Dodaj wpis", GUILayout.Width(110)))
                    AddEntry(entries, null);

                var newRewardTip = new GUIContent("Nowa nagroda",
                    "Tworzy nową nagrodę (plik w Project) z unikalnym ID i od razu dodaje ją do tej puli.");
                if (GUILayout.Button(newRewardTip, GUILayout.Width(110)))
                {
                    RewardDefinition created = CreateNewReward(pool);
                    if (created != null)
                    {
                        AddEntry(entries, created);
                        expandedRewards.Add(created);
                    }
                }

                GUILayout.FlexibleSpace();
                GUILayout.Label("Suma wag: " + totalWeight, rightLabel, GUILayout.Width(120));
            }

            if (showGuarantee)
                DrawGuaranteeEditor(entries, guaranteeSlots, guaranteed, aligned, rule);

            so.ApplyModifiedProperties();

            EditorGUILayout.LabelField(
                "Szansa = waga ÷ suma wag. Wagi 7, 2 i 1 dają te same szanse co 70, 20 i 10. " +
                "Okno, symulator i gra liczą szanse tą samą regułą.", EditorStyles.miniLabel);

            if (showGuarantee)
                DrawGuaranteeHints(so, entries, guaranteeSlots, customInSlots, anyCustomGuarantee, rule);

            if (GUILayout.Button("Zapisz zmiany na dysk (jak Ctrl+S)", GUILayout.Width(230)))
                AssetDatabase.SaveAssets();
        }

        // Dodaje wpis na koniec puli. Wartości ustawiamy wprost, bo Unity kopiuje do nowego elementu poprzedni wpis.
        private static void AddEntry(SerializedProperty entries, RewardDefinition reward)
        {
            int index = entries.arraySize;
            entries.InsertArrayElementAtIndex(index);
            SerializedProperty added = entries.GetArrayElementAtIndex(index);
            added.FindPropertyRelative("reward").objectReferenceValue = reward;
            added.FindPropertyRelative("amount").intValue = 1;
            added.FindPropertyRelative("weight").intValue = 1;
            added.FindPropertyRelative("customGuaranteeWeight").boolValue = false;
            added.FindPropertyRelative("guaranteeWeight").intValue = 0;
        }

        // Komórka kolumny „Z gwarancją”: tylko podgląd. Edycja jest w sekcji „Szanse w próbie gwarantowanej” pod tabelą.
        private static void DrawGuaranteeCell(bool eligible, double percent, bool aligned, GuaranteeRule rule)
        {
            if (!eligible)
            {
                GUILayout.Label(new GUIContent("—",
                    "Ta nagroda nie wypada z gwarancji: rzadkość niższa niż minimalna (" + rule.MinRarity + ") albo brak nagrody."),
                    GUILayout.Width(GuaranteeColumnWidth));
                return;
            }

            GUILayout.Label(new GUIContent(aligned ? PoolChances.FormatPercent(percent) : "-",
                "Szansa tej nagrody w próbie gwarantowanej. Zmienisz ją w sekcji „Szanse w próbie gwarantowanej” pod tabelą."),
                GUILayout.Width(GuaranteeColumnWidth));
        }

        // Sekcja z suwakami: każda nagroda uprawniona do gwarancji ma własny, NIEZALEŻNY suwak 0–100.
        // Ruch jednego suwaka nie zmienia pozostałych. Suwak to „siła” nagrody w próbie gwarantowanej, a szansa to
        // siła ÷ suma sił uprawnionych nagród (pokazuje ją kolumna „Z gwarancją” i linia pod suwakami).
        private static void DrawGuaranteeEditor(SerializedProperty entries, List<int> slots, double[] guaranteed,
            bool aligned, GuaranteeRule rule)
        {
            if (!aligned || slots.Count < 1)
                return;

            GUILayout.Space(6);
            EditorGUILayout.LabelField("Suwaki gwarancji (każda nagroda ma własny, niezależny)", EditorStyles.boldLabel);

            var chances = new List<string>();
            for (int k = 0; k < slots.Count; k++)
            {
                int index = slots[k];
                SerializedProperty entry = entries.GetArrayElementAtIndex(index);
                var reward = entry.FindPropertyRelative("reward").objectReferenceValue as RewardDefinition;
                bool custom = entry.FindPropertyRelative("customGuaranteeWeight").boolValue;
                int ownWeight = entry.FindPropertyRelative("guaranteeWeight").intValue;

                // Bez własnego suwaka pokazujemy dotychczasową (automatyczną) szansę, żeby suwak startował od tego, co widać w tabeli.
                float shown = custom ? ownWeight / 100f : (float)Math.Round(guaranteed[index], 2);
                shown = Mathf.Clamp(shown, 0f, 100f);

                string name = reward != null ? reward.DisplayName : "(brak nagrody)";
                string tip = "Siła tej nagrody w próbie gwarantowanej (" + (reward != null ? reward.Rarity.ToString() : "-") + "). " +
                             "Suwaki są niezależne: ruch tego nie zmienia pozostałych. Szansa to siła podzielona przez sumę sił.";

                EditorGUI.BeginChangeCheck();
                float typed = EditorGUILayout.Slider(new GUIContent(name, tip), shown, 0f, 100f);
                if (EditorGUI.EndChangeCheck())
                    ApplyGuaranteeSlider(entries, slots, guaranteed, k, typed);

                chances.Add(name + " " + PoolChances.FormatPercent(guaranteed[index]));
            }

            EditorGUILayout.LabelField("Szansa w próbie gwarantowanej: " + string.Join("  ·  ", chances),
                EditorStyles.wordWrappedMiniLabel);
        }

        // Zapisuje ruch jednego suwaka. Pierwszy ruch zamienia automatyczne szanse pozostałych nagród na ich suwaki
        // (z wartościami, które były widać), a potem zmienia się tylko ta jedna nagroda.
        private static void ApplyGuaranteeSlider(SerializedProperty entries, List<int> slots, double[] guaranteed,
            int slot, double value)
        {
            for (int k = 0; k < slots.Count; k++)
            {
                int index = slots[k];
                SerializedProperty entry = entries.GetArrayElementAtIndex(index);
                SerializedProperty custom = entry.FindPropertyRelative("customGuaranteeWeight");
                SerializedProperty weight = entry.FindPropertyRelative("guaranteeWeight");

                if (k == slot)
                {
                    custom.boolValue = true;
                    weight.intValue = GuaranteeWeightMath.ToWeight(value);
                }
                else if (!custom.boolValue)
                {
                    custom.boolValue = true;
                    weight.intValue = GuaranteeWeightMath.ToWeight(guaranteed[index]);
                }
            }
        }

        private static void DrawGuaranteeHints(SerializedObject so, SerializedProperty entries, List<int> slots,
            int customInSlots, bool anyCustom, GuaranteeRule rule)
        {
            if (slots.Count == 0)
            {
                EditorGUILayout.HelpBox(
                    "Żadna nagroda w tej puli nie spełnia minimalnej rzadkości gwarancji (" + rule.MinRarity + "), więc nie ma " +
                    "suwaków. Dodaj nagrodę o tej rzadkości lub wyższej albo obniż minimalną rzadkość w polu Guarantee.",
                    MessageType.Info);
            }
            else if (slots.Count == 1)
            {
                EditorGUILayout.HelpBox(
                    "Tylko jedna nagroda spełnia minimalną rzadkość gwarancji (" + rule.MinRarity + "), więc w próbie " +
                    "gwarantowanej zawsze ma 100 %, niezależnie od suwaka. Żeby podzielić szanse, dodaj drugą taką nagrodę " +
                    "(przycisk „Nowa nagroda”) albo obniż minimalną rzadkość w polu Guarantee.",
                    MessageType.Info);
            }
            else
            {
                EditorGUILayout.LabelField(
                    "Suwaki są niezależne: ruch jednego nie zmienia drugiego. W próbie gwarantowanej wypada dokładnie " +
                    "jedna nagroda, więc o szansie decyduje stosunek suwaków (30 i 30 to po 50 %, 30 i 0 to 100 % dla pierwszej).",
                    EditorStyles.wordWrappedMiniLabel);
            }

            if (slots.Count > 1 && customInSlots > 0 && customInSlots < slots.Count)
            {
                EditorGUILayout.HelpBox(
                    "Część nagród ma własny suwak, a część liczy siłę ze zwykłej wagi (np. dopiero dodana nagroda), więc " +
                    "proporcje mogą Cię zaskoczyć. Ruszenie dowolnego suwaka ustawi suwaki wszystkich, albo przywróć " +
                    "automatyczne szanse.",
                    MessageType.Warning);
            }

            if (anyCustom && GUILayout.Button("Przywróć automatyczne szanse gwarancji (z wag)", GUILayout.Width(300)))
            {
                for (int i = 0; i < entries.arraySize; i++)
                {
                    SerializedProperty entry = entries.GetArrayElementAtIndex(i);
                    entry.FindPropertyRelative("customGuaranteeWeight").boolValue = false;
                    entry.FindPropertyRelative("guaranteeWeight").intValue = 0;
                }
                so.ApplyModifiedProperties();
            }
        }

        private const string FallbackRewardsFolder = "Assets/_Game/Data/StatuaNagrod/Rewards";

        // Tworzy nowy plik nagrody obok istniejących nagród tej puli (albo w folderze domyślnym) z unikalnym ID.
        // ID „reward_nowa_N” jest tymczasowe: zmień je w „Szczegóły” na własne, zanim gra zacznie zapisywać postęp.
        internal static RewardDefinition CreateNewReward(RewardPool pool)
        {
            string folder = FallbackRewardsFolder;
            if (pool != null)
            {
                foreach (PoolEntry entry in pool.Entries)
                {
                    if (entry == null || entry.reward == null)
                        continue;
                    string existingPath = AssetDatabase.GetAssetPath(entry.reward);
                    if (string.IsNullOrEmpty(existingPath))
                        continue;
                    int slash = existingPath.LastIndexOf('/');
                    if (slash > 0)
                    {
                        folder = existingPath.Substring(0, slash);
                        break;
                    }
                }
            }

            EnsureAssetFolder(folder);

            var usedIds = new HashSet<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:RewardDefinition"))
            {
                var other = AssetDatabase.LoadAssetAtPath<RewardDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (other != null && !string.IsNullOrEmpty(other.Id))
                    usedIds.Add(other.Id);
            }

            int number = 1;
            while (usedIds.Contains("reward_nowa_" + number))
                number++;

            string path = AssetDatabase.GenerateUniqueAssetPath(folder + "/Nagroda_Nowa_" + number + ".asset");

            var instance = ScriptableObject.CreateInstance<RewardDefinition>();
            var serialized = new SerializedObject(instance);
            serialized.FindProperty("id").stringValue = "reward_nowa_" + number;
            serialized.FindProperty("displayName").stringValue = "Nowa nagroda " + number;
            serialized.FindProperty("rarity").enumValueIndex = (int)Rarity.Common;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            AssetDatabase.CreateAsset(instance, path);
            Undo.RegisterCreatedObjectUndo(instance, "Nowa nagroda");
            Debug.Log("Statua Nagród: utworzono nagrodę " + path + " (ID: reward_nowa_" + number +
                      "). Zmień ID, nazwę i rzadkość w „Szczegóły”.", instance);
            return instance;
        }

        internal static void EnsureAssetFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;

            int slash = path.LastIndexOf('/');
            string parent = path.Substring(0, slash);
            string child = path.Substring(slash + 1);
            EnsureAssetFolder(parent);
            AssetDatabase.CreateFolder(parent, child);
        }

        internal static void DrawRewardDetails(RewardDefinition reward)
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            using (var rewardSerialized = new SerializedObject(reward))
            {
                rewardSerialized.Update();
                EditorGUILayout.PropertyField(rewardSerialized.FindProperty("id"));
                EditorGUILayout.PropertyField(rewardSerialized.FindProperty("displayName"));
                EditorGUILayout.PropertyField(rewardSerialized.FindProperty("icon"));
                EditorGUILayout.PropertyField(rewardSerialized.FindProperty("rarity"));
                rewardSerialized.ApplyModifiedProperties();
            }
        }

        private void DrawGuaranteeBox(PullConfig config)
        {
            EditorGUILayout.LabelField("Gwarancja", boldLabel);

            SerializedObject so = GetStatueSerialized();
            so.Update();
            EditorGUILayout.PropertyField(so.FindProperty("guarantee"), true);
            so.ApplyModifiedProperties();

            GuaranteeRule rule = config.Guarantee;
            if (rule.Enabled)
            {
                EditorGUILayout.HelpBox(
                    "Włączona: próba nr " + rule.Threshold + " po " + (rule.Threshold - 1) +
                    " nietrafieniach z rzędu przyznaje nagrodę " + rule.MinRarity + " lub lepszą. " +
                    "Licznik jest osobny dla każdej statuy i przechodzi między porami. " +
                    "Kolumna „Z gwarancją” pokazuje szanse w takiej próbie.", MessageType.Info);
            }
            else
            {
                EditorGUILayout.HelpBox("Wyłączona. Włączysz ją polem Enabled.", MessageType.None);
            }
        }

        private void DrawStatueSettings()
        {
            showStatueSettings = EditorGUILayout.Foldout(showStatueSettings,
                "Ustawienia statuy (ID, nazwa, koszt, pule, pory)", true);
            if (!showStatueSettings)
                return;

            SerializedObject so = GetStatueSerialized();
            so.Update();

            SerializedProperty iterator = so.GetIterator();
            bool enterChildren = true;
            while (iterator.NextVisible(enterChildren))
            {
                enterChildren = false;
                if (iterator.name == "m_Script" || iterator.name == "guarantee")
                    continue;
                EditorGUILayout.PropertyField(iterator, true);
            }

            so.ApplyModifiedProperties();
        }

        // ---------------------------------------------------------------- zakładka Symulator

        private void DrawSimulatorTab()
        {
            if (selectedStatue == null)
            {
                DrawNoStatue();
                return;
            }

            PullConfig config = PullConfigFactory.FromStatue(selectedStatue, selectedSeasonId);
            RewardPool pool = selectedStatue.GetPoolForSeason(selectedSeasonId);

            using (var scroll = new EditorGUILayout.ScrollViewScope(simScroll))
            {
                simScroll = scroll.scrollPosition;

                EditorGUILayout.HelpBox(
                    "Symulator losuje na osobnym, tymczasowym stanie: nie zużywa Twoich żetonów i niczego nie zapisuje. " +
                    "Używa tego samego kodu losowania co gra. To samo ziarno daje zawsze ten sam raport.", MessageType.Info);

                DrawIssues(config, pool);

                GUILayout.Space(4);
                simTrials = Mathf.Clamp(EditorGUILayout.IntField("Liczba prób", simTrials), 1, SimulationRunner.MaxTrials);
                simSeed = EditorGUILayout.IntField("Ziarno (seed)", simSeed);

                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label("Szybki wybór prób:", GUILayout.Width(120));
                    if (GUILayout.Button("1 000", EditorStyles.miniButton, GUILayout.Width(60))) simTrials = 1000;
                    if (GUILayout.Button("10 000", EditorStyles.miniButton, GUILayout.Width(60))) simTrials = 10000;
                    if (GUILayout.Button("100 000", EditorStyles.miniButton, GUILayout.Width(70))) simTrials = 100000;
                    if (GUILayout.Button("1 000 000", EditorStyles.miniButton, GUILayout.Width(80))) simTrials = 1000000;
                    GUILayout.FlexibleSpace();
                    if (GUILayout.Button("Losowe ziarno", GUILayout.Width(110)))
                        simSeed = new System.Random().Next();
                }

                using (new EditorGUI.DisabledScope(simQueued))
                {
                    if (GUILayout.Button("Uruchom symulację", GUILayout.Height(28)))
                        QueueSimulation();
                }

                GUILayout.Space(6);
                DrawSimulationResult();
            }
        }

        // Symulację uruchamiamy poza OnGUI (delayCall), żeby pasek postępu nie psuł układu okna.
        private void QueueSimulation()
        {
            if (simQueued)
                return;

            simQueued = true;
            EditorApplication.delayCall += RunSimulation;
        }

        private void RunSimulation()
        {
            simQueued = false;
            if (this == null || selectedStatue == null)
                return;

            PullConfig config = PullConfigFactory.FromStatue(selectedStatue, selectedSeasonId);
            int trials = Mathf.Clamp(simTrials, 1, SimulationRunner.MaxTrials);
            double lastUpdate = 0.0;

            Func<int, bool> progress = done =>
            {
                double now = EditorApplication.timeSinceStartup;
                if (now - lastUpdate < 0.1)
                    return true;

                lastUpdate = now;
                bool cancelRequested = EditorUtility.DisplayCancelableProgressBar(
                    "Symulator Statuy Nagród", "Próba " + done + " z " + trials, (float)done / trials);
                return !cancelRequested;
            };

            try
            {
                simResult = SimulationRunner.Run(config, trials, simSeed, progress);
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            Repaint();
        }

        private void DrawSimulationResult()
        {
            if (simResult == null)
                return;

            if (!simResult.Success)
            {
                EditorGUILayout.HelpBox("Symulacja się nie uruchomiła:\n" + simResult.ErrorMessage, MessageType.Error);
                return;
            }

            SimulationReport report = simResult.Report;
            string season = report.SeasonId.Length == 0 ? "pula podstawowa" : "pora " + report.SeasonId;

            EditorGUILayout.LabelField("Raport: statua „" + report.StatueName + "”, pula „" + report.PoolName + "”, " + season, boldLabel);
            EditorGUILayout.LabelField(
                "Próby: " + report.CompletedTrials + (report.Canceled ? " z " + report.RequestedTrials + " (przerwano)" : string.Empty) +
                ", ziarno: " + report.Seed, wrapLabel);

            if (report.Canceled)
                EditorGUILayout.HelpBox("Symulacja została przerwana, więc raport obejmuje tylko wykonane próby.", MessageType.Warning);

            GUILayout.Space(2);
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("Nagroda", boldLabel, GUILayout.MinWidth(140));
                GUILayout.Label("Rzadkość", boldLabel, GUILayout.Width(76));
                GUILayout.Label("Ilość", rightLabel, GUILayout.Width(40));
                GUILayout.Label("Szansa w puli", rightLabel, GUILayout.Width(95));
                GUILayout.Label("Trafienia", rightLabel, GUILayout.Width(80));
                GUILayout.Label("Wynik", rightLabel, GUILayout.Width(80));
                GUILayout.Label("W tym z gwarancji", rightLabel, GUILayout.Width(120));
            }

            foreach (SimulationRow row in report.Rows)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label(row.RewardName, GUILayout.MinWidth(140));
                    GUILayout.Label(row.Rarity.ToString(), GUILayout.Width(76));
                    GUILayout.Label(row.Amount.ToString(), rightLabel, GUILayout.Width(40));
                    GUILayout.Label(PoolChances.FormatPercent(row.NormalChancePercent), rightLabel, GUILayout.Width(95));
                    GUILayout.Label(row.Hits.ToString(), rightLabel, GUILayout.Width(80));
                    GUILayout.Label(PoolChances.FormatPercent(row.ObservedPercent), rightLabel, GUILayout.Width(80));
                    GUILayout.Label(row.GuaranteedHits.ToString(), rightLabel, GUILayout.Width(120));
                }
            }

            GUILayout.Space(4);
            EditorGUILayout.LabelField(
                "Trafienia rzadkie lub lepsze (" + report.GuaranteeMinRarity + " lub lepsza): " + report.RareOrBetterHits +
                " (" + PoolChances.FormatPercent(report.RareOrBetterPercent) + "). Szansa samej puli, bez gwarancji: " +
                PoolChances.FormatPercent(report.NormalRareOrBetterPercent) + ".", wrapLabel);

            if (report.GuaranteeEnabled)
            {
                EditorGUILayout.LabelField(
                    "Gwarancja zadziałała " + report.GuaranteesTriggered + " razy (" +
                    PoolChances.FormatPercent(report.GuaranteesPercent) + " prób). Kolumna „Wynik” to wynik PO gwarancji, " +
                    "a „Szansa w puli” to szansa samej puli.", wrapLabel);
            }
            else
            {
                EditorGUILayout.LabelField("Gwarancja jest wyłączona, więc wynik powinien być bliski szansom puli.", wrapLabel);
            }

            GUILayout.Space(4);
            if (GUILayout.Button("Kopiuj raport do schowka", GUILayout.Width(190)))
                EditorGUIUtility.systemCopyBuffer = report.ToText();
        }

        // ---------------------------------------------------------------- zakładka Kontrola projektu

        private void DrawCheckTab()
        {
            if (projectIssues == null)
                projectIssues = ProjectValidator.ValidateAll();

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Sprawdź cały projekt", GUILayout.Width(170), GUILayout.Height(24)))
                    projectIssues = ProjectValidator.ValidateAll();
                GUILayout.FlexibleSpace();
            }

            int errors = 0;
            int warnings = 0;
            foreach (ProjectIssue item in projectIssues)
            {
                if (item.Issue.Severity == IssueSeverity.Error)
                    errors++;
                else
                    warnings++;
            }

            GUILayout.Space(4);
            if (projectIssues.Count == 0)
            {
                EditorGUILayout.HelpBox("Nie znaleziono żadnych problemów w statuach, pulach, nagrodach i materiałach.", MessageType.Info);
                return;
            }

            EditorGUILayout.LabelField("Znaleziono: błędy " + errors + ", ostrzeżenia " + warnings + ".", boldLabel);

            using (var scroll = new EditorGUILayout.ScrollViewScope(checkScroll))
            {
                checkScroll = scroll.scrollPosition;

                foreach (ProjectIssue item in projectIssues)
                {
                    MessageType type = item.Issue.Severity == IssueSeverity.Error ? MessageType.Error : MessageType.Warning;
                    EditorGUILayout.HelpBox(item.Issue.Message, type);

                    if (item.Target != null)
                    {
                        using (new EditorGUILayout.HorizontalScope())
                        {
                            GUILayout.FlexibleSpace();
                            if (GUILayout.Button("Pokaż w Project", GUILayout.Width(110)))
                                SelectAndPing(item.Target);
                        }
                    }
                }
            }
        }

        // ---------------------------------------------------------------- SerializedObject

        private SerializedObject GetPoolSerialized(RewardPool pool)
        {
            if (poolSerialized == null || poolSerialized.targetObject != pool)
            {
                if (poolSerialized != null)
                    poolSerialized.Dispose();
                poolSerialized = new SerializedObject(pool);
            }
            return poolSerialized;
        }

        private SerializedObject GetStatueSerialized()
        {
            if (statueSerialized == null || statueSerialized.targetObject != selectedStatue)
            {
                if (statueSerialized != null)
                    statueSerialized.Dispose();
                statueSerialized = new SerializedObject(selectedStatue);
                statueSerialized.FindProperty("guarantee").isExpanded = true;
            }
            return statueSerialized;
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
        }
    }
}
