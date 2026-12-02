using System;
using System.IO;
using NUnit.Framework;

namespace StatuaNagrod.Tests
{
    // Zapis do pliku na prawdziwym dysku (w tymczasowym folderze, sprzątanym po każdym teście).
    public class FileStateSaverTests
    {
        private string folder;
        private string path;

        [SetUp]
        public void SetUp()
        {
            folder = Path.Combine(Path.GetTempPath(), "StatuaNagrodTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            path = Path.Combine(folder, "zapis.json");
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(folder))
                Directory.Delete(folder, true);
        }

        private static PlayerState StateWithTokens(int tokens)
        {
            var state = new PlayerState { tokens = tokens };
            state.AddReward("miecz", 1);
            return state;
        }

        private static void Save(FileStateSaver saver, int tokens)
        {
            string error;
            Assert.IsTrue(saver.TrySave(StateWithTokens(tokens), out error), error);
        }

        // --- Zapis i wczytanie ---

        [Test]
        public void SaveThenLoad_RoundTrips()
        {
            var saver = new FileStateSaver(path);
            Save(saver, 42);

            PlayerState loaded;
            string error;
            LoadOutcome outcome = saver.TryLoad(out loaded, out error);

            Assert.AreEqual(LoadOutcome.Loaded, outcome);
            Assert.IsNull(error);
            Assert.AreEqual(42, loaded.tokens);
            Assert.AreEqual(1, loaded.GetAmount("miecz"));
        }

        [Test]
        public void Load_WithoutAnyFile_ReturnsNoFile()
        {
            var saver = new FileStateSaver(path);

            PlayerState loaded;
            string error;
            LoadOutcome outcome = saver.TryLoad(out loaded, out error);

            Assert.AreEqual(LoadOutcome.NoFile, outcome);
            Assert.IsNull(loaded);
            Assert.IsFalse(saver.Exists());
        }

        [Test]
        public void Save_CreatesMissingFolders()
        {
            string nested = Path.Combine(folder, "a", "b", "zapis.json");
            var saver = new FileStateSaver(nested);

            Save(saver, 5);

            Assert.IsTrue(File.Exists(nested));
        }

        [Test]
        public void Save_LeavesNoTemporaryFile()
        {
            var saver = new FileStateSaver(path);

            Save(saver, 1);
            Save(saver, 2);

            Assert.IsFalse(File.Exists(saver.TempPath));
        }

        [Test]
        public void SaveTwice_KeepsPreviousStateAsBackup()
        {
            var saver = new FileStateSaver(path);

            Save(saver, 1);
            Save(saver, 2);

            PlayerState main;
            PlayerState backup;
            string error;
            Assert.IsTrue(SaveCodec.TryDeserialize(File.ReadAllText(path), out main, out error), error);
            Assert.IsTrue(SaveCodec.TryDeserialize(File.ReadAllText(saver.BackupPath), out backup, out error), error);
            Assert.AreEqual(2, main.tokens);
            Assert.AreEqual(1, backup.tokens);
        }

        [Test]
        public void SaveThreeTimes_LoadsTheNewestState()
        {
            var saver = new FileStateSaver(path);
            Save(saver, 1);
            Save(saver, 2);
            Save(saver, 3);

            PlayerState loaded;
            string error;
            saver.TryLoad(out loaded, out error);

            Assert.AreEqual(3, loaded.tokens);
        }

        // --- Uszkodzenia ---

        [Test]
        public void CorruptMainFile_FallsBackToBackup()
        {
            var saver = new FileStateSaver(path);
            Save(saver, 1);
            Save(saver, 2);
            File.WriteAllText(path, "{ uszkodzony plik");

            PlayerState loaded;
            string error;
            LoadOutcome outcome = saver.TryLoad(out loaded, out error);

            Assert.AreEqual(LoadOutcome.RecoveredFromBackup, outcome);
            Assert.AreEqual(1, loaded.tokens);
            Assert.IsFalse(string.IsNullOrEmpty(error));
        }

        [Test]
        public void MissingMainFile_RecoversFromBackup()
        {
            var saver = new FileStateSaver(path);
            Save(saver, 1);
            Save(saver, 2);
            File.Delete(path);

            PlayerState loaded;
            string error;
            LoadOutcome outcome = saver.TryLoad(out loaded, out error);

            Assert.AreEqual(LoadOutcome.RecoveredFromBackup, outcome);
            Assert.AreEqual(1, loaded.tokens);
        }

        [Test]
        public void BothFilesCorrupt_Fails()
        {
            var saver = new FileStateSaver(path);
            File.WriteAllText(path, "nie json");
            File.WriteAllText(saver.BackupPath, "tez nie json");

            PlayerState loaded;
            string error;
            LoadOutcome outcome = saver.TryLoad(out loaded, out error);

            Assert.AreEqual(LoadOutcome.Failed, outcome);
            Assert.IsNull(loaded);
            Assert.IsFalse(string.IsNullOrEmpty(error));
        }

        [Test]
        public void OnlyCorruptMainFile_Fails()
        {
            var saver = new FileStateSaver(path);
            File.WriteAllText(path, "nie json");

            PlayerState loaded;
            string error;
            LoadOutcome outcome = saver.TryLoad(out loaded, out error);

            Assert.AreEqual(LoadOutcome.Failed, outcome);
            Assert.IsNull(loaded);
        }

        [Test]
        public void Quarantine_MovesCorruptFilesAside_AndSavingWorksAgain()
        {
            var saver = new FileStateSaver(path);
            File.WriteAllText(path, "nie json");
            File.WriteAllText(saver.BackupPath, "tez nie json");

            bool moved = saver.QuarantineFiles();

            Assert.IsTrue(moved);
            Assert.IsFalse(File.Exists(path));
            Assert.IsFalse(File.Exists(saver.BackupPath));
            Assert.IsTrue(File.Exists(path + ".uszkodzony"));
            Assert.IsTrue(File.Exists(saver.BackupPath + ".uszkodzony"));
            Assert.IsFalse(saver.Exists());

            Save(saver, 7);
            PlayerState loaded;
            string error;
            Assert.AreEqual(LoadOutcome.Loaded, saver.TryLoad(out loaded, out error));
            Assert.AreEqual(7, loaded.tokens);
            Assert.AreEqual("nie json", File.ReadAllText(path + ".uszkodzony"));
        }

        [Test]
        public void Quarantine_WithNothingToMove_ReturnsFalse()
        {
            var saver = new FileStateSaver(path);

            Assert.IsFalse(saver.QuarantineFiles());
        }

        // --- Błędy zapisu ---

        [Test]
        public void Save_ToUnwritableLocation_ReturnsFalseWithError()
        {
            string blocker = Path.Combine(folder, "to_jest_plik");
            File.WriteAllText(blocker, "x");
            var saver = new FileStateSaver(Path.Combine(blocker, "zapis.json"));

            string error;
            bool ok = saver.TrySave(StateWithTokens(1), out error);

            Assert.IsFalse(ok);
            Assert.IsFalse(string.IsNullOrEmpty(error));
        }

        [Test]
        public void Save_NullState_ReturnsFalseWithError()
        {
            var saver = new FileStateSaver(path);

            string error;
            bool ok = saver.TrySave(null, out error);

            Assert.IsFalse(ok);
            Assert.IsFalse(string.IsNullOrEmpty(error));
            Assert.IsFalse(File.Exists(path));
        }

        // --- Pozostałe ---

        [Test]
        public void Delete_RemovesMainBackupAndTemporaryFiles()
        {
            var saver = new FileStateSaver(path);
            Save(saver, 1);
            Save(saver, 2);
            File.WriteAllText(saver.TempPath, "x");

            saver.Delete();

            Assert.IsFalse(File.Exists(path));
            Assert.IsFalse(File.Exists(saver.BackupPath));
            Assert.IsFalse(File.Exists(saver.TempPath));
            Assert.IsFalse(saver.Exists());
        }

        [Test]
        public void Delete_WithNoFiles_DoesNotThrow()
        {
            var saver = new FileStateSaver(path);

            Assert.DoesNotThrow(() => saver.Delete());
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("  ")]
        public void Constructor_EmptyPath_Throws(string badPath)
        {
            Assert.Throws<ArgumentException>(() => new FileStateSaver(badPath));
        }

        [Test]
        public void DefaultPath_UsesGivenNameOrFallsBackToDefault()
        {
            Assert.AreEqual("moj_zapis.json", Path.GetFileName(FileStateSaver.DefaultPath("moj_zapis.json")));
            Assert.AreEqual(FileStateSaver.DefaultFileName, Path.GetFileName(FileStateSaver.DefaultPath("")));
            Assert.AreEqual(FileStateSaver.DefaultFileName, Path.GetFileName(FileStateSaver.DefaultPath(null)));
        }
    }
}
