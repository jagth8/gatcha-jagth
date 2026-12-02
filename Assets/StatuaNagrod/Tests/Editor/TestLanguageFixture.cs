using NUnit.Framework;
using StatuaNagrod.EditorTools;

namespace StatuaNagrod.Tests
{
    // Testy sprawdzają polskie teksty komunikatów, więc na czas testów język narzędzia jest polski,
    // a po testach wraca ten, który wybrałeś w Studio.
    [SetUpFixture]
    public class TestLanguageFixture
    {
        private EditorLanguage saved;

        [OneTimeSetUp]
        public void UsePolish()
        {
            saved = Loc.Current;
            Loc.Current = EditorLanguage.Polish;
        }

        [OneTimeTearDown]
        public void RestoreLanguage()
        {
            Loc.Current = saved;
        }
    }
}
