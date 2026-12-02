using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace StatuaNagrod.EditorTools
{
    // Druga połowa zakładki „Materiały”: ustawienia materiałów wybranej statuy, podgląd puli dla kombinacji
    // i ręczne kombinacje. Pula w podglądzie jest liczona tym samym MaterialPoolBuilder co w grze.
    internal sealed partial class StudioMaterialsTab
    {
        private readonly List<StudioDropsEditor> statueEditors = new List<StudioDropsEditor>();
        private readonly string[] previewIds = new string[StatueDefinition.MaxMaterialsLimit];
        private SerializedObject statueSerialized;
        private VisualElement previewSelectorsHost;
        private VisualElement previewResultHost;

        // Przebudowa tej części po dodaniu albo usunięciu materiału. Odłożona do następnej klatki,
        // żeby nie niszczyć przycisku w trakcie jego własnego kliknięcia.
        private void ScheduleStatue()
        {
            Root.schedule.Execute(RenderStatue);
        }

        private void RenderStatue()
        {
            if (statueHost == null)
                return;

            statueHost.Clear();
            DisposeStatue();
            previewSelectorsHost = null;
            previewResultHost = null;

            StatueDefinition statue = Ctx.Statue;
            if (statue == null)
            {
                statueHost.Add(StudioUi.Callout(CalloutKind.Info,
                    Loc.T("Wybierz statuę w nagłówku okna, żeby ustawić jej materiały.")));
                return;
            }

            // Statua z włączonym „przyjmuj wszystkie” dostaje nowe materiały sama.
            MaterialAutoSync.SyncStatue(statue, allMaterials);
            statueSerialized = new SerializedObject(statue);

            BuildAcceptedCard(statue);
            BuildPreviewCard(statue);
            BuildCombinationsCard();
        }

        private void DisposeStatue()
        {
            foreach (StudioDropsEditor editor in statueEditors)
                editor.Dispose();
            statueEditors.Clear();

            if (statueSerialized != null)
            {
                statueSerialized.Dispose();
                statueSerialized = null;
            }
        }

        // Jedna zmiana statuy: odśwież dane, zmień, zapisz (z cofaniem).
        private void EditStatue(Action<SerializedObject> change)
        {
            if (statueSerialized == null)
                return;

            statueSerialized.Update();
            change(statueSerialized);
            statueSerialized.ApplyModifiedProperties();
        }

        private static List<MaterialDefinition> AcceptedList(StatueDefinition statue)
        {
            var accepted = new List<MaterialDefinition>();
            foreach (MaterialDefinition material in statue.AcceptedMaterials)
            {
                if (material != null)
                    accepted.Add(material);
            }
            return accepted;
        }

        // ---------------------------------------------------------------- materiały tej statuy

        private void BuildAcceptedCard(StatueDefinition statue)
        {
            SerializedProperty accepted = statueSerialized.FindProperty("acceptedMaterials");
            bool auto = statueSerialized.FindProperty("acceptAllMaterials").boolValue;

            VisualElement body;
            statueHost.Add(StudioUi.Card(Loc.F("Materiały tej statuy: {0}", statue.DisplayName), out body));

            var autoToggle = new Toggle(Loc.T("Przyjmuj wszystkie materiały z projektu (automatycznie)")) { value = auto };
            autoToggle.tooltip = Loc.T("Statua sama przyjmuje każdy materiał z projektu: nowy materiał pojawia się na liście bez dodawania. Wyłącz, żeby wybierać materiały ręcznie.");
            autoToggle.RegisterValueChangedCallback(evt =>
            {
                EditStatue(so => so.FindProperty("acceptAllMaterials").boolValue = evt.newValue);
                if (evt.newValue)
                    MaterialAutoSync.SyncStatue(Ctx.Statue, allMaterials);
                ScheduleStatue();
            });
            body.Add(autoToggle);

            if (accepted.arraySize == 0 && auto)
            {
                body.Add(StudioUi.Callout(CalloutKind.Info,
                    Loc.T("W projekcie nie ma jeszcze materiałów z ID. Utwórz je przyciskiem „Nowy materiał” wyżej, a statua przyjmie je sama.")));
            }
            else if (accepted.arraySize == 0)
            {
                body.Add(StudioUi.Callout(CalloutKind.Info,
                    Loc.T("Ta statua nie przyjmuje materiałów, więc okno gracza nie pokaże przycisku „Materiały”. Dodaj materiał poniżej.")));
            }

            VisualElement list = StudioUi.Div("sn-gap-top");
            list.SetEnabled(!auto);
            for (int i = 0; i < accepted.arraySize; i++)
            {
                var material = accepted.GetArrayElementAtIndex(i).objectReferenceValue as MaterialDefinition;
                int index = i;

                VisualElement line = StudioUi.Row("sn-usage-row");
                line.Add(StudioUi.Text(material != null
                    ? Loc.F("{0}   (ID: {1})", material.DisplayName, material.Id)
                    : Loc.T("(pusty slot)"), "sn-grow"));
                line.Add(StudioUi.Btn(Loc.T("Usuń"), () => RemoveAccepted(index), Loc.T("Usuwa materiał z tej statuy."), false, true));
                list.Add(line);
            }
            body.Add(list);

            if (!auto)
                BuildAddAccepted(body, accepted);

            BuildSettings(body);
        }

        private void BuildAddAccepted(VisualElement body, SerializedProperty accepted)
        {
            var candidates = new List<MaterialDefinition>();
            foreach (MaterialDefinition material in MaterialSearch.Filter(allMaterials, string.Empty))
            {
                bool already = false;
                for (int i = 0; i < accepted.arraySize; i++)
                {
                    if (accepted.GetArrayElementAtIndex(i).objectReferenceValue == material)
                    {
                        already = true;
                        break;
                    }
                }

                if (!already)
                    candidates.Add(material);
            }

            if (candidates.Count == 0)
            {
                body.Add(StudioUi.Text(Loc.T("Wszystkie materiały z projektu są już na liście."), "sn-muted", "sn-gap-top"));
                return;
            }

            string placeholder = Loc.T("(wybierz materiał)");
            var labels = new List<string> { placeholder };
            var used = new HashSet<string>(StringComparer.Ordinal) { placeholder };
            foreach (MaterialDefinition candidate in candidates)
            {
                string label = candidate.DisplayName;
                if (!string.IsNullOrEmpty(candidate.MonsterName))
                    label += "  (" + candidate.MonsterName + ")";
                while (!used.Add(label))
                    label += " ";
                labels.Add(label);
            }

            var addDropdown = new DropdownField(Loc.T("Dodaj do statuy"), labels, 0);
            addDropdown.AddToClassList("sn-gap-top");
            addDropdown.RegisterValueChangedCallback(evt =>
            {
                int chosen = addDropdown.index;
                if (chosen > 0 && chosen <= candidates.Count)
                    AddAccepted(new List<MaterialDefinition> { candidates[chosen - 1] });
            });
            body.Add(addDropdown);

            body.Add(StudioUi.Btn(Loc.T("Dodaj wszystkie materiały z projektu"), () => AddAccepted(candidates),
                Loc.T("Dodaje do statuy każdy materiał z projektu, którego jeszcze nie ma na liście.")));
        }

        private void AddAccepted(List<MaterialDefinition> materials)
        {
            EditStatue(so =>
            {
                SerializedProperty list = so.FindProperty("acceptedMaterials");
                foreach (MaterialDefinition material in materials)
                {
                    int index = list.arraySize;
                    list.InsertArrayElementAtIndex(index);
                    list.GetArrayElementAtIndex(index).objectReferenceValue = material;
                }
            });
            ScheduleStatue();
        }

        private void RemoveAccepted(int index)
        {
            EditStatue(so =>
            {
                SerializedProperty list = so.FindProperty("acceptedMaterials");
                if (index < 0 || index >= list.arraySize)
                    return;

                // Przy referencjach do obiektów pierwsze usunięcie tylko zeruje wskazanie, więc zerujemy sami.
                SerializedProperty element = list.GetArrayElementAtIndex(index);
                if (element.objectReferenceValue != null)
                    element.objectReferenceValue = null;
                list.DeleteArrayElementAtIndex(index);
            });
            ScheduleStatue();
        }

        // Limity wkładania materiałów do statuy.
        private void BuildSettings(VisualElement body)
        {
            var maxKinds = new SliderInt(Loc.T("Maks. rodzajów materiałów naraz"), 1, StatueDefinition.MaxMaterialsLimit) { showInputField = true };
            maxKinds.AddToClassList("sn-gap-top");
            maxKinds.tooltip = Loc.T("Ile różnych materiałów gracz może włożyć do statuy jednocześnie (1-5).");
            maxKinds.SetValueWithoutNotify(Mathf.Clamp(statueSerialized.FindProperty("maxMaterials").intValue,
                1, StatueDefinition.MaxMaterialsLimit));
            maxKinds.RegisterValueChangedCallback(evt =>
            {
                EditStatue(so => so.FindProperty("maxMaterials").intValue = evt.newValue);
                BuildPreviewSelectors();
                RenderPreviewResult();
            });
            body.Add(maxKinds);

            body.Add(NumberSetting("maxPieces", Loc.T("Maks. sztuk naraz"),
                Loc.T("Ile sztuk wszystkich materiałów razem gracz może włożyć naraz, np. 10 = 10 sztuk jednego albo po 5 z dwóch.")));
            body.Add(NumberSetting("drawsPerMaterial", Loc.T("Losowań na sztukę"),
                Loc.T("Ile losowań statua wykona za każdą włożoną sztukę materiału. Losowanie z materiałów jest darmowe.")));
        }

        private IntegerField NumberSetting(string propertyName, string label, string tooltip)
        {
            var field = new IntegerField(label);
            field.tooltip = tooltip;
            field.SetValueWithoutNotify(statueSerialized.FindProperty(propertyName).intValue);
            field.RegisterValueChangedCallback(evt =>
            {
                int clamped = Math.Max(1, evt.newValue);
                if (clamped != evt.newValue)
                    field.SetValueWithoutNotify(clamped);

                EditStatue(so => so.FindProperty(propertyName).intValue = clamped);
                RenderPreviewResult();
            });
            return field;
        }

        // ---------------------------------------------------------------- podgląd kombinacji

        private void BuildPreviewCard(StatueDefinition statue)
        {
            VisualElement body;
            statueHost.Add(StudioUi.Card(Loc.T("Podgląd kombinacji"), out body));

            if (AcceptedList(statue).Count == 0)
            {
                body.Add(StudioUi.Callout(CalloutKind.Info,
                    Loc.T("Dodaj do statuy co najmniej jeden materiał, żeby zobaczyć pulę kombinacji.")));
                return;
            }

            body.Add(StudioUi.Wrapped(
                Loc.T("Wybierz materiały, a zobaczysz pulę, którą policzy statua (te same obliczenia co w grze)."), "sn-muted", "sn-mini"));

            previewSelectorsHost = StudioUi.Div("sn-gap-top");
            body.Add(previewSelectorsHost);
            previewResultHost = StudioUi.Div("sn-gap-top");
            body.Add(previewResultHost);

            BuildPreviewSelectors();
            RenderPreviewResult();
        }

        private void BuildPreviewSelectors()
        {
            if (previewSelectorsHost == null)
                return;

            previewSelectorsHost.Clear();

            StatueDefinition statue = Ctx.Statue;
            if (statue == null)
                return;

            List<MaterialDefinition> accepted = AcceptedList(statue);

            const string none = "—";
            var options = new List<string> { none };
            var used = new HashSet<string>(StringComparer.Ordinal) { none };
            foreach (MaterialDefinition material in accepted)
            {
                string label = material.DisplayName;
                while (!used.Add(label))
                    label += " ";
                options.Add(label);
            }

            int slots = statue.MaxMaterials;
            for (int s = 0; s < previewIds.Length; s++)
            {
                if (s >= slots)
                    previewIds[s] = null;
            }

            for (int s = 0; s < slots; s++)
            {
                int current = 0;
                for (int k = 0; k < accepted.Count; k++)
                {
                    if (previewIds[s] != null && accepted[k].Id == previewIds[s])
                        current = k + 1;
                }

                // Materiał wybrany przy innej statuie, której ta nie przyjmuje, nie może zostać w podglądzie.
                if (current == 0)
                    previewIds[s] = null;

                int slot = s;
                var dropdown = new DropdownField(Loc.F("Materiał {0}", s + 1), options, current);
                dropdown.RegisterValueChangedCallback(evt =>
                {
                    int chosen = dropdown.index;
                    previewIds[slot] = chosen <= 0 || chosen > accepted.Count ? null : accepted[chosen - 1].Id;
                    RenderPreviewResult();
                });
                previewSelectorsHost.Add(dropdown);
            }
        }

        private void RenderPreviewResult()
        {
            if (previewResultHost == null)
                return;

            previewResultHost.Clear();

            StatueDefinition statue = Ctx.Statue;
            if (statue == null)
                return;

            var ids = new List<string>();
            for (int s = 0; s < statue.MaxMaterials; s++)
            {
                if (previewIds[s] != null)
                    ids.Add(previewIds[s]);
            }

            if (ids.Count == 0)
            {
                previewResultHost.Add(StudioUi.Text(Loc.T("Wybierz materiały w polach powyżej, a zobaczysz pulę kombinacji."), "sn-muted"));
                return;
            }

            MaterialConfig config = MaterialConfigFactory.FromStatue(statue);
            MaterialPoolResult result = MaterialPoolBuilder.Build(config, ids);
            if (!result.Success)
            {
                previewResultHost.Add(StudioUi.Callout(CalloutKind.Error, result.Message));
                return;
            }

            MaterialPool pool = result.Pool;
            if (pool.IsManual)
            {
                previewResultHost.Add(StudioUi.Callout(CalloutKind.Info,
                    Loc.T("Pula ustawiona ręcznie dla tej kombinacji (sekcja „Kombinacje ręczne” niżej).")));
            }

            for (int i = 0; i < pool.Entries.Count; i++)
            {
                PoolEntrySnapshot entry = pool.Entries[i];

                VisualElement line = StudioUi.Row("sn-chart-row");
                line.Add(StudioUi.Text(entry.RewardName + " ×" + entry.Amount, "sn-chart-name"));

                VisualElement fill;
                Label label;
                VisualElement bar = StudioUi.PercentBar(out fill, out label);
                bar.AddToClassList("sn-grow");
                StudioUi.SetRarityClass(fill, entry.Rarity);
                StudioUi.SetFill(fill, pool.Percentages[i]);
                label.text = PoolChances.FormatPercent(pool.Percentages[i]);
                line.Add(bar);
                previewResultHost.Add(line);
            }

            previewResultHost.Add(StudioUi.Text(
                Loc.F("Losowań przy jednej sztuce każdego wybranego materiału: {0}", ids.Count * config.DrawsPerMaterial),
                "sn-muted", "sn-mini"));

            if (!pool.IsManual)
            {
                VisualElement footer = StudioUi.Row("sn-gap-top");
                footer.Add(StudioUi.Btn(Loc.T("Ustaw ręcznie dla tej kombinacji"), () => CreateManualFromPreview(ids, pool),
                    Loc.T("Zamienia tę pulę na ręczną kombinację, którą potem możesz dowolnie poprawiać.")));
                previewResultHost.Add(footer);
            }
        }

        private void CreateManualFromPreview(List<string> ids, MaterialPool pool)
        {
            StatueDefinition statue = Ctx.Statue;
            if (statue == null)
                return;

            CreateManualCombination(statue, AcceptedList(statue), ids, pool);
            ScheduleStatue();
        }

        // Zamienia bieżącą pulę z podglądu na ręczną kombinację, którą potem można dowolnie poprawiać.
        private static void CreateManualCombination(StatueDefinition statue, List<MaterialDefinition> accepted,
            List<string> ids, MaterialPool pool)
        {
            var rewardsById = new Dictionary<string, RewardDefinition>();
            foreach (string guid in AssetDatabase.FindAssets("t:RewardDefinition"))
            {
                var reward = AssetDatabase.LoadAssetAtPath<RewardDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (reward != null && !string.IsNullOrEmpty(reward.Id) && !rewardsById.ContainsKey(reward.Id))
                    rewardsById.Add(reward.Id, reward);
            }

            using (var so = new SerializedObject(statue))
            {
                SerializedProperty list = so.FindProperty("manualCombinations");
                int index = list.arraySize;
                list.InsertArrayElementAtIndex(index);

                // Nowy element jest kopią poprzedniego, więc ustawiamy wszystko jawnie.
                SerializedProperty element = list.GetArrayElementAtIndex(index);

                SerializedProperty materials = element.FindPropertyRelative("materials");
                materials.arraySize = ids.Count;
                for (int k = 0; k < ids.Count; k++)
                {
                    MaterialDefinition found = null;
                    foreach (MaterialDefinition candidate in accepted)
                    {
                        if (candidate.Id == ids[k])
                        {
                            found = candidate;
                            break;
                        }
                    }
                    materials.GetArrayElementAtIndex(k).objectReferenceValue = found;
                }

                SerializedProperty drops = element.FindPropertyRelative("drops");
                drops.arraySize = 0;
                for (int i = 0; i < pool.Entries.Count; i++)
                {
                    PoolEntrySnapshot entry = pool.Entries[i];
                    RewardDefinition reward;
                    if (!rewardsById.TryGetValue(entry.RewardId, out reward))
                    {
                        Debug.LogWarning(Loc.F("Statua Nagród: pominięto drop „{0}” w ręcznej kombinacji: w projekcie nie ma nagrody o ID „{1}”.", entry.RewardName, entry.RewardId), statue);
                        continue;
                    }

                    int strength = GuaranteeWeightMath.ToWeight(pool.Percentages[i]);
                    if (strength == 0 && pool.Percentages[i] > 0.0)
                        strength = 1;

                    int dropIndex = drops.arraySize;
                    drops.InsertArrayElementAtIndex(dropIndex);
                    SerializedProperty drop = drops.GetArrayElementAtIndex(dropIndex);
                    drop.FindPropertyRelative("reward").objectReferenceValue = reward;
                    drop.FindPropertyRelative("amount").intValue = entry.Amount;
                    drop.FindPropertyRelative("strength").intValue = strength;
                }

                so.ApplyModifiedProperties();
            }
        }

        // ---------------------------------------------------------------- kombinacje ręczne

        private void BuildCombinationsCard()
        {
            VisualElement body;
            statueHost.Add(StudioUi.Card(Loc.T("Kombinacje ręczne"), out body));

            SerializedProperty list = statueSerialized.FindProperty("manualCombinations");
            if (list.arraySize == 0)
            {
                body.Add(StudioUi.Wrapped(
                    Loc.T("Brak kombinacji ręcznych: każda kombinacja liczy się automatycznie z tabel materiałów (według liczby sztuk). Użyj „Ustaw ręcznie dla tej kombinacji” w podglądzie, żeby nadpisać pulę dla jednego zestawu."), "sn-muted"));
                return;
            }

            for (int i = 0; i < list.arraySize; i++)
            {
                SerializedProperty materials = list.GetArrayElementAtIndex(i).FindPropertyRelative("materials");
                var names = new List<string>();
                for (int k = 0; k < materials.arraySize; k++)
                {
                    var material = materials.GetArrayElementAtIndex(k).objectReferenceValue as MaterialDefinition;
                    names.Add(material != null ? material.DisplayName : Loc.T("(pusty)"));
                }

                int index = i;
                VisualElement box = StudioUi.Div("sn-subcard");
                box.Add(StudioUi.Text(names.Count > 0 ? string.Join(" + ", names) : Loc.T("(kombinacja bez materiałów)"), "sn-bold"));

                var editor = new StudioDropsEditor(statueSerialized, "manualCombinations.Array.data[" + i + "].drops",
                    Loc.T("Szansa w tej kombinacji"), choices, RenderPreviewResult);
                statueEditors.Add(editor);
                box.Add(editor.Root);

                VisualElement footer = StudioUi.Row("sn-gap-top");
                footer.Add(StudioUi.Btn(Loc.T("Usuń kombinację"), () => RemoveCombination(index), Loc.T("Usuwa tę kombinację (Ctrl+Z ją przywróci).")));
                box.Add(footer);
                body.Add(box);
            }
        }

        private void RemoveCombination(int index)
        {
            EditStatue(so =>
            {
                SerializedProperty list = so.FindProperty("manualCombinations");
                if (index >= 0 && index < list.arraySize)
                    list.DeleteArrayElementAtIndex(index);
            });
            ScheduleStatue();
        }
    }
}
