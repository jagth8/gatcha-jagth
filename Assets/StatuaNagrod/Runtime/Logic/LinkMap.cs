using System;
using System.Collections.Generic;

namespace StatuaNagrod
{
    // Dane do mapy powiązań. To „zdjęcie” projektu bez obiektów Unity: okno edytora wypełnia je z assetów,
    // a Key to dowolny tekst (np. ścieżka assetu), po którym okno odnajdzie asset do przycisku „Pokaż w Project”.
    public sealed class LinkReward
    {
        public LinkReward(string key, string name, Rarity rarity)
        {
            Key = key ?? string.Empty;
            Name = name ?? string.Empty;
            Rarity = rarity;
        }

        public string Key { get; }
        public string Name { get; }
        public Rarity Rarity { get; }
    }

    public sealed class LinkPool
    {
        public LinkPool(string key, string name, IEnumerable<string> rewardKeys)
        {
            Key = key ?? string.Empty;
            Name = name ?? string.Empty;
            RewardKeys = new List<string>(rewardKeys ?? new string[0]);
        }

        public string Key { get; }
        public string Name { get; }
        public IReadOnlyList<string> RewardKeys { get; }
    }

    // Pula użyta przez statuę. Season puste = pula podstawowa.
    public sealed class LinkPoolUse
    {
        public LinkPoolUse(string poolKey, string season)
        {
            PoolKey = poolKey ?? string.Empty;
            Season = season ?? string.Empty;
        }

        public string PoolKey { get; }
        public string Season { get; }
    }

    public sealed class LinkStatue
    {
        public LinkStatue(string key, string name, IEnumerable<LinkPoolUse> pools, IEnumerable<string> acceptedMaterialKeys,
            IEnumerable<string> combinationRewardKeys)
        {
            Key = key ?? string.Empty;
            Name = name ?? string.Empty;
            Pools = new List<LinkPoolUse>(pools ?? new LinkPoolUse[0]);
            AcceptedMaterialKeys = new List<string>(acceptedMaterialKeys ?? new string[0]);
            CombinationRewardKeys = new List<string>(combinationRewardKeys ?? new string[0]);
        }

        public string Key { get; }
        public string Name { get; }
        public IReadOnlyList<LinkPoolUse> Pools { get; }
        public IReadOnlyList<string> AcceptedMaterialKeys { get; }

        // Nagrody z ręcznych kombinacji materiałów tej statuy.
        public IReadOnlyList<string> CombinationRewardKeys { get; }
    }

    public sealed class LinkMaterial
    {
        public LinkMaterial(string key, string name, string monsterName, IEnumerable<string> dropRewardKeys)
        {
            Key = key ?? string.Empty;
            Name = name ?? string.Empty;
            MonsterName = (monsterName ?? string.Empty).Trim();
            DropRewardKeys = new List<string>(dropRewardKeys ?? new string[0]);
        }

        public string Key { get; }
        public string Name { get; }
        public string MonsterName { get; }
        public IReadOnlyList<string> DropRewardKeys { get; }
    }

    public sealed class LinkInput
    {
        public List<LinkReward> Rewards { get; } = new List<LinkReward>();
        public List<LinkPool> Pools { get; } = new List<LinkPool>();
        public List<LinkStatue> Statues { get; } = new List<LinkStatue>();
        public List<LinkMaterial> Materials { get; } = new List<LinkMaterial>();
    }

    public enum LinkUsageKind
    {
        Pool = 0,
        MaterialDrop = 1,
        Combination = 2
    }

    // Jedno miejsce, w którym występuje nagroda.
    public sealed class LinkUsage
    {
        public LinkUsage(LinkUsageKind kind, string sourceKey, string text)
        {
            Kind = kind;
            SourceKey = sourceKey ?? string.Empty;
            Text = text ?? string.Empty;
        }

        public LinkUsageKind Kind { get; }

        // Klucz assetu, który można pokazać w Project (pula, materiał albo statua).
        public string SourceKey { get; }

        public string Text { get; }
    }

    public enum LinkProblemKind
    {
        RewardUnused = 0,
        PoolUnused = 1,
        MaterialNotAccepted = 2,
        MaterialNoMonster = 3,
        MaterialNoDrops = 4,
        StatueNoPool = 5
    }

    public sealed class LinkProblem
    {
        public LinkProblem(LinkProblemKind kind, string key, string message)
        {
            Kind = kind;
            Key = key ?? string.Empty;
            Message = message ?? string.Empty;
        }

        public LinkProblemKind Kind { get; }

        // Klucz assetu z problemem (nagroda, pula, materiał albo statua).
        public string Key { get; }

        public string Message { get; }
    }

    // Materiały jednego potwora (do widoku „potwór → materiały”).
    public sealed class LinkMonsterGroup
    {
        public LinkMonsterGroup(string monsterName, IReadOnlyList<LinkMaterial> materials)
        {
            MonsterName = monsterName ?? string.Empty;
            Materials = materials;
        }

        // Puste, gdy materiały nie mają przypisanego potwora.
        public string MonsterName { get; }
        public IReadOnlyList<LinkMaterial> Materials { get; }
    }

    public sealed class LinkMapResult
    {
        internal LinkMapResult(Dictionary<string, List<LinkUsage>> usages, List<LinkProblem> problems,
            List<LinkMonsterGroup> monsters)
        {
            RewardUsages = usages;
            Problems = problems;
            Monsters = monsters;
        }

        // Dla klucza nagrody: gdzie ta nagroda występuje. Każda nagroda z wejścia ma wpis (może pusty).
        public IReadOnlyDictionary<string, List<LinkUsage>> RewardUsages { get; }

        public IReadOnlyList<LinkProblem> Problems { get; }

        public IReadOnlyList<LinkMonsterGroup> Monsters { get; }

        public IReadOnlyList<LinkUsage> UsagesOf(string rewardKey)
        {
            List<LinkUsage> list;
            if (rewardKey != null && RewardUsages.TryGetValue(rewardKey, out list))
                return list;
            return new LinkUsage[0];
        }
    }

    // Buduje mapę powiązań: gdzie występuje każda nagroda (pule, dropy materiałów, ręczne kombinacje),
    // które materiały i potwory są połączone i co wisi w powietrzu (nagroda bez miejsca, pula bez statuy itd.).
    public static class LinkMap
    {
        public static LinkMapResult Build(LinkInput input)
        {
            if (input == null)
                throw new ArgumentNullException("input");

            var rewardNames = new Dictionary<string, string>(StringComparer.Ordinal);
            var usages = new Dictionary<string, List<LinkUsage>>(StringComparer.Ordinal);
            foreach (LinkReward reward in input.Rewards)
            {
                rewardNames[reward.Key] = reward.Name;
                usages[reward.Key] = new List<LinkUsage>();
            }

            var poolsByKey = new Dictionary<string, LinkPool>(StringComparer.Ordinal);
            foreach (LinkPool pool in input.Pools)
                poolsByKey[pool.Key] = pool;

            var materialsByKey = new Dictionary<string, LinkMaterial>(StringComparer.Ordinal);
            foreach (LinkMaterial material in input.Materials)
                materialsByKey[material.Key] = material;

            var problems = new List<LinkProblem>();

            // Które pule są użyte i przez kogo.
            var poolUses = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            var acceptedMaterials = new HashSet<string>(StringComparer.Ordinal);
            foreach (LinkStatue statue in input.Statues)
            {
                if (statue.Pools.Count == 0)
                {
                    problems.Add(new LinkProblem(LinkProblemKind.StatueNoPool, statue.Key,
                        "Statua „" + statue.Name + "” nie ma przypisanej żadnej puli."));
                }

                foreach (LinkPoolUse use in statue.Pools)
                {
                    List<string> places;
                    if (!poolUses.TryGetValue(use.PoolKey, out places))
                    {
                        places = new List<string>();
                        poolUses[use.PoolKey] = places;
                    }

                    places.Add(use.Season.Length == 0
                        ? "statua „" + statue.Name + "”, pula podstawowa"
                        : "statua „" + statue.Name + "”, pora " + use.Season);
                }

                foreach (string materialKey in statue.AcceptedMaterialKeys)
                    acceptedMaterials.Add(materialKey);

                foreach (string rewardKey in Distinct(statue.CombinationRewardKeys))
                {
                    List<LinkUsage> list;
                    if (usages.TryGetValue(rewardKey, out list))
                    {
                        list.Add(new LinkUsage(LinkUsageKind.Combination, statue.Key,
                            "Ręczna kombinacja materiałów (statua „" + statue.Name + "”)"));
                    }
                }
            }

            foreach (LinkPool pool in input.Pools)
            {
                List<string> places;
                bool used = poolUses.TryGetValue(pool.Key, out places);
                string where = used
                    ? "Pula „" + pool.Name + "” (" + string.Join("; ", places) + ")"
                    : "Pula „" + pool.Name + "” (nieprzypisana do żadnej statuy)";

                if (!used)
                {
                    problems.Add(new LinkProblem(LinkProblemKind.PoolUnused, pool.Key,
                        "Pula „" + pool.Name + "” nie jest przypisana do żadnej statuy."));
                }

                foreach (string rewardKey in Distinct(pool.RewardKeys))
                {
                    List<LinkUsage> list;
                    if (usages.TryGetValue(rewardKey, out list))
                        list.Add(new LinkUsage(LinkUsageKind.Pool, pool.Key, where));
                }
            }

            foreach (LinkMaterial material in input.Materials)
            {
                foreach (string rewardKey in Distinct(material.DropRewardKeys))
                {
                    List<LinkUsage> list;
                    if (usages.TryGetValue(rewardKey, out list))
                    {
                        list.Add(new LinkUsage(LinkUsageKind.MaterialDrop, material.Key,
                            "Drop materiału „" + material.Name + "”" +
                            (material.MonsterName.Length > 0 ? " (potwór: " + material.MonsterName + ")" : string.Empty)));
                    }
                }

                if (!acceptedMaterials.Contains(material.Key))
                {
                    problems.Add(new LinkProblem(LinkProblemKind.MaterialNotAccepted, material.Key,
                        "Materiał „" + material.Name + "” nie jest przyjmowany przez żadną statuę."));
                }

                if (material.MonsterName.Length == 0)
                {
                    problems.Add(new LinkProblem(LinkProblemKind.MaterialNoMonster, material.Key,
                        "Materiał „" + material.Name + "” nie ma wpisanego potwora."));
                }

                if (material.DropRewardKeys.Count == 0)
                {
                    problems.Add(new LinkProblem(LinkProblemKind.MaterialNoDrops, material.Key,
                        "Materiał „" + material.Name + "” nie ma żadnych dropów."));
                }
            }

            foreach (LinkReward reward in input.Rewards)
            {
                if (usages[reward.Key].Count == 0)
                {
                    problems.Add(new LinkProblem(LinkProblemKind.RewardUnused, reward.Key,
                        "Nagroda „" + reward.Name + "” nie występuje w żadnej puli, dropie materiału ani kombinacji."));
                }
            }

            return new LinkMapResult(usages, problems, GroupByMonster(input.Materials));
        }

        private static List<LinkMonsterGroup> GroupByMonster(List<LinkMaterial> materials)
        {
            var groups = new Dictionary<string, List<LinkMaterial>>(StringComparer.OrdinalIgnoreCase);
            foreach (LinkMaterial material in materials)
            {
                List<LinkMaterial> list;
                if (!groups.TryGetValue(material.MonsterName, out list))
                {
                    list = new List<LinkMaterial>();
                    groups[material.MonsterName] = list;
                }
                list.Add(material);
            }

            var names = new List<string>(groups.Keys);
            names.Sort(CompareMonsterNames);

            var result = new List<LinkMonsterGroup>();
            foreach (string name in names)
            {
                List<LinkMaterial> list = groups[name];
                list.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
                result.Add(new LinkMonsterGroup(name, list));
            }
            return result;
        }

        // Materiały bez potwora lądują na końcu listy.
        private static int CompareMonsterNames(string a, string b)
        {
            if (a.Length == 0 && b.Length == 0)
                return 0;
            if (a.Length == 0)
                return 1;
            if (b.Length == 0)
                return -1;
            return string.Compare(a, b, StringComparison.OrdinalIgnoreCase);
        }

        private static IEnumerable<string> Distinct(IReadOnlyList<string> keys)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string key in keys)
            {
                if (key != null && seen.Add(key))
                    yield return key;
            }
        }
    }
}
