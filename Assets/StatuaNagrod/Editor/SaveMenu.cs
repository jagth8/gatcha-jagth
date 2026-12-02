using System.IO;
using UnityEditor;
using UnityEngine;

namespace StatuaNagrod.EditorTools
{
    // Pomoc przy zapisie gracza: otwarcie folderu z plikiem i skasowanie zapisu do testów od zera.
    // Menu zakłada domyślną nazwę pliku (FileStateSaver.DefaultFileName); jeśli w PlayerStateHolder zmieniono nazwę, skasuj plik ręcznie.
    internal static class SaveMenu
    {
        private const string OpenPath = "Tools/Statua Nagród/Zapis gracza/Otwórz folder zapisu";
        private const string DeletePath = "Tools/Statua Nagród/Zapis gracza/Usuń zapis gracza";

        [MenuItem(OpenPath)]
        private static void OpenFolder()
        {
            string folder = Application.persistentDataPath;
            Directory.CreateDirectory(folder);
            EditorUtility.RevealInFinder(folder);
        }

        [MenuItem(DeletePath)]
        private static void DeleteSave()
        {
            var saver = new FileStateSaver(FileStateSaver.DefaultPath(FileStateSaver.DefaultFileName));
            if (!saver.Exists())
            {
                EditorUtility.DisplayDialog(Loc.T("Zapis gracza"), Loc.F("Nie ma zapisu do skasowania:\n{0}", saver.FilePath), Loc.T("OK"));
                return;
            }

            bool confirmed = EditorUtility.DisplayDialog(
                Loc.T("Usunąć zapis gracza?"),
                Loc.F("Zostanie skasowany plik zapisu i jego kopia zapasowa:\n{0}\n\nTego nie da się cofnąć.", saver.FilePath),
                Loc.T("Usuń"), Loc.T("Anuluj"));
            if (confirmed)
                saver.Delete();
        }
    }
}
