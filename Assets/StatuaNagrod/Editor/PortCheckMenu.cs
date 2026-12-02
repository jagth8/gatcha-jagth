using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace StatuaNagrod.EditorTools
{
    // Menu do przenoszenia Statuy Nagród do innego projektu: kontrola zgodności i eksport paczki .unitypackage.
    internal static class PortCheckMenu
    {
        private const string CodeFolder = "Assets/StatuaNagrod";
        private const string DataFolder = "Assets/_Game/Data/StatuaNagrod";

        [MenuItem("Tools/Statua Nagród/Przenoszenie/Sprawdź zgodność projektu")]
        private static void CheckProject()
        {
            List<PortFinding> findings = PortChecker.Check(ReadEnvironment());

            if (findings.Count == 0)
            {
                Debug.Log(Loc.T("Statua Nagród: projekt ma wszystko, czego potrzeba (Input System, uGUI, ustawienie wejścia, wersja edytora)."));
                EditorUtility.DisplayDialog(Loc.T("Zgodność projektu"), Loc.T("Wszystko wygląda dobrze: pakiety, ustawienie wejścia i wersja edytora są w porządku."), Loc.T("OK"));
                return;
            }

            var text = new StringBuilder();
            foreach (PortFinding finding in findings)
            {
                string label = finding.Severity == IssueSeverity.Error ? Loc.T("BŁĄD: ") : Loc.T("Uwaga: ");
                text.AppendLine(label + finding.Message);
                if (finding.Severity == IssueSeverity.Error)
                    Debug.LogError(Loc.F("Statua Nagród: {0}", finding.Message));
                else
                    Debug.LogWarning(Loc.F("Statua Nagród: {0}", finding.Message));
            }
            EditorUtility.DisplayDialog(Loc.F("Zgodność projektu: {0} do poprawienia", findings.Count), text.ToString(), Loc.T("OK"));
        }

        [MenuItem("Tools/Statua Nagród/Przenoszenie/Eksportuj paczkę (.unitypackage)")]
        private static void ExportPackage()
        {
            if (!AssetDatabase.IsValidFolder(CodeFolder))
            {
                EditorUtility.DisplayDialog(Loc.T("Eksport paczki"), Loc.F("Nie znaleziono folderu {0}.", CodeFolder), Loc.T("OK"));
                return;
            }

            bool hasData = AssetDatabase.IsValidFolder(DataFolder);
            var folders = new List<string> { CodeFolder };

            if (hasData)
            {
                int choice = EditorUtility.DisplayDialogComplex(Loc.T("Eksport paczki"),
                    Loc.F("Co dołączyć do paczki?\n\n• Kod i narzędzia: tylko {0}.\n• Kod + dane: także {1} (Twoje nagrody, pule, statuy, materiały, pory).", CodeFolder, DataFolder),
                    Loc.T("Kod i narzędzia"), Loc.T("Anuluj"), Loc.T("Kod + dane"));
                if (choice == 1)
                    return;
                if (choice == 2)
                    folders.Add(DataFolder);
            }

            string path = EditorUtility.SaveFilePanel(Loc.T("Zapisz paczkę"), string.Empty, "StatuaNagrod", "unitypackage");
            if (string.IsNullOrEmpty(path))
                return;

            try
            {
                AssetDatabase.ExportPackage(folders.ToArray(), path, ExportPackageOptions.Recurse);
            }
            catch (Exception ex)
            {
                Debug.LogError(Loc.F("Statua Nagród: eksport paczki nie powiódł się: {0}", ex.Message));
                return;
            }

            Debug.Log(Loc.F("Statua Nagród: paczka zapisana: {0}", path));
            EditorUtility.RevealInFinder(path);
        }

        private static PortEnvironment ReadEnvironment()
        {
            return new PortEnvironment
            {
                HasInputSystem = Type.GetType("UnityEngine.InputSystem.Keyboard, Unity.InputSystem") != null,
                HasUgui = Type.GetType("UnityEngine.UI.Image, UnityEngine.UI") != null,
                ActiveInputHandler = ReadActiveInputHandler(),
                UnityMajorVersion = PortChecker.ParseMajorVersion(Application.unityVersion)
            };
        }

        // Active Input Handling nie ma publicznego API, więc czytamy je wprost z ProjectSettings.asset. -1 = nie udało się odczytać.
        private static int ReadActiveInputHandler()
        {
            try
            {
                UnityEngine.Object[] objects = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
                if (objects == null || objects.Length == 0)
                    return -1;

                var serialized = new SerializedObject(objects[0]);
                SerializedProperty property = serialized.FindProperty("activeInputHandler");
                return property != null ? property.intValue : -1;
            }
            catch (Exception)
            {
                return -1;
            }
        }
    }
}
