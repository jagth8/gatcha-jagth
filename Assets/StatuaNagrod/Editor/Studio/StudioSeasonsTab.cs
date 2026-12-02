using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace StatuaNagrod.EditorTools
{
    // Zakładka „Pory roku”: tworzy katalog pór i same pory (nazwa, kolor, ikona) bez Create → w oknie Project,
    // pokazuje listę pór z pełną edycją i dopisuje nowe do katalogu.
    internal sealed class StudioSeasonsTab : StudioTab
    {
        private string notice = string.Empty;
        private string newName = string.Empty;
        private Color newColor = Color.white;
        private Sprite newIcon;

        public StudioSeasonsTab(StudioContext context) : base(context)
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

            if (!string.IsNullOrEmpty(notice))
            {
                page.Add(StudioUi.Callout(CalloutKind.Ok, notice));
                notice = string.Empty;
            }

            page.Add(StudioUi.Wrapped(
                Loc.T("Pory roku (np. Wiosna, Lato) dają statui osobne pule i grafiki na każdą porę. Tu tworzysz katalog pór i same pory. Ikony pór ustawisz w zakładce Grafiki, a pule pór w zakładce Statua."),
                "sn-muted"));

            SeasonCatalog catalog = FindCatalog();
            if (catalog == null)
            {
                VisualElement noCatalogBody;
                VisualElement noCatalog = StudioUi.Card(Loc.T("Katalog pór roku"), out noCatalogBody);
                noCatalogBody.Add(StudioUi.Wrapped(Loc.T("W projekcie nie ma jeszcze katalogu pór roku. Utwórz go jednym kliknięciem."), "sn-muted"));
                noCatalogBody.Add(StudioUi.Btn(Loc.T("Utwórz katalog pór roku"), () =>
                {
                    var created = ScriptableObject.CreateInstance<SeasonCatalog>();
                    StudioAssets.CreateAsset(created, StudioAssets.FolderOf(Ctx.Statue), "Katalog_Por");
                    AssetDatabase.SaveAssets();
                    StudioUi.Ping(created);
                    notice = Loc.T("Utworzono katalog pór roku.");
                    Root.schedule.Execute(Rebuild);
                }, null, true));
                page.Add(noCatalog);
                return;
            }

            VisualElement listBody;
            VisualElement list = StudioUi.Card(Loc.T("Twoje pory roku"), out listBody);
            list.AddToClassList("sn-gap-top");
            int count = 0;
            foreach (SeasonDefinition season in catalog.Seasons)
            {
                if (season == null)
                    continue;

                count++;
                VisualElement line = StudioUi.Row("sn-ready-row");
                line.Add(StudioUi.Wrapped(season.DisplayName + " (ID: " + (string.IsNullOrEmpty(season.Id) ? Loc.T("brak ID") : season.Id) + ")", "sn-grow"));
                SeasonDefinition captured = season;
                line.Add(StudioUi.Btn(Loc.T("Pokaż w Project"), () => StudioUi.Ping(captured), null, false, true));
                listBody.Add(line);

                var edit = new Foldout { text = Loc.F("Edytuj: {0}", season.DisplayName), value = false };
                edit.Add(StudioSeasonDetails.Build(catalog, season));
                listBody.Add(edit);
            }
            if (count == 0)
                listBody.Add(StudioUi.Wrapped(Loc.T("Katalog nie ma jeszcze żadnej pory."), "sn-muted"));
            page.Add(list);

            VisualElement newBody;
            VisualElement newCard = StudioUi.Card(Loc.T("Nowa pora roku"), out newBody);
            newCard.AddToClassList("sn-gap-top");

            var nameField = new TextField(Loc.T("Nazwa (np. Wiosna)")) { value = newName };
            nameField.RegisterValueChangedCallback(evt => newName = evt.newValue ?? string.Empty);
            newBody.Add(nameField);

            var colorField = new ColorField(Loc.T("Kolor")) { value = newColor };
            colorField.RegisterValueChangedCallback(evt => newColor = evt.newValue);
            newBody.Add(colorField);

            newBody.Add(StudioArtField.BuildLoose(Loc.T("Ikona pory"),
                Loc.T("Ikona obok nazwy pory w oknie statuy. Puste = sam tekst."), sprite => newIcon = sprite));

            VisualElement row = StudioUi.Row("sn-gap-top");
            row.Add(StudioUi.Btn(Loc.T("Dodaj porę"), () =>
            {
                if (string.IsNullOrWhiteSpace(newName))
                {
                    notice = string.Empty;
                    newBody.Add(StudioUi.Callout(CalloutKind.Warning, Loc.T("Wpisz nazwę pory.")));
                    return;
                }
                AddSeason(catalog, newName.Trim(), newColor, newIcon);
                notice = Loc.F("Dodano porę „{0}”.", newName.Trim());
                newName = string.Empty;
                newIcon = null;
                Root.schedule.Execute(Rebuild);
            }, null, true));
            row.Add(StudioUi.Btn(Loc.T("Dodaj 4 pory: Wiosna, Lato, Jesień, Zima"), () =>
            {
                AddSeason(catalog, "Wiosna", new Color(0.55f, 0.85f, 0.45f), null);
                AddSeason(catalog, "Lato", new Color(1f, 0.85f, 0.35f), null);
                AddSeason(catalog, "Jesień", new Color(0.85f, 0.5f, 0.2f), null);
                AddSeason(catalog, "Zima", new Color(0.6f, 0.8f, 1f), null);
                notice = Loc.T("Dodano cztery pory roku.");
                Root.schedule.Execute(Rebuild);
            }, null, false, true));
            newBody.Add(row);
            page.Add(newCard);
        }

        private void AddSeason(SeasonCatalog catalog, string name, Color color, Sprite icon)
        {
            string slug = BannerBuilder.Slug(name);
            string id = BannerBuilder.UniqueId(slug, catalog.Ids());

            var season = ScriptableObject.CreateInstance<SeasonDefinition>();
            var so = new SerializedObject(season);
            so.FindProperty("id").stringValue = id;
            so.FindProperty("displayName").stringValue = name;
            so.FindProperty("color").colorValue = color;
            so.FindProperty("icon").objectReferenceValue = icon;
            so.ApplyModifiedPropertiesWithoutUndo();
            StudioAssets.CreateAsset(season, StudioAssets.FolderOf(catalog), "Pora_" + slug);

            var catalogSo = new SerializedObject(catalog);
            SerializedProperty seasons = catalogSo.FindProperty("seasons");
            seasons.arraySize++;
            seasons.GetArrayElementAtIndex(seasons.arraySize - 1).objectReferenceValue = season;
            catalogSo.ApplyModifiedProperties();
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
        }

        private static SeasonCatalog FindCatalog()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:SeasonCatalog"))
            {
                var catalog = AssetDatabase.LoadAssetAtPath<SeasonCatalog>(AssetDatabase.GUIDToAssetPath(guid));
                if (catalog != null)
                    return catalog;
            }
            return null;
        }
    }
}
