using StatuaNagrod.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace StatuaNagrod.EditorTools
{
    // Zamienia domyślny model statuy (dziecko ze StatuePlaceholder) na własny prefab albo model.
    // StatueInteractable zostaje na korzeniu, wymieniany jest tylko model.
    internal static class StatueModelSwap
    {
        // Zaznaczony obiekt sceny albo prefab statuy z okna Project. Prefab jest otwierany, zmieniany i zapisywany.
        public static string ReplaceAny(GameObject selected, GameObject modelAsset)
        {
            if (selected == null)
                return Loc.T("Zaznacz statuę w scenie albo prefab statuy w oknie Project.");
            if (modelAsset == null)
                return Loc.T("Wskaż własny model albo prefab.");

            if (!EditorUtility.IsPersistent(selected))
                return Replace(selected, modelAsset);

            string path = AssetDatabase.GetAssetPath(selected);
            if (string.IsNullOrEmpty(path) || !path.EndsWith(".prefab", System.StringComparison.OrdinalIgnoreCase))
                return Loc.T("Zaznacz statuę w scenie albo prefab statuy w oknie Project.");

            GameObject contents = PrefabUtility.LoadPrefabContents(path);
            try
            {
                if (contents.GetComponentInChildren<StatueInteractable>(true) == null)
                    return Loc.T("Ten prefab nie jest statuą (brak StatueInteractable).");

                string message = Replace(contents, modelAsset);
                PrefabUtility.SaveAsPrefabAsset(contents, path);
                return message;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        public static string Replace(GameObject statueRoot, GameObject modelAsset)
        {
            if (statueRoot == null)
                return Loc.T("Zaznacz statuę w scenie.");
            if (modelAsset == null)
                return Loc.T("Wskaż własny model albo prefab.");
            if (statueRoot == modelAsset)
                return Loc.T("Model nie może być tym samym obiektem co statua.");

            // Na wypadek zaznaczenia modelu zamiast korzenia.
            StatueInteractable interactable = statueRoot.GetComponentInParent<StatueInteractable>();
            if (interactable != null)
                statueRoot = interactable.gameObject;

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Statua Nagród: zamień model");
            int undoGroup = Undo.GetCurrentGroup();

            StatuePlaceholder placeholder = statueRoot.GetComponentInChildren<StatuePlaceholder>(true);
            bool hadPlaceholder = placeholder != null;
            string oldName = hadPlaceholder ? placeholder.gameObject.name : string.Empty;
            Vector3 position = Vector3.zero;
            int siblingIndex = -1;
            if (hadPlaceholder)
            {
                position = placeholder.transform.localPosition;
                siblingIndex = placeholder.transform.GetSiblingIndex();
            }

            GameObject instance = PrefabUtility.GetPrefabAssetType(modelAsset) != PrefabAssetType.NotAPrefab &&
                                  EditorUtility.IsPersistent(modelAsset)
                ? (GameObject)PrefabUtility.InstantiatePrefab(modelAsset, statueRoot.scene)
                : Object.Instantiate(modelAsset);

            Undo.RegisterCreatedObjectUndo(instance, "Statua Nagród: model");
            instance.name = StatueScenePlacer.ModelChildName;
            instance.transform.SetParent(statueRoot.transform, false);
            instance.transform.localPosition = hadPlaceholder ? position : Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            if (siblingIndex >= 0)
                instance.transform.SetSiblingIndex(siblingIndex);

            if (hadPlaceholder)
                Undo.DestroyObjectImmediate(placeholder.gameObject);

            Undo.CollapseUndoOperations(undoGroup);
            if (!EditorSceneManager.IsPreviewScene(statueRoot.scene))
            {
                EditorSceneManager.MarkSceneDirty(statueRoot.scene);
                Selection.activeGameObject = statueRoot;
            }

            return hadPlaceholder
                ? Loc.F("Zamieniono model „{0}” na „{1}”.", oldName, modelAsset.name)
                : Loc.F("Statua miała już własny model. Dodano „{0}” jako nowe dziecko „Model”.", modelAsset.name);
        }
    }
}
