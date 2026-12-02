using System.Collections.Generic;
using StatuaNagrod.Demo;
using StatuaNagrod.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

namespace StatuaNagrod.EditorTools
{
    // Tworzy prostą scenę podglądu „StatuaPodglad”: bez świata gry i bez chodzenia. Widać tylko okno statuy
    // (po zamknięciu otwiera się samo) oraz panel testowy do dodawania żetonów (albo własnej waluty), materiałów i przedmiotów,
    // przełączania statuy, pory, banera, poziomu i mnożnika. Dane (statuy, pule, nagrody) nie są ruszane.
    public static class StatuePreviewSceneBuilder
    {
        private const string ScenePath = DemoSceneBuilder.ScenesFolder + "/StatuaPodglad.unity";

        [MenuItem("Tools/Statua Nagród/Utwórz scenę podglądu statuy")]
        public static void Create()
        {
            List<StatueDefinition> statues = FindStatues();
            if (statues.Count == 0)
            {
                EditorUtility.DisplayDialog(Loc.T("Statua Nagród"),
                    Loc.T("Nie znalazłam żadnej statuy z niepustą pulą.\n\nNajpierw użyj menu Tools → Statua Nagród → Utwórz przykładowe dane."), Loc.T("OK"));
                return;
            }

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null &&
                !EditorUtility.DisplayDialog(Loc.T("Statua Nagród"),
                    Loc.F("Scena podglądu już istnieje:\n{0}\n\nNadpisać ją nową? Zmiany wprowadzone ręcznie w tej scenie zostaną utracone.", ScenePath),
                    Loc.T("Nadpisz"), Loc.T("Anuluj")))
            {
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            DemoSceneBuilder.EnsureFolder(DemoSceneBuilder.ScenesFolder);
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            DemoSceneBuilder.CreateCamera();

            var systems = new GameObject("Systemy statuy");
            var holder = systems.AddComponent<PlayerStateHolder>();
            DemoSceneBuilder.AssignSeasons(holder);
            var lookup = systems.AddComponent<RewardLookup>();
            DemoSceneBuilder.FillLookup(lookup);
            systems.AddComponent<StatueWindow>();

            var previewObject = new GameObject("Podglad statuy");
            var preview = previewObject.AddComponent<StatuePreview>();
            DemoSceneBuilder.SetReference(preview, "stateHolder", holder);
            DemoSceneBuilder.SetReference(preview, "rewardLookup", lookup);
            SetList(preview, "statues", statues);

            var hudObject = new GameObject("DemoHud");
            var hud = hudObject.AddComponent<DemoHud>();
            DemoSceneBuilder.SetReference(hud, "stateHolder", holder);
            DemoSceneBuilder.SetReference(hud, "rewardLookup", lookup);
            DemoSceneBuilder.SetReference(hud, "preview", preview);
            DemoSceneBuilder.SetReference(hud, "currency", statues[0].Currency);
            DemoSceneBuilder.FillTestMaterials(hud);
            DemoSceneBuilder.FillTestBanners(hud);
            SetList(hud, "testItems", FindAll<RewardDefinition>());

            var eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<InputSystemUIInputModule>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();

            var sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
            Selection.activeObject = sceneAsset;
            EditorGUIUtility.PingObject(sceneAsset);

            Debug.Log(Loc.F("Statua Nagród: scena podglądu gotowa: {0}\nStatuy w podglądzie: {1}.", ScenePath, statues.Count) +
                      Loc.T("\nNaciśnij Play: okno statuy otwiera się samo, a panel po lewej dodaje żetony, materiały i przedmioty."));
        }

        // Statuy z niepustą pulą, główna (Statua_Testowa) pierwsza, reszta alfabetycznie po nazwie assetu.
        internal static List<StatueDefinition> FindStatues()
        {
            var all = FindAll<StatueDefinition>();
            var withPool = new List<StatueDefinition>();
            foreach (StatueDefinition statue in all)
            {
                if (statue.BasePool != null && !statue.BasePool.IsEmpty)
                    withPool.Add(statue);
            }

            withPool.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            StatueDefinition main = DemoSceneBuilder.FindMainStatue();
            if (main != null && withPool.Remove(main))
                withPool.Insert(0, main);
            return withPool;
        }

        private static List<T> FindAll<T>() where T : Object
        {
            var result = new List<T>();
            foreach (string guid in AssetDatabase.FindAssets("t:" + typeof(T).Name))
            {
                var asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset != null)
                    result.Add(asset);
            }
            return result;
        }

        private static void SetList<T>(Object target, string field, List<T> items) where T : Object
        {
            var serialized = new SerializedObject(target);
            SerializedProperty list = serialized.FindProperty(field);
            if (list == null)
            {
                Debug.LogError(Loc.F("Statua Nagród: komponent {0} nie ma pola „{1}”.", target.GetType().Name, field));
                return;
            }

            list.arraySize = items.Count;
            for (int i = 0; i < items.Count; i++)
                list.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
