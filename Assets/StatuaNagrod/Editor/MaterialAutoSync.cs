using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace StatuaNagrod.EditorTools
{
    // Statua z włączonym „Przyjmuj wszystkie materiały z projektu” dostaje do swojej listy każdy materiał z projektu,
    // więc nie trzeba ich dodawać ręcznie. Synchronizacja chodzi: przy wejściu w Play, przed budowaniem gry
    // i przy rysowaniu sekcji statuy w zakładce „Materiały”.
    [InitializeOnLoad]
    public static class MaterialAutoSync
    {
        static MaterialAutoSync()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        private static void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingEditMode)
                SyncAllStatues();
        }

        public static void SyncAllStatues()
        {
            List<MaterialDefinition> all = LoadAllMaterials();
            bool changed = false;
            foreach (string guid in AssetDatabase.FindAssets("t:StatueDefinition"))
            {
                var statue = AssetDatabase.LoadAssetAtPath<StatueDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (statue != null)
                    changed |= SyncStatue(statue, all);
            }

            if (changed)
                AssetDatabase.SaveAssets();
        }

        public static List<MaterialDefinition> LoadAllMaterials()
        {
            var all = new List<MaterialDefinition>();
            foreach (string guid in AssetDatabase.FindAssets("t:MaterialDefinition"))
            {
                var material = AssetDatabase.LoadAssetAtPath<MaterialDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (material != null)
                    all.Add(material);
            }
            return all;
        }

        // Ustawia listę materiałów statuy na: dotychczasowe, które nadal istnieją (w dotychczasowej kolejności),
        // a po nich nowe (alfabetycznie). Materiały bez ID pomijamy, bo nie da się ich użyć.
        // Zwraca true, gdy lista się zmieniła. Pusty projekt niczego nie zmienia (żeby chwilowy brak danych
        // przy imporcie nie wyczyścił statuy).
        public static bool SyncStatue(StatueDefinition statue, IReadOnlyList<MaterialDefinition> all)
        {
            if (statue == null || !statue.AcceptAllMaterials || all == null || all.Count == 0)
                return false;
            if (EditorApplication.isPlaying)
                return false;

            var usable = new List<MaterialDefinition>();
            foreach (MaterialDefinition material in all)
            {
                if (material != null && !string.IsNullOrEmpty(material.Id) && !usable.Contains(material))
                    usable.Add(material);
            }
            usable.Sort((a, b) => string.Compare(a.DisplayName, b.DisplayName, StringComparison.OrdinalIgnoreCase));

            var wanted = new List<MaterialDefinition>();
            foreach (MaterialDefinition existing in statue.AcceptedMaterials)
            {
                if (existing != null && usable.Contains(existing) && !wanted.Contains(existing))
                    wanted.Add(existing);
            }
            foreach (MaterialDefinition material in usable)
            {
                if (!wanted.Contains(material))
                    wanted.Add(material);
            }

            if (SameList(statue.AcceptedMaterials, wanted))
                return false;

            using (var so = new SerializedObject(statue))
            {
                SerializedProperty list = so.FindProperty("acceptedMaterials");
                list.arraySize = wanted.Count;
                for (int i = 0; i < wanted.Count; i++)
                    list.GetArrayElementAtIndex(i).objectReferenceValue = wanted[i];
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            EditorUtility.SetDirty(statue);
            return true;
        }

        private static bool SameList(IReadOnlyList<MaterialDefinition> current, List<MaterialDefinition> wanted)
        {
            if (current.Count != wanted.Count)
                return false;
            for (int i = 0; i < wanted.Count; i++)
            {
                if (current[i] != wanted[i])
                    return false;
            }
            return true;
        }
    }

    // Przed budowaniem gry statuy też dostają aktualną listę materiałów.
    internal sealed class MaterialAutoSyncBuild : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            MaterialAutoSync.SyncAllStatues();
        }
    }
}
