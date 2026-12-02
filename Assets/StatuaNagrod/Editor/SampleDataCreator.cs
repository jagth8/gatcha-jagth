using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace StatuaNagrod.EditorTools
{
    // Tworzy przykładowe dane w Assets/_Game/Data/StatuaNagrod.
    // Istniejących plików nie nadpisuje, więc Twoje zmiany w Inspectorze są bezpieczne.
    public static class SampleDataCreator
    {
        private const string Root = "Assets/_Game/Data/StatuaNagrod";
        private const string RewardsFolder = Root + "/Rewards";
        private const string PoolsFolder = Root + "/Pools";
        private const string StatuesFolder = Root + "/Statues";
        private const string MaterialsFolder = Root + "/Materials";
        private const string SeasonsFolder = Root + "/Seasons";
        private const string BannersFolder = Root + "/Banners";

        [MenuItem("Tools/Statua Nagród/Utwórz przykładowe dane")]
        public static void Create()
        {
            EnsureFolder(RewardsFolder);
            EnsureFolder(PoolsFolder);
            EnsureFolder(StatuesFolder);
            EnsureFolder(MaterialsFolder);
            EnsureFolder(SeasonsFolder);
            EnsureFolder(BannersFolder);

            var log = new List<string>();

            var coin = CreateReward("Nagroda_Moneta", "reward_coin", "Moneta", Rarity.Common, log);
            var candy = CreateReward("Nagroda_Cukierek", "reward_candy", "Cukierek", Rarity.Uncommon, log);
            var dye = CreateReward("Nagroda_RzadkiBarwnik", "reward_rare_dye", "Rzadki barwnik", Rarity.Rare, log);

            var pool = LoadOrCreate<RewardPool>(PoolsFolder, "Pula_Testowa_Podstawowa", log, so =>
            {
                so.FindProperty("displayName").stringValue = "Pula testowa";
                var entries = so.FindProperty("entries");
                entries.arraySize = 3;
                SetEntry(entries.GetArrayElementAtIndex(0), coin, 5, 70);
                SetEntry(entries.GetArrayElementAtIndex(1), candy, 1, 25);
                SetEntry(entries.GetArrayElementAtIndex(2), dye, 1, 5);
            });

            var statue = LoadOrCreate<StatueDefinition>(StatuesFolder, "Statua_Testowa", log, so =>
            {
                so.FindProperty("id").stringValue = "statue_testowa";
                so.FindProperty("displayName").stringValue = "Statua testowa";
                so.FindProperty("basePool").objectReferenceValue = pool;

                // Zwiększona szansa: każdy poziom podbija wagę rzadkiego barwnika o 25 %. Poziom 0 = bez zmian.
                SerializedProperty rateUp = so.FindProperty("rateUp");
                rateUp.FindPropertyRelative("enabled").boolValue = true;
                rateUp.FindPropertyRelative("levelName").stringValue = string.Empty;
                rateUp.FindPropertyRelative("maxLevel").intValue = 10;
                SerializedProperty rules = rateUp.FindPropertyRelative("rules");
                rules.arraySize = 1;
                SerializedProperty rule = rules.GetArrayElementAtIndex(0);
                rule.FindPropertyRelative("reward").objectReferenceValue = dye;
                rule.FindPropertyRelative("percentPerLevel").intValue = 25;
            }, prepare: s => s.EnsureSeasonSlots());

            // Baner z wyróżnionym barwnikiem (50 % szansy „rzadkiej lub lepszej” + gwarancja 50/50), punktami i jedną ofertą wymiany.
            // Podpinamy go do statuy tylko wtedy, gdy sami go tworzymy, żeby nie ruszać Twoich zmian w istniejącej statui.
            bool bannerIsNew = AssetDatabase.LoadAssetAtPath<BannerDefinition>(BannersFolder + "/Banner_Testowy.asset") == null;
            var banner = LoadOrCreate<BannerDefinition>(BannersFolder, "Banner_Testowy", log, so =>
            {
                so.FindProperty("id").stringValue = "banner_testowy";
                so.FindProperty("displayName").stringValue = "Baner barwnika";
                var featured = so.FindProperty("featuredRewards");
                featured.arraySize = 1;
                featured.GetArrayElementAtIndex(0).objectReferenceValue = dye;
                so.FindProperty("featuredSharePercent").intValue = 50;
                so.FindProperty("pointsPerPull").intValue = 1;
                var offers = so.FindProperty("exchangeOffers");
                offers.arraySize = 1;
                SerializedProperty offer = offers.GetArrayElementAtIndex(0);
                offer.FindPropertyRelative("reward").objectReferenceValue = dye;
                offer.FindPropertyRelative("amount").intValue = 1;
                offer.FindPropertyRelative("pointCost").intValue = 10;
            });
            if (bannerIsNew)
                AddBanner(statue, banner);

            // Materiały z potworów: przykład ze specyfikacji (Łuska Smoka + Kieł Wilka daje 60 % monet, 25 % tęczowych gwiazd, 15 % oka smoka).
            var dragonEye = CreateReward("Nagroda_OkoSmoka", "reward_dragon_eye", "Oko smoka", Rarity.Rare, log);
            var rainbowStar = CreateReward("Nagroda_TeczowaGwiazda", "reward_rainbow_star", "Tęczowa gwiazda", Rarity.Legendary, log);

            var dragonScale = LoadOrCreate<MaterialDefinition>(MaterialsFolder, "Material_LuskaSmoka", log, so =>
            {
                so.FindProperty("id").stringValue = "material_luska_smoka";
                so.FindProperty("displayName").stringValue = "Łuska Smoka";
                so.FindProperty("monsterName").stringValue = "Smok";
                var drops = so.FindProperty("drops");
                drops.arraySize = 2;
                SetDrop(drops.GetArrayElementAtIndex(0), dragonEye, 1, 3000);
                SetDrop(drops.GetArrayElementAtIndex(1), coin, 100, 7000);
            });

            var wolfFang = LoadOrCreate<MaterialDefinition>(MaterialsFolder, "Material_KielWilka", log, so =>
            {
                so.FindProperty("id").stringValue = "material_kiel_wilka";
                so.FindProperty("displayName").stringValue = "Kieł Wilka";
                so.FindProperty("monsterName").stringValue = "Wilk";
                var drops = so.FindProperty("drops");
                drops.arraySize = 2;
                SetDrop(drops.GetArrayElementAtIndex(0), coin, 100, 5000);
                SetDrop(drops.GetArrayElementAtIndex(1), rainbowStar, 3, 5000);
            });

            LoadOrCreate<StatueDefinition>(StatuesFolder, "Statua_Materialow", log, so =>
            {
                so.FindProperty("id").stringValue = "statue_materialy";
                so.FindProperty("displayName").stringValue = "Statua materiałów";
                so.FindProperty("basePool").objectReferenceValue = pool;
                var accepted = so.FindProperty("acceptedMaterials");
                accepted.arraySize = 2;
                accepted.GetArrayElementAtIndex(0).objectReferenceValue = dragonScale;
                accepted.GetArrayElementAtIndex(1).objectReferenceValue = wolfFang;
                so.FindProperty("maxMaterials").intValue = StatueDefinition.MaxMaterialsLimit;
                so.FindProperty("drawsPerMaterial").intValue = 1;
            }, prepare: s => s.EnsureSeasonSlots());

            CreateSeasons(log);

            AssetDatabase.SaveAssets();
            Selection.activeObject = statue;
            EditorGUIUtility.PingObject(statue);

            Debug.Log(Loc.F("Statua Nagród: przykładowe dane gotowe w {0}\n{1}", Root, string.Join("\n", log)));
        }

        private static void AddBanner(StatueDefinition statue, BannerDefinition banner)
        {
            var so = new SerializedObject(statue);
            SerializedProperty banners = so.FindProperty("banners");
            for (int i = 0; i < banners.arraySize; i++)
            {
                if (banners.GetArrayElementAtIndex(i).objectReferenceValue == banner)
                    return;
            }

            banners.arraySize++;
            banners.GetArrayElementAtIndex(banners.arraySize - 1).objectReferenceValue = banner;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(statue);
        }

        // Cztery tymczasowe pory A-D (zmień nazwy, opisy i kolory w Inspectorze) i katalog, który je zbiera.
        private static void CreateSeasons(List<string> log)
        {
            SeasonDefinition a = CreateSeason("Pora_A", "A", new Color(1.00f, 0.45f, 0.30f), log);
            SeasonDefinition b = CreateSeason("Pora_B", "B", new Color(0.75f, 0.85f, 0.30f), log);
            SeasonDefinition c = CreateSeason("Pora_C", "C", new Color(0.30f, 0.70f, 0.95f), log);
            SeasonDefinition d = CreateSeason("Pora_D", "D", new Color(0.65f, 0.45f, 0.90f), log);

            LoadOrCreate<SeasonCatalog>(SeasonsFolder, "Katalog_Por", log, so =>
            {
                SerializedProperty list = so.FindProperty("seasons");
                var ordered = new[] { a, b, c, d };
                list.arraySize = ordered.Length;
                for (int i = 0; i < ordered.Length; i++)
                    list.GetArrayElementAtIndex(i).objectReferenceValue = ordered[i];
            });
        }

        private static SeasonDefinition CreateSeason(string fileName, string id, Color color, List<string> log)
        {
            return LoadOrCreate<SeasonDefinition>(SeasonsFolder, fileName, log, so =>
            {
                so.FindProperty("id").stringValue = id;
                so.FindProperty("displayName").stringValue = "Pora " + id;
                so.FindProperty("description").stringValue = "Tymczasowa nazwa i opis. Wpisz własne w Inspectorze.";
                so.FindProperty("color").colorValue = color;
            });
        }

        private static RewardDefinition CreateReward(string fileName, string id, string displayName, Rarity rarity, List<string> log)
        {
            return LoadOrCreate<RewardDefinition>(RewardsFolder, fileName, log, so =>
            {
                so.FindProperty("id").stringValue = id;
                so.FindProperty("displayName").stringValue = displayName;
                // Numery rzadkości w enum są po kolei od 0, więc indeks = wartość.
                so.FindProperty("rarity").enumValueIndex = (int)rarity;
            });
        }

        private static void SetEntry(SerializedProperty entry, RewardDefinition reward, int amount, int weight)
        {
            entry.FindPropertyRelative("reward").objectReferenceValue = reward;
            entry.FindPropertyRelative("amount").intValue = amount;
            entry.FindPropertyRelative("weight").intValue = weight;
        }

        private static void SetDrop(SerializedProperty drop, RewardDefinition reward, int amount, int strength)
        {
            drop.FindPropertyRelative("reward").objectReferenceValue = reward;
            drop.FindPropertyRelative("amount").intValue = amount;
            drop.FindPropertyRelative("strength").intValue = strength;
        }

        // Wczytuje asset, a jeśli go nie ma, tworzy go. Nowy asset jest wypełniany PRZED zapisem na dysk,
        // dzięki czemu w Console nie pojawiają się ostrzeżenia o pustych polach.
        private static T LoadOrCreate<T>(string folder, string fileName, List<string> log,
            Action<SerializedObject> fill, Action<T> prepare = null) where T : ScriptableObject
        {
            string path = folder + "/" + fileName + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null)
            {
                log.Add(Loc.F("pominięto (już istnieje): {0}", path));
                return existing;
            }

            var instance = ScriptableObject.CreateInstance<T>();
            prepare?.Invoke(instance);

            var so = new SerializedObject(instance);
            fill(so);
            so.ApplyModifiedPropertiesWithoutUndo();

            AssetDatabase.CreateAsset(instance, path);
            log.Add(Loc.F("utworzono: {0}", path));
            return instance;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;

            int slash = path.LastIndexOf('/');
            string parent = path.Substring(0, slash);
            string child = path.Substring(slash + 1);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, child);
        }
    }
}
