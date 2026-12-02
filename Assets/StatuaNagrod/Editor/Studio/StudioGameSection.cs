using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace StatuaNagrod.EditorTools
{
    // Sekcje strony Start: „Dodaj do gry” (wstaw do sceny, prefaby, własny model, połączenie z ekwipunkiem, lista „Gotowość gry”)
    // oraz „Waluty” (lista walut projektu i formularz nowej waluty). Wyniki akcji idą przez showMessage,
    // a zakładka po nim przebudowuje się sama, więc lista gotowości zawsze pokazuje aktualny stan.
    internal static class StudioGameSection
    {
        // Ustawienia pamiętane między przebudowami strony (nie zapisują się do projektu).
        private static bool lastIs2D;
        private static GameObject lastModel;
        private static string lastBridgeName = BridgeScriptTemplate.DefaultClassName;

        public static VisualElement Build(StudioContext ctx, Action<string> showMessage)
        {
            VisualElement page = StudioUi.Div();
            page.Add(BuildAddToGame(ctx, showMessage));
            page.Add(BuildCurrencies(ctx, showMessage));
            return page;
        }

        // ---------------------------------------------------------------- Dodaj do gry

        private static VisualElement BuildAddToGame(StudioContext ctx, Action<string> showMessage)
        {
            VisualElement body;
            VisualElement card = StudioUi.Card(Loc.T("Dodaj do gry"), out body);
            card.AddToClassList("sn-gap-top");

            StatueDefinition statue = ctx.Statue;

            body.Add(StudioUi.Wrapped(
                Loc.T("Wstaw wybraną statuę do swojej gry: do otwartej sceny, jako prefab albo na własnym modelu. Dodatek nie zmienia skryptów gry."),
                "sn-muted"));

            var modeField = new DropdownField(Loc.T("Domyślny model"),
                new List<string> { Loc.T("Kapsuła 3D"), Loc.T("Kwadrat 2D (sprite)") }, lastIs2D ? 1 : 0);
            modeField.tooltip = Loc.T("Domyślny model statuy w scenie i w prefabie. Możesz go potem zastąpić własnym modelem.");
            modeField.RegisterValueChangedCallback(evt => lastIs2D = modeField.index == 1);
            body.Add(modeField);

            VisualElement row = StudioUi.Row("sn-gap-top");
            row.Add(StudioUi.Btn(Loc.T("Wstaw do sceny"), () =>
            {
                showMessage(StatueScenePlacer.PlaceInOpenScene(statue, lastIs2D));
            }, Loc.T("Dodaje do otwartej sceny statuę (na zaznaczonym obiekcie albo z domyślnym modelem) i Systemy statuy, jeśli ich brakuje."), true));
            row.Add(StudioUi.Btn(Loc.T("Utwórz prefab statuy"), () =>
            {
                showMessage(StatuePrefabBuilder.CreateStatuePrefab(statue, lastIs2D));
            }, Loc.T("Zapisuje statuę jako prefab w Assets/_Game/Prefabs/StatuaNagrod.")));
            row.Add(StudioUi.Btn(Loc.T("Utwórz prefab systemów"), () =>
            {
                showMessage(StatuePrefabBuilder.CreateSystemsPrefab());
            }, Loc.T("Zapisuje prefab Systemy_Statuy (PlayerStateHolder i RewardLookup). Potrzebny raz na scenę.")));
            body.Add(row);

            // Własny model.
            body.Add(StudioUi.Text(Loc.T("Własny model"), "sn-bold", "sn-gap-top"));
            body.Add(StudioUi.Wrapped(
                Loc.T("Zaznacz statuę w scenie (albo prefab statuy w oknie Project), wskaż własny model lub prefab i kliknij „Zamień model”. Domyślna kapsuła albo kwadrat zostaną zastąpione."),
                "sn-muted"));
            var modelField = new ObjectField(Loc.T("Własny model")) { objectType = typeof(GameObject), allowSceneObjects = true };
            modelField.SetValueWithoutNotify(lastModel);
            modelField.RegisterValueChangedCallback(evt => lastModel = evt.newValue as GameObject);
            body.Add(modelField);
            VisualElement swapRow = StudioUi.Row("sn-gap-top");
            swapRow.Add(StudioUi.Btn(Loc.T("Zamień model"), () =>
            {
                showMessage(StatueModelSwap.ReplaceAny(Selection.activeGameObject, lastModel));
            }, Loc.T("Zastępuje domyślny model zaznaczonej statuy wskazanym modelem. Ctrl+Z cofa zmianę w scenie.")));
            body.Add(swapRow);

            // Połączenie z ekwipunkiem.
            body.Add(StudioUi.Text(Loc.T("Połączenie z ekwipunkiem"), "sn-bold", "sn-gap-top"));
            body.Add(StudioUi.Wrapped(
                Loc.T("Tworzy gotowy skrypt, który przepisuje wylosowane nagrody do Twojego ekwipunku oraz pozwala grze dawać i odbierać walutę. Plik trafia do Assets/_Game/Scripts/StatuaNagrod i nigdy nie jest nadpisywany."),
                "sn-muted"));
            var bridgeField = new TextField(Loc.T("Nazwa klasy")) { value = lastBridgeName };
            bridgeField.tooltip = Loc.T("Nazwa skryptu. Polskie znaki i spacje zostaną zamienione na poprawną nazwę klasy.");
            bridgeField.RegisterValueChangedCallback(evt => lastBridgeName = evt.newValue ?? string.Empty);
            body.Add(bridgeField);
            VisualElement bridgeRow = StudioUi.Row("sn-gap-top");
            bridgeRow.Add(StudioUi.Btn(Loc.T("Utwórz połączenie z ekwipunkiem"), () =>
            {
                showMessage(StatueBridgeWriter.Write(lastBridgeName));
            }, Loc.T("Zapisuje skrypt połączenia i zaznacza go w oknie Project.")));
            body.Add(bridgeRow);

            // Gotowość gry.
            body.Add(StudioUi.Text(Loc.T("Gotowość gry"), "sn-bold", "sn-gap-top"));
            body.Add(StudioUi.Wrapped(
                Loc.T("Sprawdza otwartą scenę. Lista odświeża się po każdej akcji powyżej."), "sn-muted"));
            foreach ((bool ok, string text) item in StatueScenePlacer.Readiness(statue))
            {
                VisualElement line = StudioUi.Row("sn-ready-row");
                line.Add(StudioUi.Text(item.ok ? "✔" : "✖", "sn-ready-mark", item.ok ? "sn-ready-ok" : "sn-ready-miss"));
                line.Add(StudioUi.Wrapped(item.text, item.ok ? "sn-ready-ok" : "sn-ready-miss"));
                body.Add(line);
            }

            return card;
        }

        // ---------------------------------------------------------------- Waluty

        private static VisualElement BuildCurrencies(StudioContext ctx, Action<string> showMessage)
        {
            VisualElement body;
            VisualElement card = StudioUi.Card(Loc.T("Waluty"), out body);
            card.AddToClassList("sn-gap-top");

            body.Add(StudioUi.Wrapped(
                Loc.T("Każda waluta ma osobne saldo gracza, np. kryształy i monety. Statua płaci wybraną walutą (pole Waluta w zakładce Statua), a puste pole to żetony. Walutę dopisujesz graczowi w grze przez AddCurrency."),
                "sn-muted"));

            List<CurrencyDefinition> currencies = StudioAssets.AllCurrencies();
            if (currencies.Count == 0)
            {
                body.Add(StudioUi.Wrapped(Loc.T("W projekcie nie ma jeszcze własnych walut. Statuy płacą żetonami."), "sn-muted", "sn-gap-top"));
            }

            var idCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (CurrencyDefinition currency in currencies)
            {
                if (string.IsNullOrEmpty(currency.Id))
                    continue;

                int count;
                idCounts.TryGetValue(currency.Id, out count);
                idCounts[currency.Id] = count + 1;
            }

            foreach (CurrencyDefinition currency in currencies)
            {
                VisualElement line = StudioUi.Row("sn-ready-row");
                string id = string.IsNullOrEmpty(currency.Id) ? Loc.T("brak ID") : currency.Id;
                line.Add(StudioUi.Wrapped(
                    Loc.F("{0} (ID: {1}), saldo początkowe: {2}", currency.Names.Title, id, currency.StartingAmount), "sn-grow"));
                line.Add(StudioUi.Btn(Loc.T("Pokaż w Project"), () => StudioUi.Ping(currency), null, false, true));
                body.Add(line);

                if (string.IsNullOrEmpty(currency.Id))
                {
                    body.Add(StudioUi.Callout(CalloutKind.Warning,
                        Loc.F("Waluta „{0}” nie ma ID, więc jej saldo jest liczone razem z żetonami. Wpisz ID w jej assecie.", currency.Names.Title)));
                }
                else if (idCounts[currency.Id] > 1)
                {
                    body.Add(StudioUi.Callout(CalloutKind.Warning,
                        Loc.F("ID „{0}” ma więcej niż jedna waluta, więc ich salda się zleją. Zmień ID w jednym z assetów.", currency.Id)));
                }
            }

            body.Add(BuildNewCurrency(ctx, showMessage));
            return card;
        }

        private static VisualElement BuildNewCurrency(StudioContext ctx, Action<string> showMessage)
        {
            var foldout = new Foldout { text = Loc.T("Nowa waluta"), value = false };
            foldout.AddToClassList("sn-gap-top");

            string one = string.Empty;
            string few = string.Empty;
            string many = string.Empty;
            Sprite icon = null;
            int startingAmount = 0;
            VisualElement message = StudioUi.Div("sn-gap-top");

            foldout.Add(StudioUi.Wrapped(
                Loc.T("Wpisz nazwę w trzech formach. Puste „2–4” i „5 i więcej” uzupełnią się formą „1 sztuka”."), "sn-muted"));

            var oneField = new TextField(Loc.T("1 sztuka (np. moneta)"));
            oneField.RegisterValueChangedCallback(evt => one = evt.newValue ?? string.Empty);
            foldout.Add(oneField);

            var fewField = new TextField(Loc.T("2–4 sztuki (np. monety)"));
            fewField.RegisterValueChangedCallback(evt => few = evt.newValue ?? string.Empty);
            foldout.Add(fewField);

            var manyField = new TextField(Loc.T("5 i więcej (np. monet)"));
            manyField.RegisterValueChangedCallback(evt => many = evt.newValue ?? string.Empty);
            foldout.Add(manyField);

            var startField = new IntegerField(Loc.T("Saldo początkowe nowej gry"));
            startField.tooltip = Loc.T("Ile tej waluty gracz ma na starcie nowej gry (0 = nic). Wczytany zapis ma pierwszeństwo.");
            startField.RegisterValueChangedCallback(evt => startingAmount = Mathf.Max(0, evt.newValue));
            foldout.Add(startField);

            foldout.Add(StudioArtField.BuildLoose(Loc.T("Ikona waluty"),
                Loc.T("Ikona waluty obok salda w oknie statuy. Puste = sam tekst."),
                sprite => icon = sprite));

            foldout.Add(message);

            VisualElement row = StudioUi.Row("sn-gap-top");
            row.Add(StudioUi.Btn(Loc.T("Utwórz walutę"), () =>
            {
                message.Clear();
                if (string.IsNullOrWhiteSpace(one))
                {
                    message.Add(StudioUi.Callout(CalloutKind.Warning, Loc.T("Wpisz nazwę waluty w formie „1 sztuka”.")));
                    return;
                }

                var names = new CurrencyName(one, few, many);
                string slug = BannerBuilder.Slug(names.One);
                string currencyId = StatueBuilder.UniqueCurrencyId(slug, StudioAssets.ExistingCurrencyIds());
                var asset = ScriptableObject.CreateInstance<CurrencyDefinition>();
                BannerBuilder.FillCurrency(asset, names.One, names.Few, names.Many, icon, currencyId, startingAmount);
                StudioAssets.CreateAsset(asset, StudioAssets.FolderOf(ctx.Statue), "Waluta_" + slug);
                AssetDatabase.SaveAssets();

                showMessage(Loc.F("Utworzono walutę „{0}” (ID: {1}). Wybierz ją w polu Waluta w zakładce Statua.", names.Title, currencyId));
            }, Loc.T("Tworzy asset waluty. Nie przypisuje jej żadnej statui."), true, true));
            foldout.Add(row);
            return foldout;
        }
    }
}
