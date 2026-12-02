using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using StatuaNagrod.Gameplay;

namespace StatuaNagrod.EditorTools
{
    // Zakładka „Grafiki”: jedno miejsce na własne obrazki (portret i tło statuy, bannery, ikony pór, pul, nagród i materiałów)
    // oraz zestawy ramek rzadkości. Każde pole jest opcjonalne. Puste = dotychczasowy wygląd.
    internal sealed class StudioArtTab : StudioTab
    {
        private sealed class GroupView
        {
            public Label Counter;
            public readonly List<ArtSlot> Slots = new List<ArtSlot>();
        }

        private readonly List<SerializedObject> serialized = new List<SerializedObject>();
        private readonly Dictionary<ArtGroup, GroupView> groups = new Dictionary<ArtGroup, GroupView>();
        private VisualElement page;
        private VisualElement messageHost;

        public StudioArtTab(StudioContext context) : base(context)
        {
        }

        public override void Dispose()
        {
            DisposeSerialized();
        }

        public override void Rebuild()
        {
            Content.Clear();
            DisposeSerialized();
            groups.Clear();

            page = StudioUi.Div("sn-page");
            Content.Add(page);

            StatueDefinition statue = Ctx.Statue;
            if (statue == null)
            {
                page.Add(StudioUi.Text(Loc.T("Najpierw utwórz statuę (Tools → Statua Nagród → Utwórz przykładowe dane)."), "sn-empty"));
                return;
            }

            page.Add(StudioUi.Callout(CalloutKind.Info,
                Loc.T("Tu przypisujesz własne obrazki: portret i tło statuy, obrazki banerów oraz ikony pór roku, pul, nagród i materiałów. Przeciągnij sprite z okna Project na pole albo kliknij kółko po prawej stronie pola. Wszystkie pola są opcjonalne, puste zostawia dotychczasowy wygląd. W Inspektorze grafiki ustaw Texture Type na Sprite (2D and UI).")));

            SeasonCatalog catalog = FindSeasonCatalog();
            List<ArtSlot> all = StudioArtSlots.Collect(statue, catalog, MaterialAutoSync.LoadAllMaterials());

            bool anyShown = false;
            foreach (ArtGroup group in new[] { ArtGroup.Statue, ArtGroup.Currency, ArtGroup.Banner, ArtGroup.Season, ArtGroup.Pool, ArtGroup.Reward, ArtGroup.Material })
            {
                var view = new GroupView();
                foreach (ArtSlot slot in all)
                {
                    if (slot.Group == group && StudioArtSlots.Matches(slot, Ctx.Search))
                        view.Slots.Add(slot);
                }

                if (view.Slots.Count == 0)
                {
                    if (string.IsNullOrWhiteSpace(Ctx.Search))
                        anyShown |= BuildEmptyGroupHint(group, statue, catalog);
                    continue;
                }

                anyShown = true;
                BuildGroupCard(group, view);
            }

            if (string.IsNullOrWhiteSpace(Ctx.Search) || anyShown)
                BuildFramesCard();

            if (!anyShown && !string.IsNullOrWhiteSpace(Ctx.Search))
                page.Add(StudioUi.Text(Loc.T("Nic nie pasuje do wyszukiwania."), "sn-empty"));

            page.Add(StudioUi.Btn(Loc.T("Zapisz zmiany na dysk (jak Ctrl+S)"), () => AssetDatabase.SaveAssets()));
        }

        // ---------------------------------------------------------------- grupy

        private void BuildGroupCard(ArtGroup group, GroupView view)
        {
            groups[group] = view;

            VisualElement body;
            VisualElement card = StudioUi.Card(GroupTitle(group), out body);
            page.Add(card);

            view.Counter = StudioUi.Text(string.Empty, "sn-muted");
            body.Add(view.Counter);

            foreach (ArtSlot slot in view.Slots)
                body.Add(BuildSlot(slot, () => RefreshCounter(group)));

            RefreshCounter(group);
        }

        // Grupa bez pozycji: tylko tam, gdzie brak danych jest czymś, co warto wyjaśnić.
        private bool BuildEmptyGroupHint(ArtGroup group, StatueDefinition statue, SeasonCatalog catalog)
        {
            string text = null;
            if (group == ArtGroup.Banner)
                text = Loc.T("Ta statua nie ma banerów. Dodaj baner w zakładce Bannery (przycisk „Dodaj nowy baner”), a jego obrazek ustawisz tu albo w kreatorze.");
            else if (group == ArtGroup.Season && catalog == null)
                text = Loc.T("W projekcie nie ma katalogu pór roku, więc nie ma czego tu ustawiać. Utwórz go w zakładce Pory roku.");

            if (text == null)
                return false;

            VisualElement body;
            VisualElement card = StudioUi.Card(GroupTitle(group), out body);
            body.Add(StudioUi.Wrapped(text, "sn-muted"));
            page.Add(card);
            return true;
        }

        private static string GroupTitle(ArtGroup group)
        {
            switch (group)
            {
                case ArtGroup.Statue: return Loc.T("Grafiki statuy");
                case ArtGroup.Currency: return Loc.T("Ikona waluty");
                case ArtGroup.Banner: return Loc.T("Obrazki banerów");
                case ArtGroup.Season: return Loc.T("Ikony pór roku");
                case ArtGroup.Pool: return Loc.T("Ikony pul");
                case ArtGroup.Reward: return Loc.T("Ikony nagród");
                default: return Loc.T("Ikony materiałów");
            }
        }

        private void RefreshCounter(ArtGroup group)
        {
            GroupView view;
            if (!groups.TryGetValue(group, out view) || view.Counter == null)
                return;

            int filled = 0;
            foreach (ArtSlot slot in view.Slots)
            {
                if (HasSprite(slot))
                    filled++;
            }

            view.Counter.text = Loc.F("Ustawione: {0} z {1}", filled, view.Slots.Count);
        }

        private static bool HasSprite(ArtSlot slot)
        {
            if (slot == null || slot.Owner == null)
                return false;

            var so = new SerializedObject(slot.Owner);
            SerializedProperty property = so.FindProperty(slot.Property);
            bool has = property != null && property.objectReferenceValue != null;
            so.Dispose();
            return has;
        }

        // ---------------------------------------------------------------- jedno pole

        private VisualElement BuildSlot(ArtSlot slot, System.Action onChanged)
        {
            return StudioArtField.Build(slot, serialized, onChanged);
        }

        // ---------------------------------------------------------------- ramki rzadkości

        private void BuildFramesCard()
        {
            VisualElement body;
            VisualElement card = StudioUi.Card(Loc.T("Ramki rzadkości"), out body);
            page.Add(card);

            body.Add(StudioUi.Wrapped(
                Loc.T("Zestaw ramek rysuje własną ramkę wokół nagrody w efekcie losowania, osobną dla każdej rzadkości. Najlepiej użyć grafik z przezroczystym środkiem. Zestaw trzeba przypisać do okna statuy w scenie (przycisk poniżej)."),
                "sn-muted"));

            body.Add(StudioUi.Text(SceneStatus(), "sn-muted", "sn-gap-top"));

            messageHost = StudioUi.Div();
            body.Add(messageHost);

            var sets = new List<RarityFrameSet>();
            foreach (string guid in AssetDatabase.FindAssets("t:RarityFrameSet"))
            {
                var set = AssetDatabase.LoadAssetAtPath<RarityFrameSet>(AssetDatabase.GUIDToAssetPath(guid));
                if (set != null)
                    sets.Add(set);
            }
            sets.Sort((a, b) => string.Compare(a.name, b.name, System.StringComparison.OrdinalIgnoreCase));

            if (sets.Count == 0)
            {
                body.Add(StudioUi.Wrapped(Loc.T("W projekcie nie ma jeszcze zestawu ramek. Utwórz go przyciskiem poniżej."), "sn-muted", "sn-gap-top"));
            }

            foreach (RarityFrameSet set in sets)
                body.Add(BuildFrameSet(set));

            VisualElement actions = StudioUi.Row("sn-gap-top");
            actions.Add(StudioUi.Btn(Loc.T("Utwórz zestaw ramek"), CreateFrameSet,
                Loc.T("Tworzy nowy asset z ramkami rzadkości w wybranym miejscu projektu."), true));
            body.Add(actions);
        }

        private VisualElement BuildFrameSet(RarityFrameSet set)
        {
            VisualElement box = StudioUi.Div("sn-subcard");
            box.Add(StudioUi.Text(set.name, "sn-card-title"));

            var rarities = new[] { Rarity.Common, Rarity.Uncommon, Rarity.Rare, Rarity.Legendary };
            var names = new[] { "common", "uncommon", "rare", "legendary" };
            for (int i = 0; i < rarities.Length; i++)
            {
                var slot = new ArtSlot
                {
                    Group = ArtGroup.Reward,
                    Owner = set,
                    Property = names[i],
                    Label = EditorText.RarityCapitalized(rarities[i]),
                    Tooltip = Loc.T("Ramka nagrody tej rzadkości. Puste = ta rzadkość zostaje z kolorowym tłem.")
                };
                box.Add(BuildSlot(slot, null));
            }

            var so = new SerializedObject(set);
            serialized.Add(so);
            SerializedProperty tint = so.FindProperty("tintWithRarityColor");
            if (tint != null)
            {
                var toggle = new PropertyField(tint, Loc.T("Barw ramkę kolorem rzadkości"));
                toggle.Bind(so);
                toggle.tooltip = Loc.T("Włączone: ramka dostaje kolor rzadkości. Wyłącz, jeśli ramki mają już własne kolory.");
                box.Add(toggle);
            }

            VisualElement buttons = StudioUi.Row("sn-gap-top");
            RarityFrameSet captured = set;
            buttons.Add(StudioUi.Btn(Loc.T("Użyj w oknie statuy w scenie"), () => AssignToScene(captured),
                Loc.T("Wpisuje ten zestaw w pole Rarity Frames komponentu StatueWindow w otwartej scenie."), true));
            buttons.Add(StudioUi.Btn(Loc.T("Pokaż w Project"), () => StudioUi.Ping(captured), null, false));
            box.Add(buttons);
            return box;
        }

        private static string SceneStatus()
        {
            StatueWindow[] windows = Object.FindObjectsByType<StatueWindow>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (windows.Length == 0)
                return Loc.T("W otwartej scenie nie ma okna statuy (komponentu StatueWindow).");

            var names = new List<string>();
            foreach (StatueWindow window in windows)
            {
                var so = new SerializedObject(window);
                SerializedProperty property = so.FindProperty("rarityFrames");
                var set = property != null ? property.objectReferenceValue as RarityFrameSet : null;
                string name = set != null ? set.name : Loc.T("brak zestawu");
                if (!names.Contains(name))
                    names.Add(name);
                so.Dispose();
            }

            return Loc.F("Zestaw ramek w oknie statuy w scenie: {0}", string.Join(", ", names));
        }

        private void AssignToScene(RarityFrameSet set)
        {
            messageHost.Clear();

            StatueWindow[] windows = Object.FindObjectsByType<StatueWindow>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (windows.Length == 0)
            {
                messageHost.Add(StudioUi.Callout(CalloutKind.Warning,
                    Loc.T("W otwartej scenie nie ma okna statuy (komponentu StatueWindow). Otwórz scenę z oknem i spróbuj jeszcze raz.")));
                return;
            }

            foreach (StatueWindow window in windows)
            {
                var so = new SerializedObject(window);
                SerializedProperty property = so.FindProperty("rarityFrames");
                if (property == null)
                {
                    so.Dispose();
                    continue;
                }

                property.objectReferenceValue = set;
                so.ApplyModifiedProperties();
                so.Dispose();
                EditorSceneManager.MarkSceneDirty(window.gameObject.scene);
            }

            messageHost.Add(StudioUi.Callout(CalloutKind.Ok,
                Loc.F("Zestaw „{0}” przypisano do okien statuy w scenie: {1}. Zapisz scenę (Ctrl+S).", set.name, windows.Length)));
        }

        private void CreateFrameSet()
        {
            string path = EditorUtility.SaveFilePanelInProject(
                Loc.T("Nowy zestaw ramek"), "Ramki_Rzadkosci", "asset",
                Loc.T("Wybierz, gdzie zapisać zestaw ramek rzadkości."));
            if (string.IsNullOrEmpty(path))
                return;

            var set = ScriptableObject.CreateInstance<RarityFrameSet>();
            AssetDatabase.CreateAsset(set, path);
            AssetDatabase.SaveAssets();
            StudioUi.Ping(set);
            Content.schedule.Execute(Rebuild);
        }

        // ---------------------------------------------------------------- pomocnicze

        // Pierwszy katalog pór w projekcie (zwykle jest jeden). Null, gdy projekt go nie ma.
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

        private void DisposeSerialized()
        {
            foreach (SerializedObject item in serialized)
                item.Dispose();
            serialized.Clear();
        }
    }
}
