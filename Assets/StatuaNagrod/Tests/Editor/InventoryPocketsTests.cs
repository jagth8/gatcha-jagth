using System.Collections.Generic;
using NUnit.Framework;

namespace StatuaNagrod.Tests
{
    public class InventoryPocketsTests
    {
        private sealed class Catalog : IInventoryCatalog
        {
            public string MaterialName(string id) { return id; }
            public string SpecialName(string id) { return id; }
            public string TokensName() { return "Żetony"; }
            public IReadOnlyList<KeyValuePair<string, string>> Currencies()
            {
                return new List<KeyValuePair<string, string>> { new KeyValuePair<string, string>("kryszt", "Kryształy") };
            }
        }

        private static List<string> Names(IReadOnlyList<PocketRow> rows)
        {
            var list = new List<string>();
            foreach (var r in rows) list.Add(r.Name);
            return list;
        }

        [Test]
        public void Materialy_SortPoNazwie_IgnorujeWielkoscIPolskieLitery()
        {
            var s = new PlayerState();
            s.AddMaterial("Zebra", 1);
            s.AddMaterial("łuska", 1);
            s.AddMaterial("Lina", 1);
            var rows = InventoryPockets.Build(Pocket.Materials, s, new Catalog(), PocketSort.NameAscending, 0);
            CollectionAssert.AreEqual(new[] { "Lina", "łuska", "Zebra" }, Names(rows));
        }

        [Test]
        public void Materialy_SortPoNazwieMalejaco()
        {
            var s = new PlayerState();
            s.AddMaterial("a", 1);
            s.AddMaterial("b", 1);
            var rows = InventoryPockets.Build(Pocket.Materials, s, new Catalog(), PocketSort.NameDescending, 0);
            CollectionAssert.AreEqual(new[] { "b", "a" }, Names(rows));
        }

        [Test]
        public void Materialy_SortPoIlosci_RemisRozstrzygaNazwa()
        {
            var s = new PlayerState();
            s.AddMaterial("b", 5);
            s.AddMaterial("a", 5);
            s.AddMaterial("c", 9);
            var rows = InventoryPockets.Build(Pocket.Materials, s, new Catalog(), PocketSort.AmountDescending, 0);
            CollectionAssert.AreEqual(new[] { "c", "a", "b" }, Names(rows));
            rows = InventoryPockets.Build(Pocket.Materials, s, new Catalog(), PocketSort.AmountAscending, 0);
            CollectionAssert.AreEqual(new[] { "a", "b", "c" }, Names(rows));
        }

        [Test]
        public void Waluta_PokazujeZetonyIKazdaWalutePrzyZerze()
        {
            var s = new PlayerState();
            s.tokens = 7;
            var rows = InventoryPockets.Build(Pocket.Currency, s, new Catalog(), PocketSort.NameAscending, 0);
            Assert.AreEqual(2, rows.Count);
            Assert.AreEqual("Kryształy", rows[0].Name);
            Assert.AreEqual(0, rows[0].Amount);
            Assert.AreEqual(7, rows[1].Amount);
        }

        [Test]
        public void KluczeEventowe_PomijajaWygasle()
        {
            var s = new PlayerState();
            s.AddEventKey(new EventKeyEntry { keyId = "stary", expiresUtcTicks = 10 });
            s.AddEventKey(new EventKeyEntry { keyId = "nowy", displayName = "Nowy", expiresUtcTicks = 100 });
            var rows = InventoryPockets.Build(Pocket.EventKeys, s, new Catalog(), PocketSort.NameAscending, 50);
            Assert.AreEqual(1, rows.Count);
            Assert.AreEqual("Nowy", rows[0].Name);
        }

        [Test]
        public void PrzedmiotyKluczowe_PokazujaTylkoPosiadane()
        {
            var s = new PlayerState();
            s.AddSpecial("zloty", 2);
            var rows = InventoryPockets.Build(Pocket.KeyItems, s, new Catalog(), PocketSort.NameAscending, 0);
            Assert.AreEqual(1, rows.Count);
            Assert.AreEqual(2, rows[0].Amount);
        }
    }
}
