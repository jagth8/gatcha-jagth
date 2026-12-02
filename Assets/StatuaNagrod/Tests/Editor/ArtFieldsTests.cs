using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace StatuaNagrod.Tests
{
    // Własne grafiki w danych: pola są opcjonalne (puste = bez zmian), a ustawione sprite'y wracają przez właściwości.
    public class ArtFieldsTests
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

        private Sprite MakeSprite()
        {
            var texture = new Texture2D(4, 4);
            created.Add(texture);
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
            created.Add(sprite);
            return sprite;
        }

        private T Make<T>() where T : ScriptableObject
        {
            T instance = ScriptableObject.CreateInstance<T>();
            created.Add(instance);
            return instance;
        }

        private static void SetSprite(Object target, string field, Sprite sprite)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).objectReferenceValue = sprite;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        [Test]
        public void NewAssets_HaveNoArtByDefault()
        {
            Assert.IsNull(Make<BannerDefinition>().BannerArt);
            Assert.IsNull(Make<StatueDefinition>().Portrait);
            Assert.IsNull(Make<StatueDefinition>().WindowBackground);
            Assert.IsNull(Make<SeasonDefinition>().Icon);
            Assert.IsNull(Make<RewardPool>().Icon);
        }

        [Test]
        public void Banner_ReturnsAssignedArt()
        {
            var banner = Make<BannerDefinition>();
            Sprite sprite = MakeSprite();
            SetSprite(banner, "bannerArt", sprite);

            Assert.AreSame(sprite, banner.BannerArt);
        }

        [Test]
        public void Statue_ReturnsPortraitAndBackgroundIndependently()
        {
            var statue = Make<StatueDefinition>();
            Sprite portrait = MakeSprite();
            Sprite background = MakeSprite();
            SetSprite(statue, "portrait", portrait);

            Assert.AreSame(portrait, statue.Portrait);
            Assert.IsNull(statue.WindowBackground);

            SetSprite(statue, "windowBackground", background);
            Assert.AreSame(background, statue.WindowBackground);
            Assert.AreSame(portrait, statue.Portrait);
        }

        [Test]
        public void Pool_ReturnsAssignedIcon()
        {
            RewardPool pool = assets.Pool("Pula");
            Sprite sprite = MakeSprite();
            SetSprite(pool, "icon", sprite);

            Assert.AreSame(sprite, pool.Icon);
        }

        // --- Katalog pór ---

        [Test]
        public void SeasonCatalog_IconOf_ReturnsTheIconOfTheMatchingSeason()
        {
            SeasonDefinition spring = assets.Season("A", "Wiosna", Color.green);
            SeasonDefinition summer = assets.Season("B", "Lato", Color.yellow);
            Sprite sprite = MakeSprite();
            SetSprite(spring, "icon", sprite);
            SeasonCatalog catalog = assets.Catalog(spring, summer);

            Assert.AreSame(sprite, catalog.IconOf("A"));
            Assert.IsNull(catalog.IconOf("B"));
        }

        [Test]
        public void SeasonCatalog_IconOf_UnknownOrEmptyId_ReturnsNull()
        {
            SeasonCatalog catalog = assets.Catalog(assets.Season("A", "Wiosna", Color.green));

            Assert.IsNull(catalog.IconOf("zzz"));
            Assert.IsNull(catalog.IconOf(string.Empty));
            Assert.IsNull(catalog.IconOf(null));
        }

        // --- Ramki rzadkości ---

        [Test]
        public void RarityFrameSet_For_ReturnsTheSpriteOfEachRarity()
        {
            var frames = Make<RarityFrameSet>();
            Sprite common = MakeSprite();
            Sprite uncommon = MakeSprite();
            Sprite rare = MakeSprite();
            Sprite legendary = MakeSprite();
            SetSprite(frames, "common", common);
            SetSprite(frames, "uncommon", uncommon);
            SetSprite(frames, "rare", rare);
            SetSprite(frames, "legendary", legendary);

            Assert.AreSame(common, frames.For(Rarity.Common));
            Assert.AreSame(uncommon, frames.For(Rarity.Uncommon));
            Assert.AreSame(rare, frames.For(Rarity.Rare));
            Assert.AreSame(legendary, frames.For(Rarity.Legendary));
        }

        [Test]
        public void RarityFrameSet_MissingSprite_ReturnsNullAndTintIsOffByDefault()
        {
            var frames = Make<RarityFrameSet>();
            SetSprite(frames, "rare", MakeSprite());

            Assert.IsNull(frames.For(Rarity.Common));
            Assert.IsNull(frames.For(Rarity.Legendary));
            Assert.IsFalse(frames.TintWithRarityColor);
        }
    }
}
