using StatuaNagrod.Gameplay;
using UnityEditor;
using UnityEngine;

namespace StatuaNagrod.EditorTools
{
    // Zapisuje statuę i systemy statuy jako prefaby, żeby dało się je wstawiać do wielu scen.
    internal static class StatuePrefabBuilder
    {
        internal const string PrefabFolder = "Assets/_Game/Prefabs/StatuaNagrod";
        internal const string SystemsPrefabName = "Systemy_Statuy";

        public static string CreateStatuePrefab(StatueDefinition statue, bool is2D)
        {
            if (statue == null)
                return Loc.T("Najpierw wybierz statuę.");

            string slug = BannerBuilder.Slug(!string.IsNullOrEmpty(statue.Id) ? statue.Id : statue.DisplayName);
            if (string.IsNullOrEmpty(slug))
                slug = "statua";

            string path = PrefabFolder + "/Statua_" + slug + ".prefab";
            if (!ConfirmOverwrite(path))
                return Loc.F("Bez zmian: prefab już istnieje ({0}).", path);

            GameObject temp = StatueScenePlacer.CreateStatueObject(statue, is2D, Vector3.zero);
            try
            {
                DemoSceneBuilder.EnsureFolder(PrefabFolder);
                GameObject saved = PrefabUtility.SaveAsPrefabAsset(temp, path);
                if (saved == null)
                    return Loc.F("Nie udało się zapisać prefabu: {0}", path);
            }
            finally
            {
                Object.DestroyImmediate(temp);
            }

            Select(path);
            return Loc.F("Zapisano prefab statuy: {0}", path) + "\n" +
                   Loc.T("W scenie musi być prefab Systemy_Statuy.");
        }

        public static string CreateSystemsPrefab()
        {
            string path = PrefabFolder + "/" + SystemsPrefabName + ".prefab";
            if (!ConfirmOverwrite(path))
                return Loc.F("Bez zmian: prefab już istnieje ({0}).", path);

            GameObject temp = StatueScenePlacer.CreateSystemsObject();
            try
            {
                DemoSceneBuilder.EnsureFolder(PrefabFolder);
                GameObject saved = PrefabUtility.SaveAsPrefabAsset(temp, path);
                if (saved == null)
                    return Loc.F("Nie udało się zapisać prefabu: {0}", path);
            }
            finally
            {
                Object.DestroyImmediate(temp);
            }

            Select(path);
            return Loc.F("Zapisano prefab systemów: {0}", path);
        }

        // Istniejący prefab zmieniamy tylko na prośbę. „Nie” = bez zmian.
        private static bool ConfirmOverwrite(string path)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
                return true;

            return EditorUtility.DisplayDialog(Loc.T("Statua Nagród"),
                Loc.F("Prefab już istnieje:\n{0}\n\nNadpisać go? Ręczne zmiany w tym prefabie zostaną utracone.", path),
                Loc.T("Nadpisz"), Loc.T("Anuluj"));
        }

        private static void Select(string path)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset != null)
            {
                Selection.activeObject = asset;
                EditorGUIUtility.PingObject(asset);
            }
        }
    }
}
