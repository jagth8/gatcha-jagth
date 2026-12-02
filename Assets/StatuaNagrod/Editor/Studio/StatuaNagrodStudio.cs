using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace StatuaNagrod.EditorTools
{
    // Nowe okno edytora w UI Toolkit: Tools → Statua Nagród → Studio (nowe okno).
    // Zakładki: Start (menu główne), Statua, Bannery, Grafiki, Materiały, Powiązania, Kalkulator, Symulator, Kontrola.
    // Stare okno IMGUI zostaje obok jako zapas.
    // Wygląd jest w StatuaNagrodStudio.uss (w tym samym folderze), logika zakładek w plikach Studio*Tab.cs.
    public sealed class StatuaNagrodStudio : EditorWindow
    {
        private const string StyleSheetName = "StatuaNagrodStudio";

        private static string[] TabNames()
        {
            return new[]
            {
                Loc.T("Start"), Loc.T("Statua"), Loc.T("Bannery"), Loc.T("Grafiki"), Loc.T("Materiały"), Loc.T("Powiązania"),
                Loc.T("Kalkulator"), Loc.T("Symulator"), Loc.T("Kontrola"), Loc.T("Przedmioty"), Loc.T("Klucze eventowe"), Loc.T("Pory roku")
            };
        }

        [SerializeField] private int tabIndex;
        [SerializeField] private StatueDefinition selectedStatue;
        [SerializeField] private string selectedSeason = string.Empty;

        private readonly StudioContext context = new StudioContext();
        private StudioTab[] tabs;
        private bool[] dirty;
        private Button[] navButtons;
        private VisualElement contentHost;
        private DropdownField statueDropdown;
        private DropdownField seasonDropdown;
        private IntegerField ognikField;
        private Label levelLabel;
        private IntegerField quantityField;
        private ToolbarSearchField searchField;
        private List<string> seasonIds = new List<string>();

        [MenuItem("Tools/Statua Nagród/Studio (nowe okno)")]
        public static void ShowWindow()
        {
            var window = GetWindow<StatuaNagrodStudio>(false, Loc.T("Statua Nagród – Studio"));
            window.minSize = new Vector2(860, 540);

            var selected = Selection.activeObject as StatueDefinition;
            if (selected != null)
            {
                window.selectedStatue = selected;
                window.selectedSeason = string.Empty;
            }

            window.Show();
            if (window.tabs != null)
                window.ReloadAll();
        }

        private void OnEnable()
        {
            Undo.undoRedoPerformed += OnUndoRedo;
        }

        private void OnDisable()
        {
            Undo.undoRedoPerformed -= OnUndoRedo;
            if (tabs != null)
            {
                foreach (StudioTab tab in tabs)
                    tab.Dispose();
            }
        }

        private void CreateGUI()
        {
            VisualElement root = rootVisualElement;
            root.Clear();
            root.AddToClassList("sn-root");
            titleContent = new GUIContent(Loc.T("Statua Nagród – Studio"));

            StyleSheet sheet = LoadStyleSheet();
            if (sheet != null)
                root.styleSheets.Add(sheet);

            tabs = new StudioTab[]
            {
                new StudioStartTab(context),
                new StudioPoolTab(context),
                new StudioBannerTab(context),
                new StudioArtTab(context),
                new StudioMaterialsTab(context),
                new StudioLinksTab(context),
                new StudioCalculatorTab(context),
                new StudioSimulatorTab(context),
                new StudioCheckTab(context),
                new StudioItemsTab(context),
                new StudioEventKeysTab(context),
                new StudioSeasonsTab(context)
            };
            dirty = new bool[tabs.Length];
            navButtons = new Button[tabs.Length];
            context.GoToTab = GoToTab;
            context.SelectStatue = SelectStatue;

            root.Add(BuildHeader());

            VisualElement body = StudioUi.Div("sn-body");
            root.Add(body);

            VisualElement nav = StudioUi.Div("sn-nav");
            string[] tabNames = TabNames();
            for (int i = 0; i < tabNames.Length; i++)
            {
                int captured = i;
                var button = new Button(() => SelectTab(captured)) { text = tabNames[i] };
                button.AddToClassList("sn-nav-button");
                navButtons[i] = button;
                nav.Add(button);
            }
            body.Add(nav);

            contentHost = StudioUi.Div("sn-content");
            body.Add(contentHost);

            // Wszystkie zakładki zostają w oknie na stałe, a przełączanie tylko pokazuje jedną z nich.
            // Dzięki temu powrót na Start nigdy nie zostawia na ekranie poprzedniej zakładki.
            foreach (StudioTab studioTab in tabs)
                contentHost.Add(studioTab.Root);

            if (sheet == null)
            {
                Debug.LogWarning(Loc.F("Statua Nagród – Studio: nie znaleziono pliku {0}.uss, więc okno wyświetli się bez własnego stylu.", StyleSheetName));
            }

            tabIndex = Mathf.Clamp(tabIndex, 0, tabs.Length - 1);
            ReloadAll();
        }

        private static StyleSheet LoadStyleSheet()
        {
            foreach (string guid in AssetDatabase.FindAssets(StyleSheetName + " t:StyleSheet"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(StyleSheetName + ".uss", StringComparison.Ordinal))
                    continue;

                var sheet = AssetDatabase.LoadAssetAtPath<StyleSheet>(path);
                if (sheet != null)
                    return sheet;
            }
            return null;
        }

        // ---------------------------------------------------------------- nagłówek

        private VisualElement BuildHeader()
        {
            VisualElement header = StudioUi.Div("sn-header");
            header.Add(StudioUi.Text(Loc.T("Statua Nagród"), "sn-title"));

            statueDropdown = new DropdownField();
            statueDropdown.AddToClassList("sn-header-field");
            statueDropdown.tooltip = Loc.T("Statua, którą edytujesz.");
            statueDropdown.RegisterValueChangedCallback(evt => OnStatueChosen(statueDropdown.index));
            header.Add(statueDropdown);

            seasonDropdown = new DropdownField();
            seasonDropdown.AddToClassList("sn-header-field");
            seasonDropdown.tooltip = Loc.T("Pora roku, dla której patrzysz na pulę.");
            seasonDropdown.RegisterValueChangedCallback(evt => OnSeasonChosen(seasonDropdown.index));
            header.Add(seasonDropdown);

            levelLabel = StudioUi.Text(Loc.F("{0} poz.", context.LevelName), "sn-header-label");
            header.Add(levelLabel);
            ognikField = new IntegerField { value = 0, isDelayed = true };
            ognikField.AddToClassList("sn-header-number");
            ognikField.RegisterValueChangedCallback(evt => OnPreviewChanged());
            header.Add(ognikField);

            header.Add(StudioUi.Text(Loc.T("Ilość ×"), "sn-header-label"));
            quantityField = new IntegerField { value = 1, isDelayed = true };
            quantityField.AddToClassList("sn-header-number");
            quantityField.tooltip = Loc.T("Podgląd mnożnika ilości nagród (np. 10 = ×10) w Kalkulatorze i Symulatorze.");
            quantityField.RegisterValueChangedCallback(evt => OnPreviewChanged());
            header.Add(quantityField);

            header.Add(StudioUi.Btn(Loc.T("Nowa statua"), () =>
            {
                context.StartStatueCreator = true;
                GoToTab(StudioTabIndex.Start);
            }, Loc.T("Otwiera formularz nowej statuy z własnymi dropami, bannerami i ceną.")));
            header.Add(StudioUi.Btn(Loc.T("Pokaż w Project"), () => StudioUi.Ping(context.Statue), Loc.T("Zaznacza statuę w oknie Project.")));
            header.Add(StudioUi.Btn(Loc.T("Stare okno"), StatuaNagrodWindow.ShowWindow,
                Loc.T("Otwiera dotychczasowe okno (IMGUI), np. gdyby czegoś brakowało w nowym.")));

            header.Add(StudioUi.Div("sn-spacer"));

            var languageDropdown = new DropdownField();
            languageDropdown.AddToClassList("sn-header-field");
            languageDropdown.tooltip = "Język / Language / 言語";
            var languageNames = new List<string>();
            foreach (EditorLanguage language in Enum.GetValues(typeof(EditorLanguage)))
                languageNames.Add(Loc.NameOf(language));
            languageDropdown.choices = languageNames;
            languageDropdown.SetValueWithoutNotify(Loc.NameOf(Loc.Current));
            languageDropdown.RegisterValueChangedCallback(evt => OnLanguageChosen(languageDropdown.index));
            header.Add(languageDropdown);

            searchField = new ToolbarSearchField();
            searchField.AddToClassList("sn-search");
            searchField.tooltip = Loc.T("Szuka po nazwie, ID i rzadkości. Polskie znaki nie są wymagane (lusk = Łuska).");
            searchField.RegisterValueChangedCallback(evt => OnSearchChanged(evt.newValue));
            header.Add(searchField);
            return header;
        }

        // Zmiana języka buduje okno od nowa (po zakończeniu bieżącego zdarzenia listy).
        private void OnLanguageChosen(int index)
        {
            var languages = (EditorLanguage[])Enum.GetValues(typeof(EditorLanguage));
            if (index < 0 || index >= languages.Length || languages[index] == Loc.Current)
                return;

            EditorLanguage previous = Loc.Current;
            Loc.Current = languages[index];
            rootVisualElement.schedule.Execute(() =>
            {
                try
                {
                    RebuildWindow();
                }
                catch (Exception exception)
                {
                    // Nie zostawiamy połowicznie zbudowanego okna: błąd idzie do Console, a okno wraca do poprzedniego języka.
                    Debug.LogException(exception);
                    Loc.Current = previous;
                    RebuildWindow();
                }
            });
        }

        private void RebuildWindow()
        {
            if (tabs != null)
            {
                foreach (StudioTab tab in tabs)
                    tab.Dispose();
            }
            CreateGUI();
        }

        // ---------------------------------------------------------------- stan

        private void ReloadAll()
        {
            ReloadStatues();
            RefreshHeader();
            MarkAllDirty();
            SelectTab(tabIndex);
        }

        private void ReloadStatues()
        {
            context.Statues.Clear();

            var paths = new List<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:StatueDefinition"))
                paths.Add(AssetDatabase.GUIDToAssetPath(guid));
            paths.Sort(string.CompareOrdinal);

            foreach (string path in paths)
            {
                var statue = AssetDatabase.LoadAssetAtPath<StatueDefinition>(path);
                if (statue != null)
                    context.Statues.Add(statue);
            }

            if (selectedStatue == null || !context.Statues.Contains(selectedStatue))
            {
                selectedStatue = context.Statues.Count > 0 ? context.Statues[0] : null;
                selectedSeason = string.Empty;
            }

            context.Statue = selectedStatue;
            context.SeasonId = selectedSeason ?? string.Empty;
        }

        // Podpis pola poziomu bierze nazwę z ustawień statuy (pole „Nazwa poziomu”). Odświeża się też w trakcie pisania.
        private void UpdateLevelLabel()
        {
            if (levelLabel == null || ognikField == null)
                return;

            string name = context.LevelName;
            string caption = Loc.F("{0} poz.", name);
            if (levelLabel.text != caption)
                levelLabel.text = caption;

            ognikField.tooltip = Loc.F("Podgląd poziomu „{0}” (zwiększona szansa wybranych nagród) w Kalkulatorze i Symulatorze. Nie zmienia danych ani zapisu gry.", name);
        }

        private void OnInspectorUpdate()
        {
            UpdateLevelLabel();
        }

        private void RefreshHeader()
        {
            UpdateLevelLabel();
            var labels = new List<string>();
            var used = new HashSet<string>();
            foreach (StatueDefinition statue in context.Statues)
            {
                string id = string.IsNullOrWhiteSpace(statue.Id) ? Loc.T("brak ID") : statue.Id;
                string label = statue.DisplayName.Replace('/', '-') + " (" + id + ")";
                while (!used.Add(label))
                    label += " ";
                labels.Add(label);
            }

            statueDropdown.choices = labels;
            statueDropdown.SetEnabled(labels.Count > 0);
            int index = context.Statues.IndexOf(context.Statue);
            if (index >= 0)
                statueDropdown.SetValueWithoutNotify(labels[index]);
            else
                statueDropdown.SetValueWithoutNotify(string.Empty);

            RefreshSeasons();
        }

        private void RefreshSeasons()
        {
            seasonIds = new List<string> { string.Empty };
            var labels = new List<string> { Loc.T("Pula podstawowa") };

            if (context.Statue != null)
            {
                SeasonCatalog catalog = FindSeasonCatalog();
                foreach (SeasonPoolSlot slot in context.Statue.SeasonPools)
                {
                    if (slot == null || string.IsNullOrEmpty(slot.seasonId) || seasonIds.Contains(slot.seasonId))
                        continue;

                    bool own = slot.pool != null && !slot.pool.IsEmpty;
                    seasonIds.Add(slot.seasonId);
                    labels.Add(SeasonLabel(catalog, slot.seasonId) + (own ? string.Empty : " (" + Loc.T("używa podstawowej") + ")"));
                }
            }

            seasonDropdown.choices = labels;
            int current = Mathf.Max(0, seasonIds.IndexOf(context.SeasonId ?? string.Empty));
            seasonDropdown.SetValueWithoutNotify(labels[current]);
            seasonDropdown.SetEnabled(context.Statue != null);
        }

        // Pierwszy katalog pór w projekcie (zwykle jest jeden). Null, gdy projekt nie ma katalogu.
        private static SeasonCatalog FindSeasonCatalog()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:SeasonCatalog"))
            {
                var catalog = AssetDatabase.LoadAssetAtPath<SeasonCatalog>(AssetDatabase.GUIDToAssetPath(guid));
                if (catalog != null)
                    return catalog;
            }
            return null;
        }

        // „Wiosna (A)”, gdy katalog zna porę; w przeciwnym razie „Pora A”.
        internal static string SeasonLabel(SeasonCatalog catalog, string seasonId)
        {
            if (catalog == null || !catalog.Contains(seasonId))
                return Loc.T("Pora") + " " + seasonId;
            return catalog.NameOf(seasonId) + " (" + seasonId + ")";
        }

        // Po utworzeniu statuy: odświeża listę i wybiera nową.
        private void SelectStatue(StatueDefinition statue)
        {
            ReloadStatues();
            if (statue != null && context.Statues.Contains(statue))
            {
                selectedStatue = statue;
                selectedSeason = string.Empty;
                context.Statue = statue;
                context.SeasonId = string.Empty;
            }
            RefreshHeader();
            MarkAllDirty();
        }

        private void OnStatueChosen(int index)
        {
            if (index < 0 || index >= context.Statues.Count)
                return;

            selectedStatue = context.Statues[index];
            selectedSeason = string.Empty;
            context.Statue = selectedStatue;
            context.SeasonId = string.Empty;
            RefreshSeasons();
            MarkAllDirty();
            RebuildActive();
        }

        private void OnSeasonChosen(int index)
        {
            if (index < 0 || index >= seasonIds.Count)
                return;

            selectedSeason = seasonIds[index];
            context.SeasonId = selectedSeason;
            MarkAllDirty();
            RebuildActive();
        }

        private void OnPreviewChanged()
        {
            int level = Mathf.Max(0, ognikField.value);
            int multiplier = Mathf.Max(1, quantityField.value);
            if (level != ognikField.value)
                ognikField.SetValueWithoutNotify(level);
            if (multiplier != quantityField.value)
                quantityField.SetValueWithoutNotify(multiplier);

            context.OgnikLevel = level;
            context.QuantityMultiplier = multiplier;
            MarkAllDirty();
            RebuildActive();
        }

        private void OnSearchChanged(string text)
        {
            context.Search = text ?? string.Empty;
            for (int i = 0; i < dirty.Length; i++)
            {
                if (i != tabIndex)
                    dirty[i] = true;
            }
            tabs[tabIndex].OnSearchChanged();
        }

        // Przejście z zakładki „Start”: zakładka docelowa zawsze buduje się od nowa (np. kreator banera).
        private void GoToTab(int index)
        {
            if (tabs == null || index < 0 || index >= tabs.Length)
                return;

            dirty[index] = true;
            SelectTab(index);
        }

        private void SelectTab(int index)
        {
            tabIndex = Mathf.Clamp(index, 0, tabs.Length - 1);
            for (int i = 0; i < navButtons.Length; i++)
            {
                if (i == tabIndex)
                    navButtons[i].AddToClassList("sn-nav-active");
                else
                    navButtons[i].RemoveFromClassList("sn-nav-active");
            }

            // Start zawsze budujemy od nowa, żeby powrót na niego nigdy nie pokazał pustej albo starej strony.
            if (tabIndex == StudioTabIndex.Start)
                dirty[tabIndex] = true;

            for (int i = 0; i < tabs.Length; i++)
                tabs[i].Root.style.display = i == tabIndex ? DisplayStyle.Flex : DisplayStyle.None;

            RebuildActiveIfDirty();
        }

        private void MarkAllDirty()
        {
            if (dirty == null)
                return;

            for (int i = 0; i < dirty.Length; i++)
                dirty[i] = true;
        }

        private void RebuildActive()
        {
            RebuildActiveIfDirty();
        }

        private void RebuildActiveIfDirty()
        {
            if (tabs == null || !dirty[tabIndex])
                return;

            dirty[tabIndex] = false;
            try
            {
                tabs[tabIndex].Rebuild();
            }
            catch (System.Exception exception)
            {
                Debug.LogException(exception);
                VisualElement root = tabs[tabIndex].Root;
                root.Add(StudioUi.Callout(CalloutKind.Warning,
                    Loc.F("Nie udało się zbudować tej zakładki: {0}. Szczegóły są w Console.", exception.Message)));
                dirty[tabIndex] = true;
            }
        }

        // ---------------------------------------------------------------- zdarzenia edytora

        private void OnUndoRedo()
        {
            if (tabs == null)
                return;

            MarkAllDirty();
            RebuildActive();
        }

        private void OnProjectChange()
        {
            if (tabs == null)
                return;

            ReloadStatues();
            RefreshHeader();
            MarkAllDirty();
            RebuildActive();
        }

        private void OnSelectionChange()
        {
            if (tabs == null)
                return;

            var selected = Selection.activeObject as StatueDefinition;
            if (selected == null || !context.Statues.Contains(selected) || selected == context.Statue)
                return;

            selectedStatue = selected;
            selectedSeason = string.Empty;
            context.Statue = selected;
            context.SeasonId = string.Empty;
            RefreshHeader();
            MarkAllDirty();
            RebuildActive();
        }
    }
}
