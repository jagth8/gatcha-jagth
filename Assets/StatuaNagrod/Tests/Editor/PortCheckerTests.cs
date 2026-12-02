using System.Collections.Generic;
using NUnit.Framework;
using StatuaNagrod.EditorTools;

namespace StatuaNagrod.Tests
{
    // Ocena, czy projekt docelowy ma pakiety i ustawienia potrzebne Statui Nagród.
    public class PortCheckerTests
    {
        private static PortEnvironment Good()
        {
            return new PortEnvironment
            {
                HasInputSystem = true,
                HasUgui = true,
                ActiveInputHandler = 1,
                UnityMajorVersion = 6000
            };
        }

        private static int Count(List<PortFinding> findings, IssueSeverity severity)
        {
            int count = 0;
            foreach (PortFinding finding in findings)
            {
                if (finding.Severity == severity)
                    count++;
            }
            return count;
        }

        [Test]
        public void Check_GoodProject_HasNoFindings()
        {
            Assert.AreEqual(0, PortChecker.Check(Good()).Count);
        }

        [Test]
        public void Check_Null_Throws()
        {
            Assert.Throws<System.ArgumentNullException>(() => PortChecker.Check(null));
        }

        [Test]
        public void Check_MissingInputSystem_IsAnError()
        {
            PortEnvironment environment = Good();
            environment.HasInputSystem = false;

            List<PortFinding> findings = PortChecker.Check(environment);

            Assert.AreEqual(1, findings.Count);
            Assert.AreEqual(IssueSeverity.Error, findings[0].Severity);
            StringAssert.Contains("Input System", findings[0].Message);
        }

        [Test]
        public void Check_MissingUgui_IsAnError()
        {
            PortEnvironment environment = Good();
            environment.HasUgui = false;

            List<PortFinding> findings = PortChecker.Check(environment);

            Assert.AreEqual(1, findings.Count);
            Assert.AreEqual(IssueSeverity.Error, findings[0].Severity);
            StringAssert.Contains("uGUI", findings[0].Message);
        }

        [Test]
        public void Check_OldInputManagerOnly_IsAnError()
        {
            PortEnvironment environment = Good();
            environment.ActiveInputHandler = 0;

            List<PortFinding> findings = PortChecker.Check(environment);

            Assert.AreEqual(1, findings.Count);
            Assert.AreEqual(IssueSeverity.Error, findings[0].Severity);
            StringAssert.Contains("Active Input Handling", findings[0].Message);
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(-1)]
        public void Check_NewOrBothOrUnknownInputHandler_IsFine(int handler)
        {
            PortEnvironment environment = Good();
            environment.ActiveInputHandler = handler;

            Assert.AreEqual(0, PortChecker.Check(environment).Count);
        }

        [Test]
        public void Check_OldInputHandlerWithoutInputSystem_ReportsOnlyTheMissingPackage()
        {
            PortEnvironment environment = Good();
            environment.HasInputSystem = false;
            environment.ActiveInputHandler = 0;

            List<PortFinding> findings = PortChecker.Check(environment);

            Assert.AreEqual(1, findings.Count);
            StringAssert.Contains("Brakuje pakietu Input System", findings[0].Message);
        }

        [Test]
        public void Check_OlderUnity_IsOnlyAWarning()
        {
            PortEnvironment environment = Good();
            environment.UnityMajorVersion = 2022;

            List<PortFinding> findings = PortChecker.Check(environment);

            Assert.AreEqual(1, findings.Count);
            Assert.AreEqual(IssueSeverity.Warning, findings[0].Severity);
            StringAssert.Contains("2022", findings[0].Message);
        }

        [Test]
        public void Check_UnknownUnityVersion_IsNotReported()
        {
            PortEnvironment environment = Good();
            environment.UnityMajorVersion = 0;

            Assert.AreEqual(0, PortChecker.Check(environment).Count);
        }

        [Test]
        public void Check_EverythingWrong_ReportsEveryProblem()
        {
            var environment = new PortEnvironment
            {
                HasInputSystem = false,
                HasUgui = false,
                ActiveInputHandler = 0,
                UnityMajorVersion = 2021
            };

            List<PortFinding> findings = PortChecker.Check(environment);

            Assert.AreEqual(2, Count(findings, IssueSeverity.Error));
            Assert.AreEqual(1, Count(findings, IssueSeverity.Warning));
        }

        [TestCase("6000.6.8f1", 6000)]
        [TestCase("2022.3.10f1", 2022)]
        [TestCase("6000", 6000)]
        [TestCase("  6000.0.1f1 ", 6000)]
        [TestCase("", 0)]
        [TestCase(null, 0)]
        [TestCase("abc.1", 0)]
        [TestCase("-5.1", 0)]
        public void ParseMajorVersion_ReadsTheFirstNumber(string version, int expected)
        {
            Assert.AreEqual(expected, PortChecker.ParseMajorVersion(version));
        }
    }
}
