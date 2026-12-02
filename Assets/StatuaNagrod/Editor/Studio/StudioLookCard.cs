using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace StatuaNagrod.EditorTools
{
    // Karta „Wygląd i waluta statuy” w zakładce Statua: własny portret i tło okna, a także waluta zamiast żetonów
    // (nazwa w trzech formach + ikona). Każda waluta ma własne saldo gracza; puste pole waluty to żetony.
    internal static class StudioLookCard
    {
        public static VisualElement Build(StatueDefinition statue, List<SerializedObject> sink)
        {
            VisualElement body;
            VisualElement card = StudioUi.Card(Loc.T("Wygląd i waluta statuy"), out body);

            body.Add(StudioUi.Wrapped(
                Loc.T("Własny portret i tło okna tej statuy oraz waluta, za którą gracz losuje. Wszystko jest opcjonalne: puste zostawia dotychczasowy wygląd i zwykłe żetony."),
                "sn-muted"));

            body.Add(StudioArtField.Build(new ArtSlot
            {
                Group = ArtGroup.Statue,
                Owner = statue,
                Property = "portrait",
                Label = Loc.T("Portret statuy"),
                Tooltip = Loc.T("Mały portret obok tytułu okna statuy. Puste = portret z ikony puli albo brak.")
            }, sink, null));

            body.Add(StudioArtField.Build(new ArtSlot
            {
                Group = ArtGroup.Statue,
                Owner = statue,
                Property = "windowBackground",
                Label = Loc.T("Tło okna statuy"),
                Tooltip = Loc.T("Tło całego okna tej statuy. Puste = wspólne tło z komponentu okna (Panel Sprite).")
            }, sink, null));

            var statueSerialized = new SerializedObject(statue);
            sink.Add(statueSerialized);

            VisualElement currencyHost = StudioUi.Div("sn-gap-top");
            body.Add(currencyHost);
            BuildCurrency(currencyHost, statue, statueSerialized, sink);
            return card;
        }

        // ---------------------------------------------------------------- waluta

        private static void BuildCurrency(VisualElement host, StatueDefinition statue, SerializedObject statueSerialized, List<SerializedObject> sink)
        {
            host.Clear();

            host.Add(StudioUi.Text(Loc.T("Waluta"), "sn-bold"));
            host.Add(StudioUi.Wrapped(
                Loc.T("Zamiast żetonów gracz może płacić czymkolwiek innym, np. kryształami. Każda waluta ma własne saldo, a statua płaci wybraną. Puste pole to żetony, więc stare zapisy nadal działają."),
                "sn-muted"));

            VisualElement pick = StudioUi.Row("sn-art-row");
            pick.Add(StudioUi.Text(Loc.T("Waluta statuy"), "sn-art-label"));
            var field = new ObjectField { objectType = typeof(CurrencyDefinition), allowSceneObjects = false };
            field.AddToClassList("sn-art-field");
            field.tooltip = Loc.T("Puste = zwykłe żetony.");
            field.SetValueWithoutNotify(statue.Currency);
            field.RegisterValueChangedCallback(evt =>
            {
                Assign(statueSerialized, evt.newValue as CurrencyDefinition);
                host.schedule.Execute(() => BuildCurrency(host, statue, statueSerialized, sink));
            });
            pick.Add(field);
            host.Add(pick);

            CurrencyDefinition currency = statue.Currency;
            if (currency == null)
            {
                host.Add(StudioUi.Wrapped(
                    Loc.F("Teraz: {0}. Wybierz walutę z listy albo utwórz nową poniżej.", Preview(CurrencyName.Tokens)), "sn-muted"));
            }
            else
            {
                BuildCurrencyEditor(host, currency, sink);
            }

            BuildNewCurrency(host, statue, statueSerialized, sink);
        }

        private static void BuildCurrencyEditor(VisualElement host, CurrencyDefinition currency, List<SerializedObject> sink)
        {
            var so = new SerializedObject(currency);
            sink.Add(so);

            AddText(host, so, "one", Loc.T("1 sztuka (np. kryształ)"), Loc.T("Forma przy liczbie 1, np. 1 kryształ."));
            AddText(host, so, "few", Loc.T("2–4 sztuki (np. kryształy)"), Loc.T("Forma przy 2–4 sztukach, np. 2 kryształy. Ta forma jest też nazwą w etykietach (Kryształy: 5)."));
            AddText(host, so, "many", Loc.T("5 i więcej (np. kryształów)"), Loc.T("Forma przy 5 i więcej sztukach oraz po słowach „Za mało”."));

            host.Add(StudioArtField.Build(new ArtSlot
            {
                Group = ArtGroup.Currency,
                Owner = currency,
                Property = "icon",
                Label = Loc.T("Ikona waluty"),
                Tooltip = Loc.T("Ikona waluty obok salda w oknie statuy. Puste = sam tekst.")
            }, sink, null));

            Label preview = StudioUi.Text(Loc.F("Podgląd: {0}", Preview(currency.Names)), "sn-muted", "sn-gap-top");
            host.Add(preview);
            preview.TrackSerializedObjectValue(so, changed => preview.text = Loc.F("Podgląd: {0}", Preview(currency.Names)));

            host.Add(StudioUi.Btn(Loc.T("Pokaż walutę w Project"), () => StudioUi.Ping(currency), null, false, true));
        }

        private static void AddText(VisualElement host, SerializedObject so, string property, string label, string tooltip)
        {
            SerializedProperty target = so.FindProperty(property);
            if (target == null)
                return;

            var field = new PropertyField(target, label);
            field.Bind(so);
            field.tooltip = tooltip;
            host.Add(field);
        }

        // ---------------------------------------------------------------- nowa waluta

        private static void BuildNewCurrency(VisualElement host, StatueDefinition statue, SerializedObject statueSerialized, List<SerializedObject> sink)
        {
            var foldout = new Foldout { text = Loc.T("Nowa waluta"), value = false };
            foldout.AddToClassList("sn-gap-top");
            host.Add(foldout);

            string one = string.Empty;
            string few = string.Empty;
            string many = string.Empty;
            Sprite icon = null;
            int startingAmount = 0;

            Label preview = StudioUi.Text(string.Empty, "sn-muted", "sn-gap-top");
            VisualElement message = StudioUi.Div("sn-gap-top");

            System.Action refresh = () =>
            {
                preview.text = string.IsNullOrWhiteSpace(one)
                    ? string.Empty
                    : Loc.F("Podgląd: {0}", Preview(new CurrencyName(one, few, many)));
            };

            foldout.Add(StudioUi.Wrapped(
                Loc.T("Wpisz nazwę w trzech formach. Puste „2–4” i „5 i więcej” uzupełnią się formą „1 sztuka”."), "sn-muted"));

            var oneField = new TextField(Loc.T("1 sztuka (np. kryształ)"));
            oneField.RegisterValueChangedCallback(evt => { one = evt.newValue ?? string.Empty; refresh(); });
            foldout.Add(oneField);

            var fewField = new TextField(Loc.T("2–4 sztuki (np. kryształy)"));
            fewField.RegisterValueChangedCallback(evt => { few = evt.newValue ?? string.Empty; refresh(); });
            foldout.Add(fewField);

            var manyField = new TextField(Loc.T("5 i więcej (np. kryształów)"));
            manyField.RegisterValueChangedCallback(evt => { many = evt.newValue ?? string.Empty; refresh(); });
            foldout.Add(manyField);

            var startField = new IntegerField(Loc.T("Saldo początkowe nowej gry"));
            startField.tooltip = Loc.T("Ile tej waluty gracz ma na starcie nowej gry (0 = nic). Wczytany zapis ma pierwszeństwo.");
            startField.RegisterValueChangedCallback(evt => startingAmount = Mathf.Max(0, evt.newValue));
            foldout.Add(startField);

            foldout.Add(StudioArtField.BuildLoose(Loc.T("Ikona waluty"),
                Loc.T("Ikona waluty obok salda w oknie statuy. Puste = sam tekst."),
                sprite => icon = sprite));

            foldout.Add(preview);
            foldout.Add(message);

            VisualElement row = StudioUi.Row("sn-gap-top");
            row.Add(StudioUi.Btn(Loc.T("Utwórz i przypisz"), () =>
            {
                message.Clear();
                if (string.IsNullOrWhiteSpace(one))
                {
                    message.Add(StudioUi.Callout(CalloutKind.Warning, Loc.T("Wpisz nazwę waluty w formie „1 sztuka”.")));
                    return;
                }

                var names = new CurrencyName(one, few, many);
                var asset = ScriptableObject.CreateInstance<CurrencyDefinition>();
                string currencyId = StatueBuilder.UniqueCurrencyId(BannerBuilder.Slug(names.One), StudioAssets.ExistingCurrencyIds());
                BannerBuilder.FillCurrency(asset, names.One, names.Few, names.Many, icon, currencyId, startingAmount);
                StudioAssets.CreateAsset(asset, StudioAssets.FolderOf(statue), "Waluta_" + BannerBuilder.Slug(names.One));
                Assign(statueSerialized, asset);
                AssetDatabase.SaveAssets();
                host.schedule.Execute(() => BuildCurrency(host, statue, statueSerialized, sink));
            }, Loc.T("Tworzy asset waluty i wpisuje go w pole Currency tej statuy."), true, true));
            foldout.Add(row);
        }

        // ---------------------------------------------------------------- pomocnicze

        private static void Assign(SerializedObject statueSerialized, CurrencyDefinition currency)
        {
            statueSerialized.Update();
            SerializedProperty property = statueSerialized.FindProperty("currency");
            if (property == null)
                return;

            property.objectReferenceValue = currency;
            statueSerialized.ApplyModifiedProperties();
        }

        // „1 kryształ, 2 kryształy, 5 kryształów”.
        internal static string Preview(CurrencyName names)
        {
            return names.Format(1) + ", " + names.Format(2) + ", " + names.Format(5);
        }
    }
}
