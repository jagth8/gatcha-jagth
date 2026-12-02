using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace StatuaNagrod.EditorTools
{
    // Zakładka „Materiały” w oknie edytora: lista materiałów z potworów, ich dropy z niezależnymi suwakami,
    // a niżej ustawienia materiałów zaznaczonej statuy (patrz MaterialsTabStatue.cs).
    //
    // Wszystkie zmiany idą przez SerializedObject, więc Ctrl+Z je cofa (także usunięcie dropu).
    internal sealed partial class MaterialsTab
    {
        private const string FallbackMaterialsFolder = "Assets/_Game/Data/StatuaNagrod/Materials";

        private readonly List<MaterialDefinition> allMaterials = new List<MaterialDefinition>();
        private bool materialsDirty = true;
        private string search = string.Empty;
        private MaterialDefinition selectedMaterial;
        private SerializedObject materialSerialized;

        private Vector2 scroll;
        private Vector2 listScroll;

        private GUIStyle rowStyle;
        private GUIStyle wrapMini;

        public void Draw(StatueDefinition statue)
        {
            EnsureStyles();
            if (materialsDirty)
                ReloadMaterials();

            using (var view = new EditorGUILayout.ScrollViewScope(scroll))
            {
                scroll = view.scrollPosition;

                DrawProjectMaterials();
                GUILayout.Space(8);
                DrawSelectedMaterial();
                GUILayout.Space(12);
                DrawStatueSection(statue);
            }
        }

        public void OnUndoRedo()
        {
            materialsDirty = true;
        }

        public void OnProjectChange()
        {
            materialsDirty = true;
            rewardChoicesDirty = true;
        }

        public void Dispose()
        {
            DisposeMaterialSerialized();
            DisposeStatueSerialized();
        }

        private void EnsureStyles()
        {
            if (rowStyle != null)
                return;

            rowStyle = new GUIStyle(GUI.skin.button) { alignment = TextAnchor.MiddleLeft };
            wrapMini = new GUIStyle(EditorStyles.miniLabel) { wordWrap = true };
        }

        private void ReloadMaterials()
        {
            materialsDirty = false;
            allMaterials.Clear();
            foreach (string guid in AssetDatabase.FindAssets("t:MaterialDefinition"))
            {
                var material = AssetDatabase.LoadAssetAtPath<MaterialDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (material != null)
                    allMaterials.Add(material);
            }
        }

        // ---------------------------------------------------------------- materiały w projekcie

        private void DrawProjectMaterials()
        {
            EditorGUILayout.LabelField("Materiały w projekcie", EditorStyles.boldLabel);

            search = EditorGUILayout.TextField(
                new GUIContent("Szukaj (fragment nazwy materiału lub potwora)",
                    "Wpisz kawałek nazwy materiału, nazwy potwora albo ID. Lista zawęża się od razu."),
                search ?? string.Empty);

            List<MaterialDefinition> shown = MaterialSearch.Filter(allMaterials, search);

            if (allMaterials.Count == 0)
            {
                EditorGUILayout.HelpBox(
                    "W projekcie nie ma jeszcze żadnego materiału. Kliknij „Nowy materiał” albo utwórz go w Project: " +
                    "prawy klik → Create → Statua Nagród → Materiał.",
                    MessageType.Info);
            }
            else if (shown.Count == 0)
            {
                EditorGUILayout.HelpBox("Żaden materiał nie pasuje do „" + search + "”.", MessageType.None);
            }
            else
            {
                float height = Mathf.Min(shown.Count * 22f + 6f, 170f);
                using (var list = new EditorGUILayout.ScrollViewScope(listScroll, GUILayout.Height(height)))
                {
                    listScroll = list.scrollPosition;

                    foreach (MaterialDefinition material in shown)
                    {
                        bool isSelected = material == selectedMaterial;
                        string label = material.DisplayName;
                        if (!string.IsNullOrEmpty(material.MonsterName))
                            label += "     Potwór: " + material.MonsterName;

                        Color oldColor = GUI.backgroundColor;
                        if (isSelected)
                            GUI.backgroundColor = new Color(0.55f, 0.8f, 1f);

                        bool clicked = GUILayout.Button(label, rowStyle);
                        GUI.backgroundColor = oldColor;

                        if (clicked)
                            selectedMaterial = material;
                    }
                }
            }

            if (GUILayout.Button("Nowy materiał", GUILayout.Height(24)))
                selectedMaterial = CreateNewMaterial();
        }

        // Tworzy plik materiału obok istniejących materiałów (albo w folderze domyślnym) z unikalnym ID.
        // ID „material_nowy_N” jest tymczasowe: zmień je na własne, zanim gra zacznie zapisywać postęp.
        private MaterialDefinition CreateNewMaterial()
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
            foreach (string guid in AssetDatabase.FindAssets("t:MaterialDefinition"))
            {
                var other = AssetDatabase.LoadAssetAtPath<MaterialDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (other != null && !string.IsNullOrEmpty(other.Id))
                    usedIds.Add(other.Id);
            }

            int number = 1;
            while (usedIds.Contains("material_nowy_" + number))
                number++;

            string path = AssetDatabase.GenerateUniqueAssetPath(folder + "/Material_Nowy_" + number + ".asset");

            var instance = ScriptableObject.CreateInstance<MaterialDefinition>();
            var serialized = new SerializedObject(instance);
            serialized.FindProperty("id").stringValue = "material_nowy_" + number;
            serialized.FindProperty("displayName").stringValue = "Nowy materiał " + number;
            serialized.FindProperty("monsterName").stringValue = string.Empty;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            AssetDatabase.CreateAsset(instance, path);
            Undo.RegisterCreatedObjectUndo(instance, "Nowy materiał");
            Debug.Log("Statua Nagród: utworzono materiał " + path + " (ID: material_nowy_" + number +
                      "). Zmień ID, nazwę i potwora w sekcji „Wybrany materiał”.", instance);

            materialsDirty = true;
            return instance;
        }

        // ---------------------------------------------------------------- wybrany materiał

        private void DrawSelectedMaterial()
        {
            EditorGUILayout.LabelField("Wybrany materiał", EditorStyles.boldLabel);

            if (selectedMaterial == null)
            {
                DisposeMaterialSerialized();
                EditorGUILayout.HelpBox("Kliknij materiał na liście albo utwórz nowy.", MessageType.Info);
                return;
            }

            if (materialSerialized == null || materialSerialized.targetObject != selectedMaterial)
            {
                DisposeMaterialSerialized();
                materialSerialized = new SerializedObject(selectedMaterial);
            }

            SerializedObject so = materialSerialized;
            so.Update();

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.PropertyField(so.FindProperty("id"), new GUIContent("ID",
                    "Stałe ID zapisu gry, np. material_luska_smoka. Po starcie gry go nie zmieniaj."));
                EditorGUILayout.PropertyField(so.FindProperty("displayName"), new GUIContent("Nazwa",
                    "Nazwa pokazywana graczowi."));
                EditorGUILayout.PropertyField(so.FindProperty("monsterName"), new GUIContent("Potwór",
                    "Z którego potwora wypada materiał (służy do wyszukiwania)."));
                EditorGUILayout.PropertyField(so.FindProperty("icon"), new GUIContent("Ikona",
                    "Okno gracza jeszcze jej nie rysuje."));
            }

            GUILayout.Space(4);
            EditorGUILayout.LabelField("Dropy tego materiału", EditorStyles.boldLabel);
            EditorGUILayout.LabelField(
                "Każdy drop ma własny suwak 0–100. Suwaki są niezależne: ruch jednego nie zmienia pozostałych. " +
                "Szansa w materiale to siła dropu podzielona przez sumę sił wszystkich dropów.", wrapMini);

            DrawDrops(so.FindProperty("drops"), "Szansa w tym materiale");

            so.ApplyModifiedProperties();
        }

        private void DisposeMaterialSerialized()
        {
            if (materialSerialized != null)
            {
                materialSerialized.Dispose();
                materialSerialized = null;
            }
        }

        // ---------------------------------------------------------------- wybór nagrody z listy

        // Lista nagród z projektu do rozwijanego menu w wierszu dropu. Odświeża się po zmianie w projekcie.
        private static readonly List<RewardDefinition> rewardChoices = new List<RewardDefinition>();
        private static string[] rewardChoiceLabels = { "(wybierz nagrodę)" };
        private static bool rewardChoicesDirty = true;

        private static void ReloadRewardChoices()
        {
            rewardChoicesDirty = false;
            rewardChoices.Clear();
            foreach (string guid in AssetDatabase.FindAssets("t:RewardDefinition"))
            {
                var found = AssetDatabase.LoadAssetAtPath<RewardDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (found != null)
                    rewardChoices.Add(found);
            }

            rewardChoices.Sort((a, b) => string.Compare(a.DisplayName, b.DisplayName, StringComparison.OrdinalIgnoreCase));

            rewardChoiceLabels = new string[rewardChoices.Count + 1];
            rewardChoiceLabels[0] = "(wybierz nagrodę)";
            for (int i = 0; i < rewardChoices.Count; i++)
            {
                RewardDefinition choice = rewardChoices[i];
                string label = string.IsNullOrEmpty(choice.Id)
                    ? choice.DisplayName
                    : choice.DisplayName + "  [" + choice.Id + "]";
                // „/” w menu rozwijanym oznacza podmenu, więc go zamieniamy.
                rewardChoiceLabels[i + 1] = label.Replace('/', '-');
            }
        }

        // ---------------------------------------------------------------- dropy (wspólne dla materiału i kombinacji)

        // Które dropy mają rozwinięte „Szczegóły” (klucz: plik + ścieżka dropu). Stan tylko na czas sesji edytora.
        private static readonly HashSet<string> expandedDrops = new HashSet<string>();

        private static string DropKey(SerializedProperty drop)
        {
            return AssetDatabase.GetAssetPath(drop.serializedObject.targetObject) + "|" + drop.propertyPath;
        }

        // Rysuje dropy jako zwarte wiersze, jak wpisy puli: lista nagród, ×ilość, suwak 0–100 (niezależny), szansa,
        // „Szczegóły” (kółko Unity, „Nowa nagroda”, edycja nagrody) i „×”. Zapis idzie do SerializedProperty,
        // a wołający odpowiada za Update() i ApplyModifiedProperties().
        internal static void DrawDrops(SerializedProperty drops, string chanceLabel)
        {
            if (rewardChoicesDirty)
                ReloadRewardChoices();

            long total = 0;
            for (int i = 0; i < drops.arraySize; i++)
            {
                int strength = drops.GetArrayElementAtIndex(i).FindPropertyRelative("strength").intValue;
                if (strength > 0)
                    total += strength;
            }

            int removeIndex = -1;
            for (int i = 0; i < drops.arraySize; i++)
            {
                SerializedProperty drop = drops.GetArrayElementAtIndex(i);
                SerializedProperty reward = drop.FindPropertyRelative("reward");
                SerializedProperty amount = drop.FindPropertyRelative("amount");
                SerializedProperty strength = drop.FindPropertyRelative("strength");

                var rewardObject = reward.objectReferenceValue as RewardDefinition;
                string key = DropKey(drop);
                bool open = expandedDrops.Contains(key);

                using (new EditorGUILayout.HorizontalScope())
                {
                    Color oldColor = GUI.backgroundColor;
                    if (rewardObject == null)
                        GUI.backgroundColor = new Color(1f, 0.75f, 0.3f);

                    EditorGUI.BeginChangeCheck();
                    int picked = EditorGUILayout.Popup(rewardChoices.IndexOf(rewardObject) + 1, rewardChoiceLabels,
                        GUILayout.MinWidth(150));
                    if (EditorGUI.EndChangeCheck())
                        reward.objectReferenceValue = picked <= 0 ? null : rewardChoices[picked - 1];
                    GUI.backgroundColor = oldColor;

                    GUILayout.Label(new GUIContent("×", "Ile sztuk nagrody wypada z tego dropu (min. 1)."), GUILayout.Width(12));
                    EditorGUI.BeginChangeCheck();
                    int typedAmount = EditorGUILayout.IntField(amount.intValue, GUILayout.Width(40));
                    if (EditorGUI.EndChangeCheck())
                        amount.intValue = Mathf.Max(1, typedAmount);

                    EditorGUI.BeginChangeCheck();
                    float typed = EditorGUILayout.Slider(strength.intValue / 100f, 0f, 100f, GUILayout.MinWidth(170));
                    if (EditorGUI.EndChangeCheck())
                        strength.intValue = GuaranteeWeightMath.ToWeight(typed);

                    string chance = total > 0 && strength.intValue > 0
                        ? PoolChances.FormatPercent(100.0 * strength.intValue / total)
                        : (total > 0 ? PoolChances.FormatPercent(0.0) : "brak");
                    GUILayout.Label(new GUIContent(chance,
                        chanceLabel + ": siła tego dropu ÷ suma sił wszystkich dropów (brak = suma sił 0)."),
                        GUILayout.Width(72));

                    bool newOpen = GUILayout.Toggle(open, "Szczegóły", EditorStyles.miniButton, GUILayout.Width(66));
                    if (newOpen != open)
                    {
                        if (newOpen)
                            expandedDrops.Add(key);
                        else
                            expandedDrops.Remove(key);
                    }

                    if (GUILayout.Button(new GUIContent("×", "Usuń drop (Ctrl+Z cofa)"), EditorStyles.miniButton,
                            GUILayout.Width(24)))
                        removeIndex = i;
                }

                // Używamy stanu sprzed kliknięcia: dopiero następne odświeżenie okna pokaże lub schowa szczegóły.
                if (open)
                {
                    using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                    {
                        EditorGUILayout.PropertyField(reward, new GUIContent("Nagroda",
                            "Kółko po prawej otwiera okienko Unity. Możesz też przeciągnąć nagrodę z Project. " +
                            "Zwykle wystarczy lista w wierszu."));

                        using (new EditorGUILayout.HorizontalScope())
                        {
                            GUILayout.FlexibleSpace();
                            var newRewardTip = new GUIContent("Nowa nagroda",
                                "Tworzy nową nagrodę (plik w Project) z unikalnym ID i od razu wstawia ją do tego dropu.");
                            if (GUILayout.Button(newRewardTip, GUILayout.Width(110)))
                            {
                                RewardDefinition created = StatuaNagrodWindow.CreateNewReward(null);
                                if (created != null)
                                {
                                    reward.objectReferenceValue = created;
                                    rewardChoicesDirty = true;
                                }
                            }
                        }

                        if (rewardObject == null)
                        {
                            EditorGUILayout.HelpBox("Wybierz nagrodę z listy w wierszu (albo kliknij „Nowa nagroda”). " +
                                "Dopóki drop nie ma nagrody, losowanie z tego materiału jest zablokowane.", MessageType.Warning);
                        }
                        else
                        {
                            StatuaNagrodWindow.DrawRewardDetails(rewardObject);
                            if (GUI.changed)
                                rewardChoicesDirty = true;
                        }
                    }
                }
            }

            if (removeIndex >= 0)
            {
                expandedDrops.Remove(DropKey(drops.GetArrayElementAtIndex(removeIndex)));
                drops.DeleteArrayElementAtIndex(removeIndex);
            }

            if (GUILayout.Button("Dodaj drop"))
            {
                int index = drops.arraySize;
                drops.InsertArrayElementAtIndex(index);

                // Nowy element jest kopią poprzedniego, więc ustawiamy każde pole jawnie.
                SerializedProperty added = drops.GetArrayElementAtIndex(index);
                added.FindPropertyRelative("reward").objectReferenceValue = null;
                added.FindPropertyRelative("amount").intValue = 1;
                added.FindPropertyRelative("strength").intValue = 5000;

                // Nowy drop od razu rozwinięty, żeby było widać, gdzie wybrać nagrodę.
                expandedDrops.Add(DropKey(added));
            }
        }
    }
}
