using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace StatuaNagrod.EditorTools
{
    // Lista nagród z projektu do rozwijanych menu (wspólna dla edytorów dropów).
    internal sealed class StudioRewardChoices
    {
        private static string Placeholder
        {
            get { return Loc.T("(wybierz nagrodę)"); }
        }

        public List<RewardDefinition> Items { get; } = new List<RewardDefinition>();

        // Etykiety do DropdownField. Na pozycji 0 jest „(wybierz nagrodę)”, dalej nagrody w kolejności Items.
        public List<string> Labels { get; } = new List<string>();

        public void Reload()
        {
            Items.Clear();
            Labels.Clear();

            foreach (string guid in AssetDatabase.FindAssets("t:RewardDefinition"))
            {
                var reward = AssetDatabase.LoadAssetAtPath<RewardDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (reward != null)
                    Items.Add(reward);
            }

            Items.Sort((a, b) =>
            {
                int byName = string.Compare(a.DisplayName, b.DisplayName, StringComparison.OrdinalIgnoreCase);
                return byName != 0 ? byName : string.Compare(a.Id, b.Id, StringComparison.OrdinalIgnoreCase);
            });

            Labels.Add(Placeholder);
            var used = new HashSet<string>(StringComparer.Ordinal) { Placeholder };
            foreach (RewardDefinition reward in Items)
            {
                string id = string.IsNullOrWhiteSpace(reward.Id) ? Loc.T("brak ID") : reward.Id;
                string label = reward.DisplayName + "  ·  " + id;

                // DropdownField rozpoznaje pozycję po tekście, więc każda etykieta musi być inna.
                while (!used.Add(label))
                    label += " ";
                Labels.Add(label);
            }
        }

        // Numer pozycji w menu (0 = brak nagrody).
        public int MenuIndexOf(RewardDefinition reward)
        {
            if (reward == null)
                return 0;

            int index = Items.IndexOf(reward);
            return index >= 0 ? index + 1 : 0;
        }

        public RewardDefinition AtMenuIndex(int menuIndex)
        {
            return menuIndex > 0 && menuIndex <= Items.Count ? Items[menuIndex - 1] : null;
        }
    }

    // Edytor listy dropów (nagroda, ilość, siła 0-100, szansa), wspólny dla materiału i ręcznej kombinacji.
    // Pracuje na SerializedObject właściciela i ścieżce listy (np. „drops”), więc zmiany idą z cofaniem (Ctrl+Z).
    // Siła jest zapisana w setnych (50 = 0,50), a szansa = siła ÷ suma sił wszystkich dropów.
    internal sealed class StudioDropsEditor
    {
        // Które dropy mają rozwinięte „Szczegóły” (klucz: plik + ścieżka). Tylko na czas sesji edytora.
        private static readonly HashSet<string> OpenDrops = new HashSet<string>();

        private readonly SerializedObject owner;
        private readonly string dropsPath;
        private readonly string chanceTooltip;
        private readonly StudioRewardChoices choices;
        private readonly Action changed;
        private readonly List<SerializedObject> extra = new List<SerializedObject>();
        private readonly List<Label> chanceLabels = new List<Label>();
        private readonly List<VisualElement> strips = new List<VisualElement>();

        // Warunki „tylko w mieszance” i „tylko razem z” mają sens tylko w tabeli materiału (pole „drops”),
        // a nie w ręcznej kombinacji (ta już sama jest dokładnym zestawem).
        private readonly bool showMixRules;

        public StudioDropsEditor(SerializedObject owner, string dropsPath, string chanceTooltip,
            StudioRewardChoices choices, Action changed)
        {
            this.owner = owner;
            this.dropsPath = dropsPath;
            this.chanceTooltip = chanceTooltip;
            this.choices = choices;
            this.changed = changed;
            showMixRules = string.Equals(dropsPath, "drops", StringComparison.Ordinal);

            Root = StudioUi.Div();
            Rebuild();
        }

        public VisualElement Root { get; }

        public void Dispose()
        {
            foreach (SerializedObject item in extra)
                item.Dispose();
            extra.Clear();
        }

        // ---------------------------------------------------------------- budowa

        private void Rebuild()
        {
            Root.Clear();
            Dispose();
            chanceLabels.Clear();
            strips.Clear();

            SerializedProperty drops = owner.FindProperty(dropsPath);
            if (drops == null)
            {
                Root.Add(StudioUi.Text(Loc.T("Nie znaleziono listy dropów."), "sn-muted"));
                return;
            }

            if (drops.arraySize == 0)
                Root.Add(StudioUi.Text(Loc.T("Brak dropów. Dodaj pierwszy przyciskiem poniżej."), "sn-muted"));

            for (int i = 0; i < drops.arraySize; i++)
                Root.Add(BuildRow(i));

            VisualElement footer = StudioUi.Row("sn-gap-top");
            footer.Add(StudioUi.Btn(Loc.T("Dodaj drop"), AddDrop));
            footer.Add(StudioUi.Btn(Loc.T("Nowa nagroda"), AddNewRewardDrop,
                Loc.T("Tworzy nową nagrodę (plik w Project) z unikalnym ID i od razu dodaje ją jako drop.")));
            Root.Add(footer);

            UpdateChances();
        }

        private VisualElement BuildRow(int index)
        {
            SerializedProperty drop = owner.FindProperty(dropsPath).GetArrayElementAtIndex(index);
            var rewardNow = drop.FindPropertyRelative("reward").objectReferenceValue as RewardDefinition;
            int amountNow = drop.FindPropertyRelative("amount").intValue;
            int strengthNow = drop.FindPropertyRelative("strength").intValue;
            string key = KeyOf(drop);

            VisualElement root = StudioUi.Div("sn-entry");
            VisualElement line = StudioUi.Div("sn-entry-line");
            root.Add(line);

            VisualElement strip = StudioUi.Div("sn-entry-strip");
            StudioUi.SetRarityClass(strip, rewardNow != null ? rewardNow.Rarity : Rarity.Common);
            strips.Add(strip);
            line.Add(strip);

            VisualElement details = StudioUi.Div("sn-entry-details");

            var dropdown = new DropdownField();
            dropdown.AddToClassList("sn-col-name");
            dropdown.choices = choices.Labels;
            dropdown.SetValueWithoutNotify(choices.Labels[choices.MenuIndexOf(rewardNow)]);
            dropdown.RegisterValueChangedCallback(evt =>
            {
                RewardDefinition picked = choices.AtMenuIndex(dropdown.index);
                Edit(list => list.GetArrayElementAtIndex(index).FindPropertyRelative("reward").objectReferenceValue = picked);

                StudioUi.SetRarityClass(strips[index], picked != null ? picked.Rarity : Rarity.Common);
                if (details.style.display == DisplayStyle.Flex)
                    BuildDetails(details, index);
            });
            line.Add(dropdown);

            var amount = new IntegerField();
            amount.AddToClassList("sn-col-num");
            amount.tooltip = Loc.T("Ile sztuk nagrody wypada z tego dropu (min. 1).");
            amount.SetValueWithoutNotify(amountNow);
            amount.RegisterValueChangedCallback(evt =>
            {
                int clamped = Math.Max(1, evt.newValue);
                if (clamped != evt.newValue)
                    amount.SetValueWithoutNotify(clamped);

                Edit(list => list.GetArrayElementAtIndex(index).FindPropertyRelative("amount").intValue = clamped);
            });
            line.Add(amount);

            var slider = new Slider(0f, 100f) { showInputField = true };
            slider.AddToClassList("sn-col-slider");
            slider.tooltip = Loc.T("Siła dropu 0-100. Suwaki są niezależne: ruch jednego nie zmienia pozostałych.");
            slider.SetValueWithoutNotify(strengthNow / 100f);
            slider.RegisterValueChangedCallback(evt =>
            {
                int hundredths = GuaranteeWeightMath.ToWeight(evt.newValue);
                Edit(list => list.GetArrayElementAtIndex(index).FindPropertyRelative("strength").intValue = hundredths);
            });
            line.Add(slider);

            Label chance = StudioUi.Text("—", "sn-col-percent");
            chance.tooltip = chanceTooltip + Loc.T(": siła tego dropu ÷ suma sił wszystkich dropów (brak = suma sił 0).");
            chanceLabels.Add(chance);
            line.Add(chance);

            VisualElement actions = StudioUi.Div("sn-col-actions");
            actions.Add(StudioUi.Btn(Loc.T("Szczegóły"), () => ToggleDetails(details, index, key),
                Loc.T("Dane nagrody: ID, nazwa, ikona, rzadkość."), false, true));
            Button remove = StudioUi.Btn("×", () => RemoveDrop(index, key), Loc.T("Usuń drop (Ctrl+Z go przywróci)."), false, true);
            remove.AddToClassList("sn-button-danger");
            actions.Add(remove);
            line.Add(actions);

            details.style.display = DisplayStyle.None;
            root.Add(details);
            if (OpenDrops.Contains(key))
            {
                details.style.display = DisplayStyle.Flex;
                BuildDetails(details, index);
            }

            return root;
        }

        private void ToggleDetails(VisualElement details, int index, string key)
        {
            if (details.style.display == DisplayStyle.Flex)
            {
                OpenDrops.Remove(key);
                details.style.display = DisplayStyle.None;
                details.Clear();
                return;
            }

            OpenDrops.Add(key);
            details.style.display = DisplayStyle.Flex;
            BuildDetails(details, index);
        }

        private void BuildDetails(VisualElement details, int index)
        {
            details.Clear();

            SerializedProperty drops = owner.FindProperty(dropsPath);
            if (drops == null || index >= drops.arraySize)
                return;

            if (showMixRules)
                AddMixRuleFields(details, drops.GetArrayElementAtIndex(index));

            var reward = drops.GetArrayElementAtIndex(index).FindPropertyRelative("reward").objectReferenceValue as RewardDefinition;
            if (reward == null)
            {
                details.Add(StudioUi.Callout(CalloutKind.Warning,
                    Loc.T("Wybierz nagrodę z listy w wierszu (albo kliknij „Nowa nagroda”). Dopóki drop nie ma nagrody, losowanie z tego materiału jest zablokowane.")));
                return;
            }

            var rewardSerialized = new SerializedObject(reward);
            extra.Add(rewardSerialized);
            foreach (string name in new[] { "id", "displayName", "icon", "rarity" })
            {
                var field = new PropertyField(rewardSerialized.FindProperty(name));
                field.Bind(rewardSerialized);
                details.Add(field);
            }

            details.TrackSerializedObjectValue(rewardSerialized, changedReward =>
            {
                StudioUi.SetRarityClass(strips[index], reward.Rarity);
                if (changed != null)
                    changed();
            });
        }

        // Pola „Tylko w mieszance” i „Tylko razem z”: zapisują się przez SerializedObject materiału (działa Ctrl+Z).
        private void AddMixRuleFields(VisualElement details, SerializedProperty drop)
        {
            SerializedProperty mixOnly = drop.FindPropertyRelative("mixOnly");
            SerializedProperty onlyWith = drop.FindPropertyRelative("onlyWith");
            if (mixOnly == null || onlyWith == null)
                return;

            details.Add(StudioUi.Text(Loc.T("Kiedy ten drop wchodzi do puli"), "sn-muted"));

            var mixField = new PropertyField(mixOnly, Loc.T("Tylko w mieszance"));
            mixField.Bind(owner);
            details.Add(mixField);

            var withField = new PropertyField(onlyWith, Loc.T("Tylko razem z"));
            withField.Bind(owner);
            details.Add(withField);

            // Zmiana warunku zmienia pulę, więc właściciel widoku (podgląd puli, kontrola) ma się odświeżyć.
            // Śledzenie jest na polach, nie na „details”: jeden element może śledzić tylko jeden SerializedObject,
            // a „details” śledzi już obiekt nagrody.
            mixField.TrackPropertyValue(mixOnly, changedProperty =>
            {
                if (changed != null)
                    changed();
            });
            withField.TrackPropertyValue(onlyWith, changedProperty =>
            {
                if (changed != null)
                    changed();
            });
        }

        // ---------------------------------------------------------------- edycja

        private static string KeyOf(SerializedProperty drop)
        {
            return AssetDatabase.GetAssetPath(drop.serializedObject.targetObject) + "|" + drop.propertyPath;
        }

        // Jedna zmiana listy: odśwież dane, zmień, zapisz (z cofaniem), przelicz szanse i powiadom właściciela widoku.
        private void Edit(Action<SerializedProperty> change)
        {
            owner.Update();
            SerializedProperty drops = owner.FindProperty(dropsPath);
            if (drops == null)
                return;

            change(drops);
            owner.ApplyModifiedProperties();
            UpdateChances();

            if (changed != null)
                changed();
        }

        private void AddDrop()
        {
            Edit(list => AddElement(list, null));
            ScheduleRebuild();
        }

        private void AddNewRewardDrop()
        {
            RewardDefinition created = StatuaNagrodWindow.CreateNewReward(null);
            if (created == null)
                return;

            choices.Reload();
            Edit(list => AddElement(list, created));
            ScheduleRebuild();
        }

        private void RemoveDrop(int index, string key)
        {
            OpenDrops.Remove(key);
            Edit(list => list.DeleteArrayElementAtIndex(index));
            ScheduleRebuild();
        }

        // Nowy element Unity kopiuje z poprzedniego, więc ustawiamy każde pole wprost.
        private static void AddElement(SerializedProperty list, RewardDefinition reward)
        {
            int at = list.arraySize;
            list.InsertArrayElementAtIndex(at);
            SerializedProperty added = list.GetArrayElementAtIndex(at);
            added.FindPropertyRelative("reward").objectReferenceValue = reward;
            added.FindPropertyRelative("amount").intValue = 1;
            added.FindPropertyRelative("strength").intValue = 5000;

            // Nowy drop od razu rozwinięty, żeby było widać, gdzie wybrać nagrodę.
            OpenDrops.Add(KeyOf(added));
        }

        // Przebudowa po dodaniu albo usunięciu wiersza, odłożona do następnej klatki,
        // żeby nie niszczyć przycisku w trakcie jego własnego kliknięcia.
        private void ScheduleRebuild()
        {
            Root.schedule.Execute(Rebuild);
        }

        // ---------------------------------------------------------------- szanse

        private void UpdateChances()
        {
            SerializedProperty drops = owner.FindProperty(dropsPath);
            if (drops == null || drops.arraySize != chanceLabels.Count)
                return;

            long total = 0;
            for (int i = 0; i < drops.arraySize; i++)
            {
                int strength = drops.GetArrayElementAtIndex(i).FindPropertyRelative("strength").intValue;
                if (strength > 0)
                    total += strength;
            }

            for (int i = 0; i < drops.arraySize; i++)
            {
                int strength = drops.GetArrayElementAtIndex(i).FindPropertyRelative("strength").intValue;
                string text;
                if (total <= 0)
                    text = Loc.T("brak");
                else if (strength <= 0)
                    text = PoolChances.FormatPercent(0.0);
                else
                    text = PoolChances.FormatPercent(100.0 * strength / total);

                chanceLabels[i].text = text;
            }
        }
    }
}
