using System.Collections.Generic;
using StatuaNagrod.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace StatuaNagrod.EditorTools
{
    // Wstawia statuę do otwartej sceny wraz z tym, czego potrzebuje do działania (Systemy statuy), i mówi, czego jeszcze brakuje.
    internal static class StatueScenePlacer
    {
        internal const string SystemsObjectName = "Systemy statuy";
        internal const string ModelChildName = "Model";

        public static string PlaceInOpenScene(StatueDefinition statue, bool is2D)
        {
            if (statue == null)
                return Loc.T("Najpierw wybierz statuę.");

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Statua Nagród: wstaw do sceny");
            int undoGroup = Undo.GetCurrentGroup();

            var report = new List<string>();

            // 1. Systemy: jeden PlayerStateHolder na scenę.
            if (Object.FindAnyObjectByType<PlayerStateHolder>() == null)
            {
                GameObject systems = CreateSystemsObject();
                Undo.RegisterCreatedObjectUndo(systems, "Statua Nagród: systemy");
                report.Add(Loc.T("Dodano obiekt „Systemy statuy”."));
            }
            else
            {
                report.Add(Loc.T("Systemy statuy już są w scenie, użyto istniejących."));
            }

            // 2. Statua: na zaznaczonym obiekcie albo na nowym modelu.
            GameObject target = Selection.activeGameObject;
            bool useSelection = target != null && target.scene.IsValid() && !EditorUtility.IsPersistent(target);
            GameObject statueObject;
            if (useSelection)
            {
                statueObject = target;
                report.Add(Loc.F("Statua działa na zaznaczonym obiekcie „{0}”.", target.name));
            }
            else
            {
                statueObject = CreateStatueObject(statue, is2D, SpawnPoint());
                Undo.RegisterCreatedObjectUndo(statueObject, "Statua Nagród: statua");
                report.Add(Loc.F("Dodano statuę „{0}” z domyślnym modelem.", statue.DisplayName));
            }

            StatueInteractable interactable = statueObject.GetComponent<StatueInteractable>();
            if (interactable == null)
                interactable = Undo.AddComponent<StatueInteractable>(statueObject);
            AssignStatue(interactable, statue);

            // 3. Gracz: nie zgadujemy, tylko ostrzegamy.
            if (!HasPlayerTag())
                report.Add(Loc.T("Uwaga: w scenie nie ma obiektu z tagiem Player. Oznacz gracza tagiem Player albo wpisz go w polu Player na statuie."));

            Undo.CollapseUndoOperations(undoGroup);

            EditorSceneManager.MarkSceneDirty(statueObject.scene);
            Selection.activeGameObject = statueObject;
            EditorGUIUtility.PingObject(statueObject);

            string message = string.Join("\n", report);
            Debug.Log("[Statua Nagród] " + message);
            return message;
        }

        // Pozycje listy „Gotowość gry”: (czy w porządku, tekst).
        public static List<(bool ok, string text)> Readiness(StatueDefinition statue)
        {
            var list = new List<(bool ok, string text)>();

            list.Add((Object.FindAnyObjectByType<PlayerStateHolder>() != null,
                Loc.T("W scenie jest obiekt z PlayerStateHolder (Systemy statuy).")));

            list.Add((HasPlayerTag(),
                Loc.T("W scenie jest obiekt z tagiem Player (albo pole Player na statuie).")));

            bool hasStatue = false;
            foreach (StatueInteractable interactable in Object.FindObjectsByType<StatueInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (statue == null || interactable.Statue == statue)
                {
                    hasStatue = true;
                    break;
                }
            }
            list.Add((hasStatue, statue != null
                ? Loc.F("W scenie stoi statua „{0}”.", statue.DisplayName)
                : Loc.T("W scenie stoi jakaś statua.")));

            bool poolOk = statue != null && statue.BasePool != null && statue.BasePool.Entries.Count > 0;
            list.Add((poolOk, Loc.T("Statua ma niepustą pulę nagród.")));

            return list;
        }

        internal static GameObject CreateSystemsObject()
        {
            var systems = new GameObject(SystemsObjectName);
            systems.AddComponent<PlayerStateHolder>();
            systems.AddComponent<RewardLookup>();
            return systems;
        }

        // Korzeń z StatueInteractable i dzieckiem „Model” ze StatuePlaceholder. Do sceny albo do prefabu.
        internal static GameObject CreateStatueObject(StatueDefinition statue, bool is2D, Vector3 position)
        {
            string label = statue != null ? statue.DisplayName : "Statua";
            var root = new GameObject(label);
            root.transform.position = position;

            GameObject model = is2D ? CreateModel2D() : CreateModel3D();
            model.name = ModelChildName;
            model.transform.SetParent(root.transform, false);
            model.transform.localPosition = Vector3.zero;
            model.AddComponent<StatuePlaceholder>();

            var interactable = root.AddComponent<StatueInteractable>();
            AssignStatue(interactable, statue);
            return root;
        }

        private static GameObject CreateModel3D()
        {
            GameObject capsule = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            // Kolizja nie jest potrzebna: statua liczy odległość pozycji. Bez niej kapsuła nie blokuje gracza.
            Collider collider = capsule.GetComponent<Collider>();
            if (collider != null)
                Object.DestroyImmediate(collider);
            return capsule;
        }

        private static GameObject CreateModel2D()
        {
            var model = new GameObject();
            var renderer = model.AddComponent<SpriteRenderer>();
            renderer.sprite = DemoSceneBuilder.EnsureSquareSprite();
            renderer.color = new Color(0.85f, 0.75f, 0.45f, 1f);
            model.transform.localScale = new Vector3(1.5f, 2f, 1f);
            return model;
        }

        internal static void AssignStatue(StatueInteractable interactable, StatueDefinition statue)
        {
            if (interactable == null || statue == null)
                return;

            var serialized = new SerializedObject(interactable);
            SerializedProperty property = serialized.FindProperty("statue");
            if (property == null)
                return;

            property.objectReferenceValue = statue;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(interactable);
        }

        private static Vector3 SpawnPoint()
        {
            SceneView view = SceneView.lastActiveSceneView;
            return view != null ? view.pivot : Vector3.zero;
        }

        private static bool HasPlayerTag()
        {
            try
            {
                return GameObject.FindWithTag("Player") != null;
            }
            catch (UnityException)
            {
                // Projekt bez tagu Player.
                return false;
            }
        }
    }
}
