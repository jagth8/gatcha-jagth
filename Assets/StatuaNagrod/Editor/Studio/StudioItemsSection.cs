using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using StatuaNagrod.Gameplay;

namespace StatuaNagrod.EditorTools
{
    // Zakładka „Przedmioty”: sekcje „Przedmioty specjalne” (np. złoty klucz ze skrzynką o procentach rzadkości)
    // oraz „Klucze eventowe” (adres serwera, test adresu i przykład pliku JSON).
    internal static class StudioItemsSection
    {
        private const string ExampleJson =
            "{\n  \"version\": 1,\n  \"serverTimeUtc\": \"2026-12-02T10:00:00Z\",\n  \"keys\": [\n" +
            "    { \"id\": \"zima_2026\", \"name\": \"Klucz zimy\", \"bannerId\": \"baner_zimowy\", \"expiresUtc\": \"2026-12-31T23:59:59Z\" }\n  ],\n" +
            "  \"seasons\": [ { \"id\": \"zima\", \"startUtc\": \"2026-12-01T00:00:00Z\", \"endUtc\": \"2026-12-08T23:59:59Z\" } ],\n" +
            "  \"banners\": [ { \"id\": \"baner_zimowy\", \"startUtc\": \"2026-12-01T00:00:00Z\", \"endUtc\": \"2026-12-31T23:59:59Z\" } ]\n}";

        private static readonly string[] RarityNames = { "Pospolita", "Niepospolita", "Rzadka", "Legendarna" };

        // Pamiętane między przebudowami strony.
        private static string checkMessage = string.Empty;
        private static bool checkOk;

        public static VisualElement Build(StudioContext ctx, Action<string> showMessage)
        {
            return BuildItems(ctx, showMessage);
        }

        public static VisualElement BuildKeys(StudioContext ctx, Action<string> showMessage)
        {
            return BuildEventKeys(ctx, showMessage);
        }

        // ---------------------------------------------------------------- Przedmioty specjalne

        private static VisualElement BuildItems(StudioContext ctx, Action<string> showMessage)
        {
            VisualElement body;
            VisualElement card = StudioUi.Card(Loc.T("Przedmioty specjalne"), out body);
            card.AddToClassList("sn-gap-top");

            body.Add(StudioUi.Wrapped(
                Loc.T("Przedmiot specjalny (np. złoty klucz) ma dowolną nazwę i obrazek. Gracz trzyma go w ekwipunku w kieszeni „Przedmioty kluczowe”, a użyty przy statui otwiera skrzynkę: jedno losowanie z jej puli, bez kosztu, gwarancji i banera. Przedmiot dodajesz graczowi w grze przez AddSpecialItem."),
                "sn-muted"));

            PlayerStateHolder holder = UnityEngine.Object.FindFirstObjectByType<PlayerStateHolder>();
            List<SpecialItemDefinition> items = StudioAssets.AllSpecialItems();
            if (items.Count == 0)
                body.Add(StudioUi.Wrapped(Loc.T("W projekcie nie ma jeszcze przedmiotów specjalnych."), "sn-muted", "sn-gap-top"));

            foreach (SpecialItemDefinition item in items)
            {
                VisualElement line = StudioUi.Row("sn-ready-row");
                string id = string.IsNullOrEmpty(item.Id) ? Loc.T("brak ID") : item.Id;
                string pool = item.Pool != null ? item.Pool.DisplayName : Loc.T("brak puli");
                line.Add(StudioUi.Wrapped(Loc.F("{0} (ID: {1}), skrzynka: {2}", item.DisplayName, id, pool), "sn-grow"));
                if (holder != null)
                {
                    SpecialItemDefinition captured = item;
                    if (IsRegistered(holder, item))
                    {
                        line.Add(StudioUi.Text(Loc.T("Jest w scenie"), "sn-muted"));
                    }
                    else
                    {
                        line.Add(StudioUi.Btn(Loc.T("Dodaj do sceny"), () =>
                        {
                            Register(holder, captured);
                            showMessage(Loc.F("Dodano przedmiot „{0}” do listy przedmiotów w scenie.", captured.DisplayName));
                        }, Loc.T("Wpisuje przedmiot na listę przedmiotów w PlayerStateHolder, żeby gra go znała."), false, true));
                    }
                }
                line.Add(StudioUi.Btn(Loc.T("Pokaż w Project"), () => StudioUi.Ping(item), null, false, true));
                body.Add(line);

                // Pełna edycja przedmiotu (nazwa, opis, obrazek, skrzynka, statuy, liczby) bez wychodzenia ze Studio.
                var edit = new Foldout { text = Loc.F("Edytuj: {0}", item.DisplayName), value = false };
                edit.Add(new InspectorElement(item));
                body.Add(edit);
            }

            if (items.Count > 0)
            {
                VisualElement allRow = StudioUi.Row("sn-gap-top");
                allRow.Add(StudioUi.Btn(Loc.T("Dodaj wszystkie przedmioty do wszystkich scen"), () =>
                {
                    if (!EditorUtility.DisplayDialog(Loc.T("Dodaj przedmioty do scen"),
                        Loc.T("Dodatek otworzy po kolei każdą scenę z Systemami statuy, dopisze do niej wszystkie przedmioty specjalne i zapisze scenę. Kontynuować?"),
                        Loc.T("Tak"), Loc.T("Anuluj")))
                        return;
                    showMessage(Loc.F("Dodano przedmioty do Systemów statuy w scenach: {0}.", RegisterInAllScenes(items)));
                }, Loc.T("Dzięki temu przycisk „+1 przedmiot (test)” i ekwipunek działają też w scenie demo."), false, true));
                body.Add(allRow);
            }

            body.Add(BuildNewItem(ctx, showMessage, items.Count == 0));
            return card;
        }

        private static VisualElement BuildNewItem(StudioContext ctx, Action<string> showMessage, bool open)
        {
            var foldout = new Foldout { text = Loc.T("Nowy przedmiot specjalny"), value = open };
            foldout.AddToClassList("sn-gap-top");

            string name = string.Empty;
            string description = string.Empty;
            Sprite icon = null;
            int consume = 1;
            int draws = 1;
            bool onlyThisStatue = false;
            var selected = new List<RewardDefinition>();
            var percents = new double[RarityNames.Length];
            VisualElement summary = StudioUi.Div("sn-gap-top");
            VisualElement message = StudioUi.Div("sn-gap-top");

            var nameField = new TextField(Loc.T("Nazwa (np. Złoty klucz)"));
            nameField.RegisterValueChangedCallback(evt => name = evt.newValue ?? string.Empty);
            foldout.Add(nameField);

            var descField = new TextField(Loc.T("Opis")) { multiline = true };
            descField.RegisterValueChangedCallback(evt => description = evt.newValue ?? string.Empty);
            foldout.Add(descField);

            foldout.Add(StudioArtField.BuildLoose(Loc.T("Obrazek przedmiotu"),
                Loc.T("Obrazek przedmiotu w ekwipunku. Puste = sam tekst."), sprite => icon = sprite));

            var consumeField = new IntegerField(Loc.T("Sztuk na jedno użycie")) { value = 1 };
            consumeField.RegisterValueChangedCallback(evt =>
            {
                consume = Mathf.Max(1, evt.newValue);
                if (consume != evt.newValue)
                    consumeField.SetValueWithoutNotify(consume);
            });
            foldout.Add(consumeField);

            var drawsField = new IntegerField(Loc.T("Ile nagród z jednej skrzynki")) { value = 1 };
            drawsField.tooltip = Loc.T("Tyle razy losujemy z puli skrzynki po jednym użyciu przedmiotu (1-100).");
            drawsField.RegisterValueChangedCallback(evt =>
            {
                draws = Mathf.Clamp(evt.newValue, 1, 100);
                if (draws != evt.newValue)
                    drawsField.SetValueWithoutNotify(draws);
            });
            foldout.Add(drawsField);

            var statueToggle = new Toggle(Loc.T("Działa tylko przy wybranej statui"));
            statueToggle.tooltip = Loc.T("Odznaczone = przedmiot działa przy każdej statui.");
            statueToggle.RegisterValueChangedCallback(evt => onlyThisStatue = evt.newValue);
            foldout.Add(statueToggle);

            // Skrzynka.
            foldout.Add(StudioUi.Text(Loc.T("Skrzynka z procentami"), "sn-bold", "sn-gap-top"));
            foldout.Add(StudioUi.Wrapped(
                Loc.T("Zaznacz nagrody w skrzynce i wpisz, ile procent ma wypaść z każdej rzadkości (razem 100). Dodatek sam utworzy pulę skrzynki i przeliczy procenty na wagi, nic nie kodujesz."),
                "sn-muted"));


            for (int i = 0; i < RarityNames.Length; i++)
            {
                int index = i;
                var field = new DoubleField(Loc.F("{0} (%)", Loc.T(RarityNames[i])));
                field.RegisterValueChangedCallback(evt =>
                {
                    percents[index] = evt.newValue;
                    RefreshSummary(summary, selected, percents);
                });
                foldout.Add(field);
            }
            foldout.Add(summary);

            List<RewardDefinition> rewards = StudioAssets.AllRewards();
            if (rewards.Count == 0)
            {
                foldout.Add(StudioUi.Wrapped(Loc.T("W projekcie nie ma jeszcze nagród."), "sn-muted"));
            }
            foreach (RewardDefinition reward in rewards)
            {
                RewardDefinition captured = reward;
                var toggle = new Toggle(Loc.F("{0} ({1})", reward.DisplayName, Loc.T(RarityNames[(int)reward.Rarity])));
                toggle.RegisterValueChangedCallback(evt =>
                {
                    if (evt.newValue) selected.Add(captured); else selected.Remove(captured);
                    RefreshSummary(summary, selected, percents);
                });
                foldout.Add(toggle);
            }
            RefreshSummary(summary, selected, percents);

            foldout.Add(message);

            VisualElement row = StudioUi.Row("sn-gap-top");
            row.Add(StudioUi.Btn(Loc.T("Utwórz przedmiot"), () =>
            {
                message.Clear();
                if (string.IsNullOrWhiteSpace(name))
                {
                    message.Add(StudioUi.Callout(CalloutKind.Warning, Loc.T("Wpisz nazwę przedmiotu.")));
                    return;
                }

                string slug = BannerBuilder.Slug(name);
                string folder = StudioAssets.FolderOf(ctx.Statue);
                RewardPool pool;
                RewardPool created;
                {
                    created = ScriptableObject.CreateInstance<RewardPool>();
                    string error;
                    if (!SpecialItemBuilder.FillChestPool(created, Loc.F("Skrzynka: {0}", name), selected, percents, out error))
                    {
                        UnityEngine.Object.DestroyImmediate(created);
                        message.Add(StudioUi.Callout(CalloutKind.Warning, Loc.T(error)));
                        return;
                    }
                    StudioAssets.CreateAsset(created, folder, "Pula_skrzynka_" + slug);
                    pool = created;
                }

                string itemId = BannerBuilder.UniqueId(slug, StudioAssets.ExistingSpecialItemIds());
                var item = ScriptableObject.CreateInstance<SpecialItemDefinition>();
                SpecialItemBuilder.FillItem(item, itemId, name.Trim(), description, icon, pool, consume,
                    onlyThisStatue && ctx.Statue != null ? new[] { ctx.Statue } : null, draws);
                StudioAssets.CreateAsset(item, folder, "Przedmiot_" + slug);
                AssetDatabase.SaveAssets();

                PlayerStateHolder sceneHolder = UnityEngine.Object.FindFirstObjectByType<PlayerStateHolder>();
                if (sceneHolder != null)
                {
                    Register(sceneHolder, item);
                    showMessage(Loc.F("Utworzono przedmiot „{0}” (ID: {1}) i dodano go do listy przedmiotów w scenie. Daj go graczowi przez AddSpecialItem(\"{1}\", 1). W ekwipunku w grze znajdziesz go w kieszeni „Przedmioty kluczowe”.", name.Trim(), itemId));
                }
                else
                {
                    showMessage(Loc.F("Utworzono przedmiot „{0}” (ID: {1}). W otwartej scenie nie ma Systemów statuy, więc po ich wstawieniu użyj przycisku „Dodaj do sceny” przy przedmiocie.", name.Trim(), itemId));
                }
            }, Loc.T("Tworzy asset przedmiotu i (gdy nie wskazano gotowej puli) pulę skrzynki."), true, true));
            foldout.Add(row);
            return foldout;
        }

        // Przechodzi przez wszystkie sceny projektu (poza pakietami) i dopisuje przedmioty do każdego PlayerStateHolder.
        private static int RegisterInAllScenes(List<SpecialItemDefinition> items)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return 0;

            int changedScenes = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Scene", new[] { "Assets" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                Scene scene = SceneManager.GetSceneByPath(path);
                bool wasOpen = scene.IsValid() && scene.isLoaded;
                if (!wasOpen)
                    scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);

                bool changed = false;
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    foreach (PlayerStateHolder holder in root.GetComponentsInChildren<PlayerStateHolder>(true))
                    {
                        foreach (SpecialItemDefinition item in items)
                        {
                            if (!IsRegistered(holder, item))
                            {
                                Register(holder, item);
                                changed = true;
                            }
                        }
                    }
                }

                if (changed)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                    changedScenes++;
                }

                if (!wasOpen)
                    EditorSceneManager.CloseScene(scene, true);
            }
            return changedScenes;
        }

        private static bool IsRegistered(PlayerStateHolder holder, SpecialItemDefinition item)
        {
            var serialized = new SerializedObject(holder);
            SerializedProperty list = serialized.FindProperty("specialItems");
            for (int i = 0; list != null && i < list.arraySize; i++)
            {
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == item)
                    return true;
            }
            return false;
        }

        private static void Register(PlayerStateHolder holder, SpecialItemDefinition item)
        {
            if (IsRegistered(holder, item))
                return;

            var serialized = new SerializedObject(holder);
            SerializedProperty list = serialized.FindProperty("specialItems");
            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = item;
            serialized.ApplyModifiedProperties();
            EditorUtility.SetDirty(holder);
        }

        private static void RefreshSummary(VisualElement host, List<RewardDefinition> selected, double[] percents)
        {
            host.Clear();
            double sum = 0;
            foreach (double p in percents)
                sum += p;

            var counts = new int[RarityNames.Length];
            foreach (RewardDefinition reward in selected)
                counts[(int)reward.Rarity]++;

            host.Add(StudioUi.Text(Loc.F("Suma procentów: {0} (ma być 100). Zaznaczone nagrody: {1}.",
                StudioUi.Number(sum, 2), selected.Count), "sn-muted"));
            for (int i = 0; i < percents.Length; i++)
            {
                if (percents[i] > 0 && counts[i] == 0)
                {
                    host.Add(StudioUi.Callout(CalloutKind.Warning,
                        Loc.F("Ustawiono {0}% dla rzadkości „{1}”, ale nie zaznaczono żadnej nagrody tej rzadkości.",
                            StudioUi.Number(percents[i], 2), Loc.T(RarityNames[i]))));
                }
            }
        }

        // ---------------------------------------------------------------- Klucze eventowe

        private static VisualElement BuildEventKeys(StudioContext ctx, Action<string> showMessage)
        {
            VisualElement body;
            VisualElement card = StudioUi.Card(Loc.T("Klucze eventowe"), out body);
            card.AddToClassList("sn-gap-top");

            body.Add(StudioUi.Wrapped(
                Loc.T("Klucze eventowe gra pobiera z Twojego serwera: prosty plik JSON pod adresem https. Klucz odblokowuje baner, który ma jego ID w polu „Wymaga klucza eventowego” (zakładka Banery), i działa do daty wygaśnięcia. Klucze nie są zużywane. Gracz niczego nie wysyła na serwer."),
                "sn-muted"));

            PlayerStateHolder holder = UnityEngine.Object.FindFirstObjectByType<PlayerStateHolder>();
            if (holder == null)
            {
                body.Add(StudioUi.Callout(CalloutKind.Warning,
                    Loc.T("W otwartej scenie nie ma Systemów statuy (PlayerStateHolder). Dodaj je w sekcji „Dodaj do gry”, a potem wpisz tu adres.")));
            }
            else
            {
                var serialized = new SerializedObject(holder);
                SerializedProperty urlProp = serialized.FindProperty("eventKeyUrl");
                var urlField = new TextField(Loc.T("Adres pliku z kluczami")) { value = urlProp.stringValue };
                urlField.tooltip = Loc.T("Adres https do pliku JSON z kluczami. Puste = gra nie łączy się z siecią.");
                urlField.RegisterValueChangedCallback(evt =>
                {
                    serialized.Update();
                    urlProp.stringValue = (evt.newValue ?? string.Empty).Trim();
                    serialized.ApplyModifiedProperties();
                    EditorUtility.SetDirty(holder);
                });
                body.Add(urlField);

                VisualElement result = StudioUi.Div("sn-gap-top");
                if (!string.IsNullOrEmpty(checkMessage))
                    result.Add(StudioUi.Callout(checkOk ? CalloutKind.Ok : CalloutKind.Warning, checkMessage));

                VisualElement row = StudioUi.Row("sn-gap-top");
                row.Add(StudioUi.Btn(Loc.T("Sprawdź adres"), () =>
                {
                    checkMessage = Loc.T("Sprawdzam adres…");
                    checkOk = true;
                    result.Clear();
                    result.Add(StudioUi.Callout(CalloutKind.Ok, checkMessage));
                    EventKeyChecker.Check(urlProp.stringValue, (ok, text) =>
                    {
                        checkOk = ok;
                        checkMessage = text;
                        result.Clear();
                        result.Add(StudioUi.Callout(ok ? CalloutKind.Ok : CalloutKind.Warning, text));
                    });
                }, Loc.T("Wysyła jedno żądanie GET pod ten adres i sprawdza, czy plik ma poprawny format."), true));
                body.Add(row);
                body.Add(result);
            }

            body.Add(StudioUi.Text(Loc.T("Przykład pliku na serwerze"), "sn-bold", "sn-gap-top"));
            var example = new TextField { value = ExampleJson, multiline = true, isReadOnly = true };
            body.Add(example);
            VisualElement copyRow = StudioUi.Row("sn-gap-top");
            copyRow.Add(StudioUi.Btn(Loc.T("Skopiuj przykład"), () =>
            {
                GUIUtility.systemCopyBuffer = ExampleJson;
                showMessage(Loc.T("Skopiowano przykładowy plik JSON do schowka."));
            }, null, false, true));
            body.Add(copyRow);
            return card;
        }
    }
}
