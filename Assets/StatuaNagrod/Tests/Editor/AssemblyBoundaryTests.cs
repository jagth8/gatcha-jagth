using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace StatuaNagrod.Tests
{
    // Pilnują, żeby kod gry nie zależał od edytora ani od dema. Dzięki temu folder StatuaNagrod da się skopiować
    // do innego projektu, a build gry nie zawiera nic z UnityEditor.
    public class AssemblyBoundaryTests
    {
        [System.Serializable]
        private class AsmdefData
        {
            public string name;
            public string[] references;
            public string[] includePlatforms;
            public string[] excludePlatforms;
        }

        private sealed class Asmdef
        {
            public AsmdefData Data;
            public string Folder;
        }

        private static Dictionary<string, Asmdef> LoadAll()
        {
            var result = new Dictionary<string, Asmdef>();
            foreach (string file in Directory.GetFiles(Application.dataPath, "StatuaNagrod.*.asmdef", SearchOption.AllDirectories))
            {
                AsmdefData data = JsonUtility.FromJson<AsmdefData>(File.ReadAllText(file));
                if (data == null || string.IsNullOrEmpty(data.name))
                    continue;
                result[data.name] = new Asmdef { Data = data, Folder = Path.GetDirectoryName(file) };
            }
            return result;
        }

        private static Asmdef Get(string name)
        {
            Dictionary<string, Asmdef> all = LoadAll();
            Asmdef asmdef;
            if (!all.TryGetValue(name, out asmdef))
                Assert.Fail("Nie znaleziono pliku " + name + ".asmdef pod Assets.");
            return asmdef;
        }

        private static void AssertNoReferenceTo(Asmdef asmdef, params string[] forbiddenParts)
        {
            foreach (string reference in asmdef.Data.references ?? new string[0])
            {
                foreach (string part in forbiddenParts)
                    StringAssert.DoesNotContain(part, reference, asmdef.Data.name + " odwołuje się do " + reference);
            }
        }

        [Test]
        public void AllExpectedAssembliesExist()
        {
            Dictionary<string, Asmdef> all = LoadAll();

            foreach (string name in new[]
            {
                "StatuaNagrod.Runtime", "StatuaNagrod.Gameplay", "StatuaNagrod.Demo",
                "StatuaNagrod.Editor", "StatuaNagrod.Tests"
            })
            {
                Assert.IsTrue(all.ContainsKey(name), "brak " + name + ".asmdef");
            }
        }

        [Test]
        public void Runtime_DependsOnNothing_AndRunsOnEveryPlatform()
        {
            Asmdef runtime = Get("StatuaNagrod.Runtime");

            Assert.AreEqual(0, (runtime.Data.references ?? new string[0]).Length, "Runtime nie może odwoływać się do innych assembly");
            Assert.AreEqual(0, (runtime.Data.includePlatforms ?? new string[0]).Length, "Runtime nie może być ograniczony do platform");
            Assert.AreEqual(0, (runtime.Data.excludePlatforms ?? new string[0]).Length, "Runtime nie może wykluczać platform");
        }

        [Test]
        public void Gameplay_DoesNotDependOnEditorDemoOrTests_AndRunsOnEveryPlatform()
        {
            Asmdef gameplay = Get("StatuaNagrod.Gameplay");

            AssertNoReferenceTo(gameplay, ".Editor", ".Demo", ".Tests");
            Assert.AreEqual(0, (gameplay.Data.includePlatforms ?? new string[0]).Length);
        }

        [Test]
        public void Demo_DoesNotDependOnEditorOrTests_AndRunsOnEveryPlatform()
        {
            Asmdef demo = Get("StatuaNagrod.Demo");

            AssertNoReferenceTo(demo, ".Editor", ".Tests");
            Assert.AreEqual(0, (demo.Data.includePlatforms ?? new string[0]).Length);
        }

        [Test]
        public void Editor_RunsOnlyInTheEditor()
        {
            Asmdef editor = Get("StatuaNagrod.Editor");

            CollectionAssert.Contains(editor.Data.includePlatforms ?? new string[0], "Editor",
                "Assembly Editor musi być ograniczone do platformy Editor, inaczej trafi do buildu gry");
        }

        [Test]
        public void Runtime_DoesNotUseUiOrInputSystem()
        {
            Asmdef runtime = Get("StatuaNagrod.Runtime");

            foreach (string file in Directory.GetFiles(runtime.Folder, "*.cs", SearchOption.AllDirectories))
            {
                string text = File.ReadAllText(file);
                StringAssert.DoesNotContain("UnityEngine.UI", text, Path.GetFileName(file) + " używa UI, a Runtime ma nie zależeć od uGUI");
                StringAssert.DoesNotContain("InputSystem", text, Path.GetFileName(file) + " używa Input System, a Runtime ma nie zależeć od tego pakietu");
            }
        }

        [TestCase("StatuaNagrod.Runtime")]
        [TestCase("StatuaNagrod.Gameplay")]
        [TestCase("StatuaNagrod.Demo")]
        public void GameCode_NeverMentionsUnityEditor(string assemblyName)
        {
            Asmdef asmdef = Get(assemblyName);

            foreach (string file in Directory.GetFiles(asmdef.Folder, "*.cs", SearchOption.AllDirectories))
            {
                string text = File.ReadAllText(file);
                StringAssert.DoesNotContain("UnityEditor", text, Path.GetFileName(file) + " używa UnityEditor, a to kod gry");
            }
        }
    }
}
