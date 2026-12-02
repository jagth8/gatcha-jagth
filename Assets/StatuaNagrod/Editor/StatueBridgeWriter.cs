using System.IO;
using UnityEditor;
using UnityEngine;

namespace StatuaNagrod.EditorTools
{
    // Zapisuje wygenerowany skrypt połączenia z ekwipunkiem do projektu gry. Nigdy nie nadpisuje istniejącego pliku.
    internal static class StatueBridgeWriter
    {
        internal const string ScriptFolder = "Assets/_Game/Scripts/StatuaNagrod";

        public static string Write(string className)
        {
            string name = BridgeScriptTemplate.SanitizeIdentifier(className);
            string assetPath = ScriptFolder + "/" + name + ".cs";

            if (AssetDatabase.LoadAssetAtPath<Object>(assetPath) != null)
                return Loc.F("Plik już istnieje: {0}", assetPath);

            DemoSceneBuilder.EnsureFolder(ScriptFolder);

            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string fullPath = Path.Combine(projectRoot, assetPath);
            if (File.Exists(fullPath))
                return Loc.F("Plik już istnieje: {0}", assetPath);

            string text = BridgeScriptTemplate.Generate(name, string.Empty);
            File.WriteAllText(fullPath, text, new System.Text.UTF8Encoding(false));
            AssetDatabase.Refresh();

            var script = AssetDatabase.LoadAssetAtPath<Object>(assetPath);
            if (script != null)
            {
                Selection.activeObject = script;
                EditorGUIUtility.PingObject(script);
            }

            return Loc.F("Zapisano skrypt: {0}", assetPath) + "\n" +
                   Loc.T("Dodaj go jako komponent do dowolnego obiektu w scenie i wpisz swój ekwipunek w metodzie OnRewardGranted.");
        }
    }
}
