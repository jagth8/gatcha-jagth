using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace StatuaNagrod.EditorTools
{
    // Formularz „Nowa statua”: nazwa, ID, portret, waluta, koszt próby i serii oraz start z kopii puli innej statuy
    // (albo z pustej puli). Całą pracę na assetach robi StatueBuilder.
    internal sealed class StudioStatueCreator
    {
        private readonly Action<StatueDefinition, string> onCreated;
        private readonly Action onCancel;
        private readonly List<StatueDefinition> sources = new List<StatueDefinition>();

        private string nameText = string.Empty;
        private string idText = string.Empty;
        private bool idTouched;
        private Sprite portrait;
        private CurrencyDefinition currency;
        private int costPerPull = 1;
        private int multiPullCount = 10;
        private int sourceIndex = -1;

        private TextField idField;
        private VisualElement messageHost;

        public StudioStatueCreator(Action<StatueDefinition, string> onCreated, Action onCancel)
        {
            this.onCreated = onCreated;
            this.onCancel = onCancel;
        }

        public VisualElement Build()
        {
            VisualElement body;
            VisualElement card = StudioUi.Card(Loc.T("Nowa statua"), out body);

            body.Add(StudioUi.Wrapped(
                Loc.T("Każda statua ma własną pulę dropów, własne bannery, własną cenę i walutę. Wpisz nazwę, resztę ustawiono z góry rozsądnie, a po utworzeniu zmienisz wszystko w zakładce Statua."),
                "sn-muted"));

            var nameField = new TextField(Loc.T("Nazwa statuy"));
            nameField.tooltip = Loc.T("Nazwa pokazywana graczowi, np. Posąg Ognia.");
            nameField.RegisterValueChangedCallback(evt =>
            {
                nameText = evt.newValue ?? string.Empty;
                if (!idTouched)
                    SetIdFromName();
            });
            body.Add(nameField);

            idField = new TextField(Loc.T("ID statuy"));
            idField.tooltip = Loc.T("Stałe ID zapisywane w grze. Powstaje z nazwy (małe litery bez polskich znaków). Jeśli takie ID już istnieje, kreator dopisze numer.");
            idField.RegisterValueChangedCallback(evt =>
            {
                idText = evt.newValue ?? string.Empty;
                idTouched = !string.IsNullOrWhiteSpace(idText);
                if (!idTouched)
                    SetIdFromName();
            });
            body.Add(idField);

            body.Add(StudioArtField.BuildLoose(Loc.T("Portret statuy"),
                Loc.T("Własny obrazek statuy w oknie losowania. Można go dodać też później. Puste = sam tekst."),
                sprite => portrait = sprite));

            var currencyField = new ObjectField(Loc.T("Waluta")) { objectType = typeof(CurrencyDefinition), allowSceneObjects = false };
            currencyField.tooltip = Loc.T("Waluta, którą gracz płaci za losowanie w tej statui. Puste = żetony. Nową walutę utworzysz w sekcji „Waluty” na stronie Start.");
            currencyField.RegisterValueChangedCallback(evt => currency = evt.newValue as CurrencyDefinition);
            body.Add(currencyField);

            var costField = new IntegerField(Loc.T("Koszt jednej próby")) { value = costPerPull };
            costField.tooltip = Loc.T("Ile waluty kosztuje jedno losowanie w tej statui (minimum 1).");
            costField.RegisterValueChangedCallback(evt =>
            {
                costPerPull = Mathf.Max(1, evt.newValue);
                if (costPerPull != evt.newValue)
                    costField.SetValueWithoutNotify(costPerPull);
            });
            body.Add(costField);

            var multiField = new IntegerField(Loc.T("Ile prób w serii")) { value = multiPullCount };
            multiField.tooltip = Loc.T("Ile losowań naraz daje przycisk serii (minimum 2). Cena serii to koszt próby razy ta liczba.");
            multiField.RegisterValueChangedCallback(evt =>
            {
                multiPullCount = Mathf.Max(2, evt.newValue);
                if (multiPullCount != evt.newValue)
                    multiField.SetValueWithoutNotify(multiPullCount);
            });
            body.Add(multiField);

            body.Add(BuildSourceField());

            messageHost = StudioUi.Div("sn-gap-top");
            body.Add(messageHost);

            VisualElement buttons = StudioUi.Row("sn-gap-top");
            buttons.Add(StudioUi.Btn(Loc.T("Utwórz statuę"), Create,
                Loc.T("Tworzy statuę i jej pulę, a potem ją wybiera w oknie."), true));
            buttons.Add(StudioUi.Btn(Loc.T("Anuluj"), () =>
            {
                if (onCancel != null)
                    onCancel();
            }));
            body.Add(buttons);

            return card;
        }

        private VisualElement BuildSourceField()
        {
            sources.Clear();
            var choices = new List<string> { Loc.T("Pusta pula (dropy dodasz potem)") };
            foreach (StatueDefinition statue in StudioAssets.AllStatues())
            {
                if (statue.BasePool == null)
                    continue;

                sources.Add(statue);
                choices.Add(Loc.F("Kopia puli: {0}", statue.DisplayName));
            }

            var dropdown = new DropdownField(Loc.T("Start z"), choices, 0);
            dropdown.tooltip = Loc.T("Pusta pula albo kopia puli innej statuy (nagrody, ilości i wagi; bez bannerów i pul pór). Kopia jest niezależna od oryginału.");
            dropdown.RegisterValueChangedCallback(evt => sourceIndex = dropdown.index - 1);
            return dropdown;
        }

        private void SetIdFromName()
        {
            string slug = string.IsNullOrWhiteSpace(nameText) ? string.Empty : BannerBuilder.Slug(nameText);
            idText = slug;
            if (idField != null)
                idField.SetValueWithoutNotify(slug);
        }

        private void Create()
        {
            messageHost.Clear();

            string name = (nameText ?? string.Empty).Trim();
            if (name.Length == 0)
            {
                messageHost.Add(StudioUi.Callout(CalloutKind.Warning, Loc.T("Wpisz nazwę statuy.")));
                return;
            }

            string nameSlug = BannerBuilder.Slug(name);
            string wanted = idTouched && !string.IsNullOrWhiteSpace(idText) ? BannerBuilder.Slug(idText) : nameSlug;
            string id = StatueBuilder.UniqueId(wanted, StudioAssets.ExistingStatueIds());

            RewardPool source = sourceIndex >= 0 && sourceIndex < sources.Count ? sources[sourceIndex].BasePool : null;

            var pool = ScriptableObject.CreateInstance<RewardPool>();
            StatueBuilder.FillStatuePool(pool, Loc.F("Pula: {0}", name), source);
            StudioAssets.CreateAsset(pool, StudioAssets.PoolFolder(), "Pula_" + nameSlug);

            var statue = ScriptableObject.CreateInstance<StatueDefinition>();
            StatueBuilder.FillStatue(statue, new StatueSettings
            {
                Id = id,
                DisplayName = name,
                Portrait = portrait,
                Currency = currency,
                CostPerPull = costPerPull,
                MultiPullCount = multiPullCount,
                SourcePool = source
            }, pool);
            StudioAssets.CreateAsset(statue, StudioAssets.StatueFolder(), "Statua_" + nameSlug);
            AssetDatabase.SaveAssets();

            string poolText = source != null
                ? Loc.T("Pula jest kopią puli wybranej statuy.")
                : Loc.T("Pula jest pusta: dodaj dropy w zakładce Statua.");
            string message = Loc.F("Utworzono statuę „{0}” (ID: {1}). {2}", name, id, poolText);

            if (onCreated != null)
                onCreated(statue, message);
        }
    }
}
