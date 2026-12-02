using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using StatuaNagrod.EditorTools;

namespace StatuaNagrod.Tests
{
    // Zakładka „Grafiki” w Studio: zbieranie miejsc na własne obrazki (statua, bannery, pory, pule, nagrody, materiały).
    public class StudioArtSlotsTests
    {
        private readonly TestAssets assets = new TestAssets();
        private readonly List<Object> created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            assets.DestroyAll();
            foreach (Object item in created)
            {
                if (item != null)
                    Object.DestroyImmediate(item);
            }
            created.Clear();
        }

        private static int Count(List<ArtSlot> slots, ArtGroup group)
        {
            return slots.Count(slot => slot.Group == group);
        }

        private static List<string> Labels(List<ArtSlot> slots, ArtGroup group)
        {
            return slots.Where(slot => slot.Group == group).Select(slot => slot.Label).ToList();
        }

        [Test]
        public void Collect_NothingGiven_ReturnsNoSlots()
        {
            List<ArtSlot> slots = StudioArtSlots.Collect(null, null, null);

            Assert.AreEqual(0, slots.Count);
        }

        [Test]
        public void Collect_Statue_StartsWithPortraitAndBackground()
        {
            StatueDefinition statue = assets.Statue("s", "Statua", null);

            List<ArtSlot> slots = StudioArtSlots.Collect(statue, null, null);

            Assert.AreEqual(2, slots.Count);
            Assert.AreEqual("portrait", slots[0].Property);
            Assert.AreEqual("windowBackground", slots[1].Property);
            Assert.AreSame(statue, slots[0].Owner);
        }

        [Test]
        public void Collect_FullSetup_ListsEveryGroup()
        {
            RewardDefinition coin = assets.Reward("coin", Rarity.Common, "Moneta");
            RewardDefinition gem = assets.Reward("gem", Rarity.Rare, "Klejnot");
            RewardDefinition crown = assets.Reward("crown", Rarity.Legendary, "Korona");
            RewardDefinition shop = assets.Reward("shop", Rarity.Rare, "Nagroda ze sklepu");
            RewardPool basePool = assets.Pool("Pula podstawowa", assets.Entry(coin, 1, 10), assets.Entry(gem, 1, 2));
            RewardPool bannerPool = assets.Pool("Pula banera", assets.Entry(crown, 1, 1));
            StatueDefinition statue = assets.Statue("s", "Statua", basePool);
            BannerDefinition banner = assets.Banner("b", "Baner", bannerPool, new[] { crown }, 50,
                assets.Offer(shop, 1, 100));
            assets.SetBanners(statue, banner);
            SeasonDefinition spring = assets.Season("A", "Wiosna", Color.green);
            SeasonDefinition summer = assets.Season("B", "Lato", Color.yellow);
            SeasonCatalog catalog = assets.Catalog(spring, summer);
            MaterialDefinition scale = assets.Material("scale", "Łuska", "Smok");

            List<ArtSlot> slots = StudioArtSlots.Collect(statue, catalog, new[] { scale });

            Assert.AreEqual(2, Count(slots, ArtGroup.Statue));
            Assert.AreEqual(1, Count(slots, ArtGroup.Banner));
            Assert.AreEqual(2, Count(slots, ArtGroup.Season));
            Assert.AreEqual(2, Count(slots, ArtGroup.Pool));
            Assert.AreEqual(4, Count(slots, ArtGroup.Reward));
            Assert.AreEqual(1, Count(slots, ArtGroup.Material));
        }

        [Test]
        public void Collect_SamePoolAndRewardUsedTwice_AppearsOnce()
        {
            RewardDefinition coin = assets.Reward("coin", Rarity.Common, "Moneta");
            RewardPool basePool = assets.Pool("Pula", assets.Entry(coin, 1, 10));
            StatueDefinition statue = assets.Statue("s", "Statua", basePool);
            BannerDefinition banner = assets.Banner("b", "Baner", basePool, new[] { coin }, 50,
                assets.Offer(coin, 1, 100));
            assets.SetBanners(statue, banner, banner);

            List<ArtSlot> slots = StudioArtSlots.Collect(statue, null, null);

            Assert.AreEqual(1, Count(slots, ArtGroup.Banner));
            Assert.AreEqual(1, Count(slots, ArtGroup.Pool));
            Assert.AreEqual(1, Count(slots, ArtGroup.Reward));
        }

        [Test]
        public void Collect_Rewards_AreSortedByNameIgnoringCase()
        {
            RewardDefinition b = assets.Reward("b", Rarity.Common, "banan");
            RewardDefinition a = assets.Reward("a", Rarity.Common, "Ananas");
            RewardDefinition c = assets.Reward("c", Rarity.Common, "Czereśnia");
            RewardPool pool = assets.Pool("Pula", assets.Entry(b, 1, 1), assets.Entry(c, 1, 1), assets.Entry(a, 1, 1));
            StatueDefinition statue = assets.Statue("s", "Statua", pool);

            List<string> labels = Labels(StudioArtSlots.Collect(statue, null, null), ArtGroup.Reward);

            CollectionAssert.AreEqual(new[] { "Ananas", "banan", "Czereśnia" }, labels);
        }

        [Test]
        public void Collect_Seasons_KeepCatalogOrderAndShowId()
        {
            SeasonDefinition summer = assets.Season("B", "Lato", Color.yellow);
            SeasonDefinition spring = assets.Season("A", "Wiosna", Color.green);
            SeasonCatalog catalog = assets.Catalog(summer, spring);

            List<string> labels = Labels(StudioArtSlots.Collect(null, catalog, null), ArtGroup.Season);

            CollectionAssert.AreEqual(new[] { "Lato (B)", "Wiosna (A)" }, labels);
        }

        [Test]
        public void Collect_GroupsComeInFixedOrder()
        {
            RewardDefinition coin = assets.Reward("coin", Rarity.Common, "Moneta");
            RewardPool pool = assets.Pool("Pula", assets.Entry(coin, 1, 1));
            StatueDefinition statue = assets.Statue("s", "Statua", pool);
            assets.SetBanners(statue, assets.Banner("b", "Baner", null, new RewardDefinition[0], 0));
            SeasonCatalog catalog = assets.Catalog(assets.Season("A", "Wiosna", Color.green));
            MaterialDefinition material = assets.Material("m", "Materiał", "Potwór");

            List<ArtSlot> slots = StudioArtSlots.Collect(statue, catalog, new[] { material });
            var groups = slots.Select(slot => (int)slot.Group).ToList();

            var sorted = new List<int>(groups);
            sorted.Sort();
            CollectionAssert.AreEqual(sorted, groups);
        }

        [Test]
        public void Collect_EverySlotPointsAtARealSpriteField()
        {
            RewardDefinition coin = assets.Reward("coin", Rarity.Common, "Moneta");
            RewardPool pool = assets.Pool("Pula", assets.Entry(coin, 1, 1));
            StatueDefinition statue = assets.Statue("s", "Statua", pool);
            assets.SetBanners(statue, assets.Banner("b", "Baner", pool, new[] { coin }, 50));
            SeasonCatalog catalog = assets.Catalog(assets.Season("A", "Wiosna", Color.green));
            MaterialDefinition material = assets.Material("m", "Materiał", "Potwór");

            List<ArtSlot> slots = StudioArtSlots.Collect(statue, catalog, new[] { material });

            // Statua 2 (portret, tło) + baner + pora + pula + nagroda + materiał.
            Assert.AreEqual(7, slots.Count);
            foreach (ArtSlot slot in slots)
            {
                var so = new SerializedObject(slot.Owner);
                SerializedProperty property = so.FindProperty(slot.Property);
                Assert.IsNotNull(property, slot.Group + ": brak pola " + slot.Property);
                Assert.AreEqual(SerializedPropertyType.ObjectReference, property.propertyType, slot.Group + "/" + slot.Property);
                Assert.IsFalse(string.IsNullOrEmpty(slot.Label), "pusty podpis: " + slot.Group);
                Assert.IsFalse(string.IsNullOrEmpty(slot.Tooltip), "pusta podpowiedź: " + slot.Group);
                so.Dispose();
            }
        }

        [Test]
        public void RarityFrameSet_HasTheFieldsTheTabEdits()
        {
            var frames = ScriptableObject.CreateInstance<RarityFrameSet>();
            created.Add(frames);
            var so = new SerializedObject(frames);

            foreach (string name in new[] { "common", "uncommon", "rare", "legendary" })
            {
                SerializedProperty property = so.FindProperty(name);
                Assert.IsNotNull(property, name);
                Assert.AreEqual(SerializedPropertyType.ObjectReference, property.propertyType, name);
            }

            SerializedProperty tint = so.FindProperty("tintWithRarityColor");
            Assert.IsNotNull(tint);
            Assert.AreEqual(SerializedPropertyType.Boolean, tint.propertyType);
        }

        [Test]
        public void Matches_EmptySearch_MatchesEverything()
        {
            var slot = new ArtSlot { Label = "Moneta" };

            Assert.IsTrue(StudioArtSlots.Matches(slot, string.Empty));
            Assert.IsTrue(StudioArtSlots.Matches(slot, null));
            Assert.IsTrue(StudioArtSlots.Matches(slot, "   "));
        }

        [Test]
        public void Matches_FragmentIgnoresCase_AndRejectsOthers()
        {
            var slot = new ArtSlot { Label = "Łuska Smoka" };

            Assert.IsTrue(StudioArtSlots.Matches(slot, "smok"));
            Assert.IsTrue(StudioArtSlots.Matches(slot, "ŁUSKA"));
            Assert.IsFalse(StudioArtSlots.Matches(slot, "wilk"));
            Assert.IsFalse(StudioArtSlots.Matches(null, "smok"));
        }
    }
}
