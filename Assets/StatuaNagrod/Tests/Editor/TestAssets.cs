using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace StatuaNagrod.Tests
{
    // Tworzy prawdziwe obiekty ScriptableObject tylko na czas testu (nie zapisuje ich w projekcie)
    // i usuwa je w DestroyAll(), które wołamy w [TearDown].
    internal sealed class TestAssets
    {
        private readonly List<UnityEngine.Object> created = new List<UnityEngine.Object>();

        public void DestroyAll()
        {
            foreach (UnityEngine.Object item in created)
            {
                if (item != null)
                    UnityEngine.Object.DestroyImmediate(item);
            }
            created.Clear();
        }

        public RewardDefinition Reward(string id, Rarity rarity, string displayName)
        {
            var reward = ScriptableObject.CreateInstance<RewardDefinition>();
            created.Add(reward);

            var so = new SerializedObject(reward);
            so.FindProperty("id").stringValue = id;
            so.FindProperty("displayName").stringValue = displayName;
            so.FindProperty("rarity").enumValueIndex = (int)rarity;
            so.ApplyModifiedPropertiesWithoutUndo();
            return reward;
        }

        public PoolEntry Entry(RewardDefinition reward, int amount, int weight)
        {
            return new PoolEntry { reward = reward, amount = amount, weight = weight };
        }

        public RewardPool Pool(string displayName, params PoolEntry[] entries)
        {
            var pool = ScriptableObject.CreateInstance<RewardPool>();
            created.Add(pool);

            var so = new SerializedObject(pool);
            so.FindProperty("displayName").stringValue = displayName;
            SerializedProperty list = so.FindProperty("entries");
            list.arraySize = entries.Length;
            for (int i = 0; i < entries.Length; i++)
            {
                SerializedProperty element = list.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("reward").objectReferenceValue = entries[i].reward;
                element.FindPropertyRelative("amount").intValue = entries[i].amount;
                element.FindPropertyRelative("weight").intValue = entries[i].weight;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            return pool;
        }

        public MaterialDrop Drop(RewardDefinition reward, int amount, int strength)
        {
            return new MaterialDrop { reward = reward, amount = amount, strength = strength };
        }

        // Drop z warunkami: mixOnly (tylko w mieszance) i/lub onlyWith (tylko razem z podanymi materiałami).
        public MaterialDrop ConditionalDrop(RewardDefinition reward, int amount, int strength, bool mixOnly,
            params MaterialDefinition[] onlyWith)
        {
            var drop = new MaterialDrop { reward = reward, amount = amount, strength = strength, mixOnly = mixOnly };
            drop.onlyWith.AddRange(onlyWith);
            return drop;
        }

        public MaterialDefinition Material(string id, string displayName, string monsterName, params MaterialDrop[] drops)
        {
            var material = ScriptableObject.CreateInstance<MaterialDefinition>();
            created.Add(material);

            var so = new SerializedObject(material);
            so.FindProperty("id").stringValue = id;
            so.FindProperty("displayName").stringValue = displayName;
            so.FindProperty("monsterName").stringValue = monsterName;
            WriteDrops(so.FindProperty("drops"), drops);
            so.ApplyModifiedPropertiesWithoutUndo();
            return material;
        }

        // Ustawia przyjmowane materiały statuy oraz ustawienia „maks. materiałów” i „losowań na materiał”.
        public void SetMaterials(StatueDefinition statue, MaterialDefinition[] accepted, int maxMaterials, int drawsPerMaterial)
        {
            var so = new SerializedObject(statue);
            SerializedProperty list = so.FindProperty("acceptedMaterials");
            list.arraySize = accepted.Length;
            for (int i = 0; i < accepted.Length; i++)
                list.GetArrayElementAtIndex(i).objectReferenceValue = accepted[i];
            so.FindProperty("maxMaterials").intValue = maxMaterials;
            so.FindProperty("drawsPerMaterial").intValue = drawsPerMaterial;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public void AddCombination(StatueDefinition statue, MaterialDefinition[] materials, params MaterialDrop[] drops)
        {
            var so = new SerializedObject(statue);
            SerializedProperty list = so.FindProperty("manualCombinations");
            int index = list.arraySize;
            list.arraySize = index + 1;
            SerializedProperty element = list.GetArrayElementAtIndex(index);

            SerializedProperty materialList = element.FindPropertyRelative("materials");
            materialList.arraySize = materials.Length;
            for (int i = 0; i < materials.Length; i++)
                materialList.GetArrayElementAtIndex(i).objectReferenceValue = materials[i];

            WriteDrops(element.FindPropertyRelative("drops"), drops);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void WriteDrops(SerializedProperty list, MaterialDrop[] drops)
        {
            list.arraySize = drops.Length;
            for (int i = 0; i < drops.Length; i++)
            {
                SerializedProperty element = list.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("reward").objectReferenceValue = drops[i].reward;
                element.FindPropertyRelative("amount").intValue = drops[i].amount;
                element.FindPropertyRelative("strength").intValue = drops[i].strength;
                element.FindPropertyRelative("mixOnly").boolValue = drops[i].mixOnly;

                SerializedProperty onlyWith = element.FindPropertyRelative("onlyWith");
                int needed = drops[i].onlyWith != null ? drops[i].onlyWith.Count : 0;
                onlyWith.arraySize = needed;
                for (int j = 0; j < needed; j++)
                    onlyWith.GetArrayElementAtIndex(j).objectReferenceValue = drops[i].onlyWith[j];
            }
        }

        // Statua z czterema pustymi slotami pór A-D (tak jak po utworzeniu w Project).
        public StatueDefinition Statue(string id, string displayName, RewardPool basePool)
        {
            var statue = ScriptableObject.CreateInstance<StatueDefinition>();
            created.Add(statue);
            statue.EnsureSeasonSlots();

            var so = new SerializedObject(statue);
            so.FindProperty("id").stringValue = id;
            so.FindProperty("displayName").stringValue = displayName;
            so.FindProperty("basePool").objectReferenceValue = basePool;
            so.ApplyModifiedPropertiesWithoutUndo();
            return statue;
        }

        public SeasonDefinition Season(string id, string displayName, Color color)
        {
            var season = ScriptableObject.CreateInstance<SeasonDefinition>();
            created.Add(season);

            var so = new SerializedObject(season);
            so.FindProperty("id").stringValue = id;
            so.FindProperty("displayName").stringValue = displayName;
            so.FindProperty("color").colorValue = color;
            so.ApplyModifiedPropertiesWithoutUndo();
            return season;
        }

        // Katalog pór z podanymi porami w tej kolejności (null w liście zostaje jako pusty wpis).
        public SeasonCatalog Catalog(params SeasonDefinition[] seasons)
        {
            var catalog = ScriptableObject.CreateInstance<SeasonCatalog>();
            created.Add(catalog);

            var so = new SerializedObject(catalog);
            SerializedProperty list = so.FindProperty("seasons");
            list.arraySize = seasons.Length;
            for (int i = 0; i < seasons.Length; i++)
                list.GetArrayElementAtIndex(i).objectReferenceValue = seasons[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            return catalog;
        }

        public RateUpRule Rule(RewardDefinition reward, int percentPerLevel)
        {
            return new RateUpRule { reward = reward, percentPerLevel = percentPerLevel };
        }

        // Ustawia sekcję „Zwiększona szansa” statuy: włączona lub nie, poziom maksymalny i lista reguł.
        public void SetRateUp(StatueDefinition statue, bool enabled, int maxLevel, params RateUpRule[] rules)
        {
            var so = new SerializedObject(statue);
            SerializedProperty rateUp = so.FindProperty("rateUp");
            rateUp.FindPropertyRelative("enabled").boolValue = enabled;
            rateUp.FindPropertyRelative("maxLevel").intValue = maxLevel;

            SerializedProperty list = rateUp.FindPropertyRelative("rules");
            list.arraySize = rules.Length;
            for (int i = 0; i < rules.Length; i++)
            {
                SerializedProperty element = list.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("reward").objectReferenceValue = rules[i].reward;
                element.FindPropertyRelative("percentPerLevel").intValue = rules[i].percentPerLevel;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // Ustawia ID pory i pulę w slocie o danym numerze (0 = pierwszy slot, domyślnie pora A).
        public void SetSeasonSlot(StatueDefinition statue, int slotIndex, string seasonId, RewardPool pool)
        {
            var so = new SerializedObject(statue);
            SerializedProperty slot = so.FindProperty("seasonPools").GetArrayElementAtIndex(slotIndex);
            slot.FindPropertyRelative("seasonId").stringValue = seasonId;
            slot.FindPropertyRelative("pool").objectReferenceValue = pool;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public BannerExchangeOffer Offer(RewardDefinition reward, int amount, int pointCost)
        {
            return new BannerExchangeOffer { reward = reward, amount = amount, pointCost = pointCost };
        }

        // Baner z podanymi wyróżnionymi nagrodami i ofertami. pool = null oznacza „pula statuy”.
        public BannerDefinition Banner(string id, string displayName, RewardPool pool, RewardDefinition[] featured,
            int sharePercent, params BannerExchangeOffer[] offers)
        {
            var banner = ScriptableObject.CreateInstance<BannerDefinition>();
            created.Add(banner);

            var so = new SerializedObject(banner);
            so.FindProperty("id").stringValue = id;
            so.FindProperty("displayName").stringValue = displayName;
            so.FindProperty("pool").objectReferenceValue = pool;
            so.FindProperty("featuredSharePercent").intValue = sharePercent;

            SerializedProperty featuredList = so.FindProperty("featuredRewards");
            featuredList.arraySize = featured.Length;
            for (int i = 0; i < featured.Length; i++)
                featuredList.GetArrayElementAtIndex(i).objectReferenceValue = featured[i];

            SerializedProperty offerList = so.FindProperty("exchangeOffers");
            offerList.arraySize = offers.Length;
            for (int i = 0; i < offers.Length; i++)
            {
                SerializedProperty element = offerList.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("reward").objectReferenceValue = offers[i].reward;
                element.FindPropertyRelative("amount").intValue = offers[i].amount;
                element.FindPropertyRelative("pointCost").intValue = offers[i].pointCost;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            return banner;
        }

        public void SetBanners(StatueDefinition statue, params BannerDefinition[] banners)
        {
            var so = new SerializedObject(statue);
            SerializedProperty list = so.FindProperty("banners");
            list.arraySize = banners.Length;
            for (int i = 0; i < banners.Length; i++)
                list.GetArrayElementAtIndex(i).objectReferenceValue = banners[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
