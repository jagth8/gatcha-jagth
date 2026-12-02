using System;
using System.Collections.Generic;

namespace StatuaNagrod
{
    // Zamienia ustawienia materiałów statuy (ScriptableObject) na migawkę MaterialConfig.
    public static class MaterialConfigFactory
    {
        public static MaterialConfig FromStatue(StatueDefinition statue)
        {
            return FromStatue(statue, PullModifiers.None);
        }

        // Z mnożnikiem ilości od gry (np. ×10): ilość każdej nagrody z materiałów jest pomnożona.
        // Poziom Ognika nie działa na materiały (ich „waga” to siła dropu, nie szansa nagrody w puli).
        public static MaterialConfig FromStatue(StatueDefinition statue, PullModifiers modifiers)
        {
            if (statue == null)
                throw new ArgumentNullException("statue");

            int multiplier = modifiers != null ? modifiers.QuantityMultiplier : 1;

            var materials = new List<MaterialSnapshot>();
            var seenIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (MaterialDefinition material in statue.AcceptedMaterials)
            {
                if (material == null)
                    continue;

                // Ten sam materiał (albo dwa z tym samym ID) liczymy raz: wygrywa pierwszy.
                string id = material.Id ?? string.Empty;
                if (!seenIds.Add(id))
                    continue;

                materials.Add(new MaterialSnapshot(id, material.DisplayName, material.MonsterName,
                    MapDrops(material.Drops, multiplier), MapRules(material.Drops)));
            }

            var combinations = new List<CombinationSnapshot>();
            foreach (MaterialCombination combination in statue.ManualCombinations)
            {
                if (combination == null)
                    continue;

                var ids = new List<string>();
                if (combination.materials != null)
                {
                    foreach (MaterialDefinition material in combination.materials)
                    {
                        if (material != null)
                            ids.Add(material.Id ?? string.Empty);
                    }
                }

                combinations.Add(new CombinationSnapshot(ids, MapDrops(combination.drops, multiplier)));
            }

            return new MaterialConfig(statue.Id, statue.DisplayName, statue.MaxMaterials, statue.DrawsPerMaterial,
                materials, combinations, statue.MaxPieces);
        }

        // Warunki dropów („tylko w mieszance”, „tylko razem z”), w tej samej kolejności co MapDrops.
        // Pusty element listy (null) jest pomijany tak jak w MapDrops, więc indeksy się zgadzają.
        private static List<DropRule> MapRules(IReadOnlyList<MaterialDrop> drops)
        {
            var result = new List<DropRule>();
            if (drops == null)
                return result;

            foreach (MaterialDrop drop in drops)
            {
                if (drop == null)
                    continue;

                var ids = new List<string>();
                if (drop.onlyWith != null)
                {
                    foreach (MaterialDefinition other in drop.onlyWith)
                    {
                        if (other != null && !string.IsNullOrEmpty(other.Id))
                            ids.Add(other.Id);
                    }
                }
                result.Add(new DropRule(drop.mixOnly, ids));
            }
            return result;
        }

        // Drop bez przypisanej nagrody dostaje puste ID i nazwę „(brak nagrody)”, tak jak w PullConfigFactory.
        private static List<PoolEntrySnapshot> MapDrops(IReadOnlyList<MaterialDrop> drops, int multiplier)
        {
            var result = new List<PoolEntrySnapshot>();
            if (drops == null)
                return result;

            foreach (MaterialDrop drop in drops)
            {
                if (drop == null)
                    continue;

                RewardDefinition reward = drop.reward;
                result.Add(new PoolEntrySnapshot(
                    reward != null ? reward.Id : string.Empty,
                    reward != null ? reward.DisplayName : "(brak nagrody)",
                    reward != null ? reward.Rarity : Rarity.Common,
                    RateUpMath.ScaleAmount(drop.amount, multiplier),
                    drop.strength));
            }
            return result;
        }
    }
}
