namespace StatuaNagrod.Tests
{
    // Dane do testów materiałów. Przykład ze specyfikacji:
    // Łuska Smoka (oko smoka ×1: 30 %, moneta ×100: 70 %) + Kieł Wilka (moneta ×100: 50 %, tęczowa gwiazda ×3: 50 %)
    // daje pulę: moneta 60 %, tęczowa gwiazda 25 %, oko smoka 15 %.
    internal static class MaterialTestData
    {
        public const string LuskaId = "material_luska_smoka";
        public const string KielId = "material_kiel_wilka";
        public const string StatueId = "statue_materialy";

        // strength: siła dropu w setnych (10000 = suwak na 100).
        public static PoolEntrySnapshot Drop(string rewardId, Rarity rarity, int amount, int strength)
        {
            return TestData.Entry(rewardId, rarity, amount, strength);
        }

        public static MaterialSnapshot Mat(string id, string name, params PoolEntrySnapshot[] drops)
        {
            return new MaterialSnapshot(id, name, "Potwór " + name, drops);
        }

        // Materiał z warunkami dropów (rules w tej samej kolejności co drops).
        public static MaterialSnapshot MatR(string id, string name, DropRule[] rules, params PoolEntrySnapshot[] drops)
        {
            return new MaterialSnapshot(id, name, "Potwór " + name, drops, rules);
        }

        public static MaterialSnapshot LuskaSmoka()
        {
            return Mat(LuskaId, "Łuska Smoka",
                Drop("reward_dragon_eye", Rarity.Rare, 1, 3000),
                Drop("reward_coin", Rarity.Common, 100, 7000));
        }

        public static MaterialSnapshot KielWilka()
        {
            return Mat(KielId, "Kieł Wilka",
                Drop("reward_coin", Rarity.Common, 100, 5000),
                Drop("reward_rainbow_star", Rarity.Legendary, 3, 5000));
        }

        public static CombinationSnapshot Combo(string[] materialIds, params PoolEntrySnapshot[] drops)
        {
            return new CombinationSnapshot(materialIds, drops);
        }

        public static MaterialConfig Config(int max, int draws, MaterialSnapshot[] materials,
            CombinationSnapshot[] combinations = null)
        {
            return new MaterialConfig(StatueId, "Statua materiałów", max, draws, materials,
                combinations ?? new CombinationSnapshot[0]);
        }

        // Konfiguracja ze specyfikacji: dwa materiały, maks. 5, jedno losowanie na materiał.
        public static MaterialConfig Standard()
        {
            return Config(5, 1, new[] { LuskaSmoka(), KielWilka() });
        }

        public static string[] Ids(params string[] ids)
        {
            return ids;
        }

        // Gracz ma po 5 sztuk obu materiałów ze specyfikacji.
        public static PlayerState Stocked(int luska = 5, int kiel = 5)
        {
            var state = new PlayerState();
            state.AddMaterial(LuskaId, luska);
            state.AddMaterial(KielId, kiel);
            return state;
        }
    }
}
