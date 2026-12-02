using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace StatuaNagrod.EditorTools
{
    // Zakładka „Materiały”: lista materiałów z potworów, edycja wybranego materiału i jego dropów (ta część),
    // a niżej ustawienia materiałów wybranej statuy, podgląd puli i kombinacje ręczne (StudioMaterialsStatue.cs).
    // Zmiany idą przez SerializedObject, więc Ctrl+Z je cofa (także usunięcie dropu).
    internal sealed partial class StudioMaterialsTab : StudioTab
    {
        private const string FallbackMaterialsFolder = "Assets/_Game/Data/StatuaNagrod/Materials";

        private readonly List<MaterialDefinition> allMaterials = new List<MaterialDefinition>();
        private readonly StudioRewardChoices choices = new StudioRewardChoices();
        private readonly List<StudioDropsEditor> detailEditors = new List<StudioDropsEditor>();
        private MaterialDefinition selectedMaterial;
        private SerializedObject materialSerialized;
        private VisualElement listHost;
        private VisualElement detailHost;
        private VisualElement statueHost;

        public StudioMaterialsTab(StudioContext context) : base(context)
        {
        }

        public override void Dispose()
        {
            DisposeDetail();
            DisposeStatue();
        }

        public override void OnSearchChanged()
        {
            RenderList();
        }

        // ---------------------------------------------------------------- budowa

        public override void Rebuild()
        {
            Content.Clear();
            DisposeDetail();
            DisposeStatue();
            listHost = null;
            detailHost = null;
            statueHost = null;

            allMaterials.Clear();
            allMaterials.AddRange(MaterialAutoSync.LoadAllMaterials());
            choices.Reload();
            // Usunięty materiał ma w Unity „fałszywy null”, więc sam test na null wystarczy.
            if (selectedMaterial == null)
                selectedMaterial = null;

            VisualElement page = StudioUi.Div("sn-page");
            Content.Add(page);

            VisualElement listBody;
            page.Add(StudioUi.Card(Loc.T("Materiały w projekcie"), out listBody));
            listBody.Add(StudioUi.Wrapped(
                Loc.T("Materiał to przedmiot wypadający z potwora. Każdy ma własną tabelę dropów. Listę zawężasz polem szukania u góry okna (nazwa materiału, potwora albo ID)."), "sn-muted", "sn-mini"));
            listHost = StudioUi.Div("sn-gap-top");
            listBody.Add(listHost);
            listBody.Add(StudioUi.Btn(Loc.T("Nowy materiał"), NewMaterial,
                Loc.T("Tworzy plik materiału obok istniejących, z unikalnym tymczasowym ID."), true));

            detailHost = StudioUi.Div();
            page.Add(detailHost);
            statueHost = StudioUi.Div();
            page.Add(statueHost);

            RenderList();
            RenderDetail();
            RenderStatue();
        }

        // ---------------------------------------------------------------- lista materiałów

        private void RenderList()
        {
            if (listHost == null)
                return;

            listHost.Clear();

            if (allMaterials.Count == 0)
            {
                listHost.Add(StudioUi.Callout(CalloutKind.Info,
                    Loc.T("W projekcie nie ma jeszcze żadnego materiału. Kliknij „Nowy materiał” albo utwórz go w Project: prawy klik → Create → Statua Nagród → Materiał.")));
                return;
            }

            int shown = 0;
            foreach (MaterialDefinition material in MaterialSearch.Filter(allMaterials, string.Empty))
            {
                if (!SearchText.Matches(Ctx.Search, material.DisplayName, material.MonsterName, material.Id))
                    continue;

                shown++;
                MaterialDefinition captured = material;

                VisualElement item = StudioUi.Row("sn-list-item");
                if (material == selectedMaterial)
                    item.AddToClassList("sn-selected");

                item.Add(StudioUi.Text(material.DisplayName, "sn-grow"));
                if (string.IsNullOrEmpty(material.Id))
                    item.Add(StudioUi.Text(Loc.T("brak ID"), "sn-muted", "sn-mini", "sn-gap-right"));
                if (!string.IsNullOrEmpty(material.MonsterName))
                    item.Add(StudioUi.Text(Loc.F("Potwór: {0}", material.MonsterName), "sn-muted", "sn-mini", "sn-gap-right"));

                int dropCount = material.Drops.Count;
                Label badge = StudioUi.Text(dropCount.ToString(), "sn-badge");
                if (dropCount == 0)
                    badge.AddToClassList("sn-badge-zero");
                badge.tooltip = dropCount == 0 ? Loc.T("Ten materiał nie ma dropów.") : Loc.T("Liczba dropów tego materiału.");
                item.Add(badge);

                item.RegisterCallback<ClickEvent>(evt =>
                {
                    selectedMaterial = captured;
                    RenderList();
                    RenderDetail();
                });
                listHost.Add(item);
            }

            if (shown == 0)
                listHost.Add(StudioUi.Text(Loc.T("Żaden materiał nie pasuje do wyszukiwania."), "sn-empty"));
        }

        // Tworzy plik materiału obok istniejących (albo w folderze domyślnym) z unikalnym ID.
        // ID „material_nowy_N” jest tymczasowe: zmień je na własne, zanim gra zacznie zapisywać postęp.
        private void NewMaterial()
        {
            string folder = FallbackMaterialsFolder;
            foreach (MaterialDefinition existing in allMaterials)
            {
                string existingPath = AssetDatabase.GetAssetPath(existing);
                int slash = string.IsNullOrEmpty(existingPath) ? -1 : existingPath.LastIndexOf('/');
                if (slash > 0)
                {
                    folder = existingPath.Substring(0, slash);
                    break;
                }
            }

            StatuaNagrodWindow.EnsureAssetFolder(folder);

            var usedIds = new HashSet<string>();
            foreach (MaterialDefinition other in allMaterials)
            {
                if (other != null && !string.IsNullOrEmpty(other.Id))
                    usedIds.Add(other.Id);
            }

            int number = 1;
            while (usedIds.Contains("material_nowy_" + number))
                number++;

            string path = AssetDatabase.GenerateUniqueAssetPath(folder + "/Material_Nowy_" + number + ".asset");

            var instance = ScriptableObject.CreateInstance<MaterialDefinition>();
            using (var serialized = new SerializedObject(instance))
            {
                serialized.FindProperty("id").stringValue = "material_nowy_" + number;
                serialized.FindProperty("displayName").stringValue = "Nowy materiał " + number;
                serialized.FindProperty("monsterName").stringValue = string.Empty;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            AssetDatabase.CreateAsset(instance, path);
            Undo.RegisterCreatedObjectUndo(instance, Loc.T("Nowy materiał"));
            Debug.Log(Loc.F("Statua Nagród: utworzono materiał {0} (ID: material_nowy_{1}). Zmień ID, nazwę i potwora w sekcji „Wybrany materiał”.", path, number), instance);

            selectedMaterial = instance;
            Root.schedule.Execute(Rebuild);
        }

        // ---------------------------------------------------------------- wybrany materiał

        private void RenderDetail()
        {
            if (detailHost == null)
                return;

            detailHost.Clear();
            DisposeDetail();

            VisualElement body;
            if (selectedMaterial == null)
            {
                detailHost.Add(StudioUi.Card(Loc.T("Wybrany materiał"), out body));
                body.Add(StudioUi.Text(Loc.T("Kliknij materiał na liście albo utwórz nowy."), "sn-muted"));
                return;
            }

            materialSerialized = new SerializedObject(selectedMaterial);

            VisualElement card = StudioUi.Card(Loc.T("Wybrany materiał"), out body);
            detailHost.Add(card);
            body.Add(BoundField("id", Loc.T("ID"), Loc.T("Stałe ID zapisu gry, np. material_luska_smoka. Po starcie gry go nie zmieniaj.")));
            body.Add(BoundField("displayName", Loc.T("Nazwa"), Loc.T("Nazwa pokazywana graczowi.")));
            body.Add(BoundField("monsterName", Loc.T("Potwór"), Loc.T("Z którego potwora wypada materiał (służy do wyszukiwania).")));
            body.Add(BoundField("icon", Loc.T("Ikona"), Loc.T("Okno gracza jeszcze jej nie rysuje.")));

            // Zmiana nazwy, potwora albo ID odświeża listę.
            card.TrackSerializedObjectValue(materialSerialized, changedMaterial => RenderList());

            VisualElement dropsBody;
            detailHost.Add(StudioUi.Card(Loc.T("Dropy tego materiału"), out dropsBody));
            dropsBody.Add(StudioUi.Wrapped(
                Loc.T("Każdy drop ma własny suwak 0–100. Suwaki są niezależne: ruch jednego nie zmienia pozostałych. Szansa w materiale to siła dropu podzielona przez sumę sił wszystkich dropów."), "sn-muted", "sn-mini"));

            var editor = new StudioDropsEditor(materialSerialized, "drops", Loc.T("Szansa w tym materiale"), choices, OnMaterialChanged);
            detailEditors.Add(editor);
            dropsBody.Add(editor.Root);
        }

        private PropertyField BoundField(string propertyName, string label, string tooltip)
        {
            var field = new PropertyField(materialSerialized.FindProperty(propertyName), label);
            field.tooltip = tooltip;
            field.Bind(materialSerialized);
            return field;
        }

        private void OnMaterialChanged()
        {
            RenderList();
            RenderPreviewResult();
        }

        private void DisposeDetail()
        {
            foreach (StudioDropsEditor editor in detailEditors)
                editor.Dispose();
            detailEditors.Clear();

            if (materialSerialized != null)
            {
                materialSerialized.Dispose();
                materialSerialized = null;
            }
        }
    }
}
