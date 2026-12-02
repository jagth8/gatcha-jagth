using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace StatuaNagrod
{
    public enum LoadOutcome
    {
        NoFile,
        Loaded,
        RecoveredFromBackup,
        Failed
    }

    // Prawdziwy zapis stanu gracza do pliku JSON.
    //
    // Zapis jest bezpieczny przy awarii: najpierw powstaje plik tymczasowy (.tmp), a dopiero potem zastępuje główny,
    // przy czym poprzedni główny staje się kopią zapasową (.bak). Wczytanie próbuje najpierw pliku głównego,
    // a gdy jest uszkodzony, kopii zapasowej.
    public sealed class FileStateSaver : IStateSaver
    {
        public const string DefaultFileName = "statua_nagrod_zapis.json";
        private const string CorruptSuffix = ".uszkodzony";

        private readonly string filePath;

        public FileStateSaver(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("Ścieżka pliku zapisu nie może być pusta.", nameof(filePath));
            this.filePath = filePath;
        }

        public string FilePath => filePath;
        public string BackupPath => filePath + ".bak";
        public string TempPath => filePath + ".tmp";

        // Domyślne miejsce zapisu: folder danych aplikacji (persistentDataPath).
        public static string DefaultPath(string fileName)
        {
            string name = string.IsNullOrWhiteSpace(fileName) ? DefaultFileName : fileName.Trim();
            return Path.Combine(Application.persistentDataPath, name);
        }

        public bool Exists()
        {
            return File.Exists(filePath) || File.Exists(BackupPath);
        }

        public bool TrySave(PlayerState state, out string error)
        {
            error = null;
            if (state == null)
            {
                error = "brak stanu do zapisania";
                return false;
            }

            try
            {
                string json = SaveCodec.Serialize(state);

                string directory = Path.GetDirectoryName(filePath);
                if (!string.IsNullOrEmpty(directory))
                    Directory.CreateDirectory(directory);

                File.WriteAllText(TempPath, json, new UTF8Encoding(false));

                if (File.Exists(filePath))
                {
                    try
                    {
                        File.Replace(TempPath, filePath, BackupPath);
                    }
                    catch (Exception)
                    {
                        // Nie każdy system plików obsługuje File.Replace: kopia zapasowa i podmiana ręcznie.
                        File.Copy(filePath, BackupPath, true);
                        File.Copy(TempPath, filePath, true);
                        File.Delete(TempPath);
                    }
                }
                else
                {
                    File.Move(TempPath, filePath);
                }
                return true;
            }
            catch (Exception ex)
            {
                error = "nie udało się zapisać gry: " + ex.Message;
                return false;
            }
        }

        // Wczytuje stan. Gdy plik główny jest uszkodzony, próbuje kopii zapasowej.
        // W error ląduje opis tego, co poszło nie tak (także przy udanym odzyskaniu z kopii).
        public LoadOutcome TryLoad(out PlayerState state, out string error)
        {
            state = null;
            error = null;

            bool mainExists = File.Exists(filePath);
            bool backupExists = File.Exists(BackupPath);
            if (!mainExists && !backupExists)
                return LoadOutcome.NoFile;

            string mainError = null;
            if (mainExists && TryRead(filePath, out state, out mainError))
                return LoadOutcome.Loaded;

            string backupError = null;
            if (backupExists && TryRead(BackupPath, out state, out backupError))
            {
                error = mainExists
                    ? "główny zapis jest uszkodzony (" + mainError + ")"
                    : "brak głównego zapisu";
                return LoadOutcome.RecoveredFromBackup;
            }

            state = null;
            error = mainExists
                ? "główny zapis: " + mainError + (backupExists ? "; kopia zapasowa: " + backupError : string.Empty)
                : "kopia zapasowa: " + backupError;
            return LoadOutcome.Failed;
        }

        // Odkłada uszkodzone pliki na bok (dopisuje ".uszkodzony"), żeby następny zapis ich nie nadpisał
        // i żeby dało się je odzyskać ręcznie. Zwraca true, gdy cokolwiek przeniesiono.
        public bool QuarantineFiles()
        {
            bool moved = false;
            foreach (string path in new[] { filePath, BackupPath })
            {
                if (!File.Exists(path))
                    continue;
                try
                {
                    string target = path + CorruptSuffix;
                    if (File.Exists(target))
                        File.Delete(target);
                    File.Move(path, target);
                    moved = true;
                }
                catch (Exception)
                {
                    // Nie udało się przenieść: zostaw plik, następny zapis i tak go zastąpi.
                }
            }
            return moved;
        }

        // Kasuje zapis (plik główny, kopię i plik tymczasowy). Nie rusza plików ".uszkodzony".
        public void Delete()
        {
            foreach (string path in new[] { filePath, BackupPath, TempPath })
            {
                try
                {
                    if (File.Exists(path))
                        File.Delete(path);
                }
                catch (Exception)
                {
                    // Plik zajęty przez inny program: pomijamy.
                }
            }
        }

        private static bool TryRead(string path, out PlayerState state, out string error)
        {
            state = null;
            try
            {
                string json = File.ReadAllText(path, Encoding.UTF8);
                return SaveCodec.TryDeserialize(json, out state, out error);
            }
            catch (Exception ex)
            {
                error = "nie można odczytać pliku (" + ex.Message + ")";
                return false;
            }
        }
    }
}
