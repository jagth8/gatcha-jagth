using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace StatuaNagrod.EditorTools
{
    // Gdzie zapisywać nowe assety tworzone ze Studio (bannery, pule banerów, nagrody, waluty) i jakie ID są już zajęte.
    internal static class StudioAssets
    {
        private const string FallbackFolder = "Assets/StatuaNagrod/Data";

        // Folder, w którym leży dany asset. Gdy asset nie jest zapisany w projekcie, folder zapasowy.
        public static string FolderOf(Object asset)
        {
            string path = asset != null ? AssetDatabase.GetAssetPath(asset) : string.Empty;
            if (string.IsNullOrEmpty(path))
                return FallbackFolder;

            int slash = path.LastIndexOf('/');
            return slash > 0 ? path.Substring(0, slash) : FallbackFolder;
        }

        // Nowe nagrody lądują obok nagród z puli statuy; bez nich obok samej statuy.
        public static string RewardFolderFor(StatueDefinition statue)
        {
            if (statue != null && statue.BasePool != null)
            {
                foreach (PoolEntry entry in statue.BasePool.Entries)
                {
                    if (entry == null || entry.reward == null)
                        continue;

                    string path = AssetDatabase.GetAssetPath(entry.reward);
                    int slash = path.LastIndexOf('/');
                    if (!string.IsNullOrEmpty(path) && slash > 0)
                        return path.Substring(0, slash);
                }
            }
            return FolderOf(statue);
        }

        public static string CreateAsset(Object asset, string folder, string fileName)
        {
            StatuaNagrodWindow.EnsureAssetFolder(folder);
            string path = AssetDatabase.GenerateUniqueAssetPath(folder + "/" + fileName + ".asset");
            AssetDatabase.CreateAsset(asset, path);
            Undo.RegisterCreatedObjectUndo(asset, "Statua Nagród");
            return path;
        }

        public static List<RewardDefinition> AllRewards()
        {
            var rewards = new List<RewardDefinition>();
            foreach (string guid in AssetDatabase.FindAssets("t:RewardDefinition"))
            {
                var reward = AssetDatabase.LoadAssetAtPath<RewardDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (reward != null)
                    rewards.Add(reward);
            }
            rewards.Sort((a, b) => string.Compare(a.DisplayName, b.DisplayName, System.StringComparison.OrdinalIgnoreCase));
            return rewards;
        }

        public static List<string> ExistingRewardIds()
        {
            var ids = new List<string>();
            foreach (RewardDefinition reward in AllRewards())
            {
                if (!string.IsNullOrEmpty(reward.Id))
                    ids.Add(reward.Id);
            }
            return ids;
        }

        public static List<StatueDefinition> AllStatues()
        {
            var statues = new List<StatueDefinition>();
            foreach (string guid in AssetDatabase.FindAssets("t:StatueDefinition"))
            {
                var statue = AssetDatabase.LoadAssetAtPath<StatueDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (statue != null)
                    statues.Add(statue);
            }
            statues.Sort((a, b) => string.Compare(a.DisplayName, b.DisplayName, System.StringComparison.OrdinalIgnoreCase));
            return statues;
        }

        public static List<string> ExistingStatueIds()
        {
            var ids = new List<string>();
            foreach (StatueDefinition statue in AllStatues())
            {
                if (!string.IsNullOrEmpty(statue.Id))
                    ids.Add(statue.Id);
            }
            return ids;
        }

        public static List<CurrencyDefinition> AllCurrencies()
        {
            var currencies = new List<CurrencyDefinition>();
            foreach (string guid in AssetDatabase.FindAssets("t:CurrencyDefinition"))
            {
                var currency = AssetDatabase.LoadAssetAtPath<CurrencyDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (currency != null)
                    currencies.Add(currency);
            }
            currencies.Sort((a, b) => string.Compare(a.Names.Title, b.Names.Title, System.StringComparison.OrdinalIgnoreCase));
            return currencies;
        }

        public static List<SpecialItemDefinition> AllSpecialItems()
        {
            var items = new List<SpecialItemDefinition>();
            foreach (string guid in AssetDatabase.FindAssets("t:SpecialItemDefinition"))
            {
                var item = AssetDatabase.LoadAssetAtPath<SpecialItemDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (item != null)
                    items.Add(item);
            }
            items.Sort((a, b) => string.Compare(a.DisplayName, b.DisplayName, System.StringComparison.OrdinalIgnoreCase));
            return items;
        }

        public static List<string> ExistingSpecialItemIds()
        {
            var ids = new List<string>();
            foreach (SpecialItemDefinition item in AllSpecialItems())
            {
                if (!string.IsNullOrEmpty(item.Id))
                    ids.Add(item.Id);
            }
            return ids;
        }

        public static List<string> ExistingCurrencyIds()
        {
            var ids = new List<string>();
            foreach (CurrencyDefinition currency in AllCurrencies())
            {
                if (!string.IsNullOrEmpty(currency.Id))
                    ids.Add(currency.Id);
            }
            return ids;
        }

        // Folder na dane nowych statui i ich pul: obok istniejących statui, a bez nich domyślny folder danych dodatku.
        public static string StatueFolder()
        {
            List<StatueDefinition> statues = AllStatues();
            return statues.Count > 0 ? FolderOf(statues[0]) : "Assets/_Game/Data/StatuaNagrod/Statues";
        }

        public static string PoolFolder()
        {
            foreach (StatueDefinition statue in AllStatues())
            {
                if (statue.BasePool != null)
                    return FolderOf(statue.BasePool);
            }
            return "Assets/_Game/Data/StatuaNagrod/Pools";
        }

        public static List<string> ExistingBannerIds()
        {
            var ids = new List<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:BannerDefinition"))
            {
                var banner = AssetDatabase.LoadAssetAtPath<BannerDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (banner != null && !string.IsNullOrEmpty(banner.Id))
                    ids.Add(banner.Id);
            }
            return ids;
        }
    }
}
