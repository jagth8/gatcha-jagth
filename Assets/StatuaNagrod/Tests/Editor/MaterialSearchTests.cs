using System.Collections.Generic;
using NUnit.Framework;
using StatuaNagrod.EditorTools;

namespace StatuaNagrod.Tests
{
    // Wyszukiwanie materiałów w oknie edytora: po nazwie, nazwie potwora i ID.
    public class MaterialSearchTests
    {
        private readonly TestAssets assets = new TestAssets();

        [TearDown]
        public void TearDown()
        {
            assets.DestroyAll();
        }

        private List<MaterialDefinition> Sample()
        {
            return new List<MaterialDefinition>
            {
                assets.Material("material_charm", "Charm", "Wilk"),
                assets.Material("material_luska_smoka", "Amber", "Smok"),
                assets.Material("material_bolt", "Bolt", "Golem")
            };
        }

        [Test]
        public void Filter_EmptyFragment_ReturnsAllSortedByName()
        {
            List<MaterialDefinition> result = MaterialSearch.Filter(Sample(), "");

            Assert.AreEqual(3, result.Count);
            Assert.AreEqual("Amber", result[0].DisplayName);
            Assert.AreEqual("Bolt", result[1].DisplayName);
            Assert.AreEqual("Charm", result[2].DisplayName);
            Assert.AreEqual(3, MaterialSearch.Filter(Sample(), null).Count);
        }

        [Test]
        public void Filter_MatchesMonsterName_CaseInsensitive()
        {
            List<MaterialDefinition> result = MaterialSearch.Filter(Sample(), "smo");

            Assert.AreEqual(1, result.Count);
            Assert.AreEqual("Amber", result[0].DisplayName);
            Assert.AreEqual(1, MaterialSearch.Filter(Sample(), "WILK").Count);
        }

        [Test]
        public void Filter_MatchesId()
        {
            List<MaterialDefinition> result = MaterialSearch.Filter(Sample(), "LUSKA_sm");

            Assert.AreEqual(1, result.Count);
            Assert.AreEqual("material_luska_smoka", result[0].Id);
        }

        [Test]
        public void Filter_NoMatch_ReturnsEmpty()
        {
            List<MaterialDefinition> result = MaterialSearch.Filter(Sample(), "xyz-nie-ma");

            Assert.IsNotNull(result);
            Assert.AreEqual(0, result.Count);
        }

        [Test]
        public void Filter_NullElements_Skipped()
        {
            List<MaterialDefinition> all = Sample();
            all.Insert(1, null);
            all.Add(null);

            List<MaterialDefinition> everything = MaterialSearch.Filter(all, "  ");
            List<MaterialDefinition> filtered = MaterialSearch.Filter(all, "bolt");

            Assert.AreEqual(3, everything.Count);
            Assert.AreEqual(1, filtered.Count);
            Assert.AreEqual("Bolt", filtered[0].DisplayName);
        }
    }
}
