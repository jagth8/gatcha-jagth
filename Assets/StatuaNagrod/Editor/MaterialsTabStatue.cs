using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace StatuaNagrod.EditorTools
{
    // Druga połowa zakładki „Materiały”: ustawienia materiałów zaznaczonej statuy, podgląd puli dla kombinacji
    // i ręczne kombinacje. Pula w podglądzie jest liczona tym samym MaterialPoolBuilder co w grze.
    internal sealed partial class MaterialsTab
    {
        private SerializedObject statueSerialized;
        private readonly string[] previewIds = new string[StatueDefinition.MaxMaterialsLimit];

        private void DrawStatueSection(StatueDefinition statue)
        {
            if (statue == null)
            {
                DisposeStatueSerialized();
                EditorGUILayout.HelpBox(
                    "Zaznacz statuę (w Project albo w polu wyboru statuy na górze okna), żeby ustawić jej materiały.",
                    MessageType.Info);
                return;
            }

            if (statueSerialized == null || statueSerialized.targetObject != statue)
            {
                DisposeStatueSerialized();
                statueSerialized = new SerializedObject(statue);
            }

            // Przed rysowaniem, żeby cała klatka widziała ten sam stan listy.
            if (MaterialAutoSync.SyncStatue(statue, allMaterials))
                statueSerialized.Update();

            DrawAcceptedMaterials(statue);
            GUILayout.Space(8);
            DrawCombinationPreview(statue);
            GUILayout.Space(8);
            DrawManualCombinations();
        }

        // ---------------------------------------------------------------- materiały tej statuy

        private void DrawAcceptedMaterials(StatueDefinition statue)
        {
            SerializedObject so = statueSerialized;
            so.Update();

            EditorGUILayout.LabelField("Materiały tej statuy: " + statue.DisplayName, EditorStyles.boldLabel);

            // Stan sprzed ewentualnego kliknięcia: dopiero następna klatka pokaże zmianę, więc liczba kontrolek
            // w jednej klatce się nie zmienia.
            SerializedProperty autoAll = so.FindProperty("acceptAllMaterials");
            bool manual = !autoAll.boolValue;
            EditorGUI.BeginChangeCheck();
            bool typedAuto = EditorGUILayout.ToggleLeft(new GUIContent("Przyjmuj wszystkie materiały z projektu (automatycznie)",
                "Statua sama przyjmuje każdy materiał z projektu: nowy materiał pojawia się na liście bez dodawania. " +
                "Wyłącz, żeby wybierać materiały ręcznie."), autoAll.boolValue);
            if (EditorGUI.EndChangeCheck())
                autoAll.boolValue = typedAuto;

            SerializedProperty accepted = so.FindProperty("acceptedMaterials");
            if (accepted.arraySize == 0 && !manual)
            {
                EditorGUILayout.HelpBox(
                    "W projekcie nie ma jeszcze materiałów z ID. Utwórz je przyciskiem „Nowy materiał” wyżej, " +
                    "a statua przyjmie je sama.", MessageType.Info);
            }
            else if (accepted.arraySize == 0)
            {
                EditorGUILayout.HelpBox(
                    "Ta statua nie przyjmuje materiałów, więc okno gracza nie pokaże przycisku „Materiały”. " +
                    "Dodaj materiał przyciskiem poniżej.",
                    MessageType.Info);
            }

            EditorGUI.BeginDisabledGroup(!manual);
            int removeIndex = -1;
            for (int i = 0; i < accepted.arraySize; i++)
            {
                var material = accepted.GetArrayElementAtIndex(i).objectReferenceValue as MaterialDefinition;
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField(material != null
                        ? material.DisplayName + "   (ID: " + material.Id + ")"
                        : "(pusty slot)");
                    if (GUILayout.Button("Usuń", GUILayout.Width(70)))
                        removeIndex = i;
                }
            }

            if (removeIndex >= 0)
            {
                // Przy referencjach do obiektów pierwsze usunięcie tylko zeruje wskazanie, więc zerujemy sami.
                SerializedProperty element = accepted.GetArrayElementAtIndex(removeIndex);
                if (element.objectReferenceValue != null)
                    element.objectReferenceValue = null;
                accepted.DeleteArrayElementAtIndex(removeIndex);
            }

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

            using (new EditorGUI.DisabledScope(candidates.Count == 0))
            {
                string label = candidates.Count == 0 ? "Dodaj do statuy (brak innych materiałów w projekcie)" : "Dodaj do statuy…";
                if (GUILayout.Button(label))
                {
                    var menu = new GenericMenu();
                    foreach (MaterialDefinition candidate in candidates)
                    {
                        MaterialDefinition chosen = candidate;
                        string itemName = chosen.DisplayName;
                        if (!string.IsNullOrEmpty(chosen.MonsterName))
                            itemName += "  (" + chosen.MonsterName + ")";
                        menu.AddItem(new GUIContent(itemName), false, () => AddAcceptedMaterial(statue, chosen));
                    }
                    menu.ShowAsContext();
                }
            }

            using (new EditorGUI.DisabledScope(candidates.Count == 0))
            {
                if (GUILayout.Button(new GUIContent("Dodaj wszystkie materiały z projektu",
                        "Dodaje do statuy każdy materiał z projektu, którego jeszcze nie ma na liście.")))
                {
                    foreach (MaterialDefinition candidate in candidates)
                    {
                        int index = accepted.arraySize;
                        accepted.InsertArrayElementAtIndex(index);
                        accepted.GetArrayElementAtIndex(index).objectReferenceValue = candidate;
                    }
                }
            }

            EditorGUI.EndDisabledGroup();

            SerializedProperty max = so.FindProperty("maxMaterials");
            EditorGUI.BeginChangeCheck();
            int typedMax = EditorGUILayout.IntSlider(
                new GUIContent("Maks. rodzajów materiałów naraz", "Ile różnych materiałów gracz może włożyć do statuy jednocześnie (1–5)."),
                Mathf.Clamp(max.intValue, 1, StatueDefinition.MaxMaterialsLimit), 1, StatueDefinition.MaxMaterialsLimit);
            if (EditorGUI.EndChangeCheck())
                max.intValue = typedMax;

            SerializedProperty pieces = so.FindProperty("maxPieces");
            EditorGUI.BeginChangeCheck();
            int typedPieces = EditorGUILayout.IntField(
                new GUIContent("Maks. sztuk naraz", "Ile sztuk wszystkich materiałów razem gracz może włożyć naraz, np. 10 = 10 sztuk jednego albo po 5 z dwóch."),
                pieces.intValue);
            if (EditorGUI.EndChangeCheck())
                pieces.intValue = Mathf.Max(1, typedPieces);

            SerializedProperty draws = so.FindProperty("drawsPerMaterial");
            EditorGUI.BeginChangeCheck();
            int typedDraws = EditorGUILayout.IntField(
                new GUIContent("Losowań na sztukę", "Ile losowań statua wykona za każdą włożoną sztukę materiału. Losowanie z materiałów jest darmowe."),
                draws.intValue);
            if (EditorGUI.EndChangeCheck())
                draws.intValue = Mathf.Max(1, typedDraws);

            so.ApplyModifiedProperties();
        }

        private static void AddAcceptedMaterial(StatueDefinition statue, MaterialDefinition material)
        {
            using (var so = new SerializedObject(statue))
            {
                SerializedProperty list = so.FindProperty("acceptedMaterials");
                int index = list.arraySize;
                list.InsertArrayElementAtIndex(index);
                list.GetArrayElementAtIndex(index).objectReferenceValue = material;
                so.ApplyModifiedProperties();
            }
        }

        // ---------------------------------------------------------------- podgląd kombinacji

        private void DrawCombinationPreview(StatueDefinition statue)
        {
            EditorGUILayout.LabelField("Podgląd kombinacji", EditorStyles.boldLabel);

            var accepted = new List<MaterialDefinition>();
            foreach (MaterialDefinition material in statue.AcceptedMaterials)
            {
                if (material != null)
                    accepted.Add(material);
            }

            if (accepted.Count == 0)
            {
                EditorGUILayout.HelpBox("Dodaj do statuy co najmniej jeden materiał, żeby zobaczyć pulę kombinacji.",
                    MessageType.Info);
                return;
            }

            var options = new string[accepted.Count + 1];
            options[0] = "—";
            for (int k = 0; k < accepted.Count; k++)
                options[k + 1] = accepted[k].DisplayName;

            int slots = statue.MaxMaterials;
            var ids = new List<string>();
            for (int s = 0; s < slots; s++)
            {
                int current = 0;
                for (int k = 0; k < accepted.Count; k++)
                {
                    if (previewIds[s] != null && accepted[k].Id == previewIds[s])
                        current = k + 1;
                }

                int chosen = EditorGUILayout.Popup("Materiał " + (s + 1), current, options);
                previewIds[s] = chosen == 0 ? null : accepted[chosen - 1].Id;
                if (previewIds[s] != null)
                    ids.Add(previewIds[s]);
            }

            if (ids.Count == 0)
            {
                EditorGUILayout.HelpBox("Wybierz materiały w polach powyżej, a zobaczysz pulę, którą policzy statua.",
                    MessageType.None);
                return;
            }

            MaterialConfig config = MaterialConfigFactory.FromStatue(statue);
            MaterialPoolResult result = MaterialPoolBuilder.Build(config, ids);
            if (!result.Success)
            {
                EditorGUILayout.HelpBox(result.Message, MessageType.Error);
                return;
            }

            MaterialPool pool = result.Pool;
            if (pool.IsManual)
            {
                EditorGUILayout.HelpBox("Pula ustawiona ręcznie dla tej kombinacji (sekcja „Kombinacje ręczne” niżej).",
                    MessageType.Info);
            }

            for (int i = 0; i < pool.Entries.Count; i++)
            {
                PoolEntrySnapshot entry = pool.Entries[i];
                EditorGUILayout.LabelField(entry.RewardName + " ×" + entry.Amount,
                    PoolChances.FormatPercent(pool.Percentages[i]));
            }

            EditorGUILayout.LabelField("Losowań: " + (ids.Count * config.DrawsPerMaterial), EditorStyles.miniLabel);

            if (!pool.IsManual && GUILayout.Button("Ustaw ręcznie dla tej kombinacji"))
                CreateManualCombination(statue, accepted, ids, pool);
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
                        Debug.LogWarning("Statua Nagród: pominięto drop „" + entry.RewardName + "” w ręcznej kombinacji: " +
                                         "w projekcie nie ma nagrody o ID „" + entry.RewardId + "”.", statue);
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

        private void DrawManualCombinations()
        {
            SerializedObject so = statueSerialized;
            so.Update();

            EditorGUILayout.LabelField("Kombinacje ręczne", EditorStyles.boldLabel);

            SerializedProperty list = so.FindProperty("manualCombinations");
            if (list.arraySize == 0)
            {
                EditorGUILayout.HelpBox(
                    "Brak kombinacji ręcznych: każda kombinacja liczy się automatycznie ze średniej tabel materiałów. " +
                    "Użyj „Ustaw ręcznie dla tej kombinacji” w podglądzie, żeby nadpisać pulę dla jednego zestawu.",
                    MessageType.None);
                so.ApplyModifiedProperties();
                return;
            }

            int removeIndex = -1;
            for (int i = 0; i < list.arraySize; i++)
            {
                SerializedProperty element = list.GetArrayElementAtIndex(i);
                SerializedProperty materials = element.FindPropertyRelative("materials");

                var names = new List<string>();
                for (int k = 0; k < materials.arraySize; k++)
                {
                    var material = materials.GetArrayElementAtIndex(k).objectReferenceValue as MaterialDefinition;
                    names.Add(material != null ? material.DisplayName : "(pusty)");
                }

                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    EditorGUILayout.LabelField(names.Count > 0 ? string.Join(" + ", names) : "(kombinacja bez materiałów)",
                        EditorStyles.boldLabel);
                    DrawDrops(element.FindPropertyRelative("drops"), "Szansa w tej kombinacji");

                    if (GUILayout.Button("Usuń kombinację"))
                        removeIndex = i;
                }
            }

            if (removeIndex >= 0)
                list.DeleteArrayElementAtIndex(removeIndex);

            so.ApplyModifiedProperties();
        }

        private void DisposeStatueSerialized()
        {
            if (statueSerialized != null)
            {
                statueSerialized.Dispose();
                statueSerialized = null;
            }
        }
    }
}
