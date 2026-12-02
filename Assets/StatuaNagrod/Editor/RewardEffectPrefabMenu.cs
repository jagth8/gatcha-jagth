using UnityEditor;
using UnityEngine;
using StatuaNagrod.Gameplay;

namespace StatuaNagrod.EditorTools
{
    // Tworzy prefab efektu „nagroda wylatuje ze statuy”, który możesz dowolnie zmienić (sprite'y, rozmiar, cząsteczki).
    // Okno statuy działa i bez niego, bo ma efekt domyślny w kodzie. Prefab jest potrzebny tylko do własnego wyglądu:
    // przypisz go w polu „Fly Effect Prefab” komponentu StatueInteractable (osobno dla każdej statuy).
    internal static class RewardEffectPrefabMenu
    {
        private const string Folder = "Assets/_Game/Data/StatuaNagrod/Prefabs";
        private const string PrefabPath = Folder + "/RewardFlyEffect.prefab";

        [MenuItem("Tools/Statua Nagród/Utwórz prefab efektu nagrody")]
        private static void CreatePrefab()
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (existing != null)
            {
                Selection.activeObject = existing;
                EditorGUIUtility.PingObject(existing);
                EditorUtility.DisplayDialog(Loc.T("Prefab efektu nagrody"),
                    Loc.F("Prefab już istnieje ({0}). Zaznaczyłem go w oknie Project. Nie nadpisuję go, żeby nie stracić Twoich zmian.", PrefabPath),
                    Loc.T("OK"));
                return;
            }

            EnsureFolder(Folder);

            RewardFlyEffect effect = RewardFlyEffect.CreateDefault();
            GameObject saved;
            try
            {
                saved = PrefabUtility.SaveAsPrefabAsset(effect.gameObject, PrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(effect.gameObject);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (saved == null)
            {
                Debug.LogError(Loc.F("Statua Nagród: nie udało się zapisać prefabu {0}.", PrefabPath));
                return;
            }

            Selection.activeObject = saved;
            EditorGUIUtility.PingObject(saved);
            Debug.Log(Loc.F("Statua Nagród: utworzono prefab efektu nagrody: {0}. Przypisz go w polu „Fly Effect Prefab” komponentu StatueInteractable. Sprite'y w prefabie są puste, więc w grze zobaczysz kółko w kolorze rzadkości albo ikonę nagrody. Wstaw własne sprite'y w obiektach Icon i Glow, jeśli chcesz inny wygląd.", PrefabPath));
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;

            int slash = path.LastIndexOf('/');
            string parent = path.Substring(0, slash);
            string child = path.Substring(slash + 1);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, child);
        }
    }
}
