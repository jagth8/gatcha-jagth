using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace StatuaNagrod.EditorTools
{
    // Ustawienia nowego banera zbierane w kreatorze „Dodaj nowy baner”.
    public sealed class BannerSettings
    {
        public string Id = string.Empty;
        public string DisplayName = string.Empty;
        public Sprite Art;
        public RewardPool Pool;
        public List<RewardDefinition> Featured = new List<RewardDefinition>();
        public int SharePercent = 50;
        public Rarity MinRarity = Rarity.Rare;
        public bool GuaranteeFeatured = true;
        public int PointsPerPull = 1;
        public string StartUtc = string.Empty;
        public string EndUtc = string.Empty;
    }

    // Czysta logika kreatora banerów (bez okien), dzięki czemu da się ją testować: identyfikatory z nazwy,
    // sprawdzenie, których wyróżnionych nagród brakuje w puli, oraz wypełnianie assetów przez SerializedObject.
    public static class BannerBuilder
    {
        public const string DefaultBannerId = "baner";

        // „Wiosenny Pickup Łuska” → „wiosenny_pickup_luska”. Polskie litery zamieniamy na ASCII, reszta znaków to „_”.
        public static string Slug(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return DefaultBannerId;

            string lower = text.Trim().ToLowerInvariant();
            // Polskie litery wprost (bez polegania na rozkładzie Unicode), inne akcenty zdejmuje pętla niżej.
            lower = lower.Replace('ą', 'a').Replace('ć', 'c').Replace('ę', 'e').Replace('ł', 'l').Replace('ń', 'n')
                .Replace('ó', 'o').Replace('ś', 's').Replace('ź', 'z').Replace('ż', 'z');

            var builder = new StringBuilder(lower.Length);
            foreach (char c in lower.Normalize(NormalizationForm.FormD))
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
                    continue;

                if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9'))
                    builder.Append(c);
                else if (builder.Length > 0 && builder[builder.Length - 1] != '_')
                    builder.Append('_');
            }

            string result = builder.ToString().Trim('_');
            return result.Length == 0 ? DefaultBannerId : result;
        }

        // Pierwszy wolny identyfikator: „id”, potem „id_2”, „id_3”… Wielkość liter nie ma znaczenia.
        public static string UniqueId(string baseId, IEnumerable<string> existing)
        {
            string start = string.IsNullOrWhiteSpace(baseId) ? DefaultBannerId : baseId.Trim();
            var used = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
            if (existing != null)
            {
                foreach (string id in existing)
                {
                    if (!string.IsNullOrEmpty(id))
                        used.Add(id);
                }
            }

            string candidate = start;
            int number = 2;
            while (used.Contains(candidate))
            {
                candidate = start + "_" + number;
                number++;
            }
            return candidate;
        }

        // Wyróżnione nagrody, których nie ma w puli. Pula null = wszystkie brakują. Kolejność zostaje, powtórzenia znikają.
        public static List<RewardDefinition> MissingFromPool(RewardPool pool, IEnumerable<RewardDefinition> featured)
        {
            var inPool = new HashSet<RewardDefinition>();
            if (pool != null)
            {
                foreach (PoolEntry entry in pool.Entries)
                {
                    if (entry != null && entry.reward != null)
                        inPool.Add(entry.reward);
                }
            }

            var missing = new List<RewardDefinition>();
            if (featured == null)
                return missing;

            foreach (RewardDefinition reward in featured)
            {
                if (reward != null && !inPool.Contains(reward) && !missing.Contains(reward))
                    missing.Add(reward);
            }
            return missing;
        }

        public static void FillReward(RewardDefinition reward, string id, string displayName, Sprite icon, Rarity rarity)
        {
            var so = new SerializedObject(reward);
            so.FindProperty("id").stringValue = id ?? string.Empty;
            so.FindProperty("displayName").stringValue = displayName ?? string.Empty;
            so.FindProperty("icon").objectReferenceValue = icon;
            so.FindProperty("rarity").enumValueIndex = (int)rarity;
            so.ApplyModifiedPropertiesWithoutUndo();
            so.Dispose();
        }

        // Pula banera = kopia puli źródłowej (wpisy z ilością, wagą i siłą w gwarancji) plus brakujące wyróżnione
        // (ilość 1, waga 1). Źródło null daje pulę tylko z wyróżnionych.
        public static void FillBannerPool(RewardPool target, string displayName, RewardPool source, IEnumerable<RewardDefinition> extra)
        {
            var so = new SerializedObject(target);
            so.FindProperty("displayName").stringValue = displayName ?? string.Empty;

            SerializedProperty entries = so.FindProperty("entries");
            entries.ClearArray();

            if (source != null)
            {
                foreach (PoolEntry entry in source.Entries)
                {
                    if (entry == null || entry.reward == null)
                        continue;
                    AddEntry(entries, entry.reward, entry.amount, entry.weight, entry.customGuaranteeWeight, entry.guaranteeWeight);
                }
            }

            if (extra != null)
            {
                foreach (RewardDefinition reward in extra)
                {
                    if (reward != null)
                        AddEntry(entries, reward, 1, 1, false, 0);
                }
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            so.Dispose();
        }

        public static void FillBanner(BannerDefinition banner, BannerSettings settings)
        {
            var so = new SerializedObject(banner);
            so.FindProperty("id").stringValue = settings.Id ?? string.Empty;
            so.FindProperty("displayName").stringValue = settings.DisplayName ?? string.Empty;
            so.FindProperty("bannerArt").objectReferenceValue = settings.Art;
            so.FindProperty("pool").objectReferenceValue = settings.Pool;

            SerializedProperty featured = so.FindProperty("featuredRewards");
            featured.ClearArray();
            if (settings.Featured != null)
            {
                foreach (RewardDefinition reward in settings.Featured)
                {
                    if (reward == null)
                        continue;
                    int at = featured.arraySize;
                    featured.InsertArrayElementAtIndex(at);
                    featured.GetArrayElementAtIndex(at).objectReferenceValue = reward;
                }
            }

            so.FindProperty("featuredSharePercent").intValue = Mathf.Clamp(settings.SharePercent, 0, 100);
            so.FindProperty("minRarity").enumValueIndex = (int)settings.MinRarity;
            so.FindProperty("guaranteeFeatured").boolValue = settings.GuaranteeFeatured;
            so.FindProperty("pointsPerPull").intValue = Mathf.Max(0, settings.PointsPerPull);
            so.FindProperty("startUtc").stringValue = settings.StartUtc ?? string.Empty;
            so.FindProperty("endUtc").stringValue = settings.EndUtc ?? string.Empty;
            so.ApplyModifiedPropertiesWithoutUndo();
            so.Dispose();
        }

        // Dopisuje baner do listy „Banners” statuy (z Ctrl+Z). Zwraca false, gdy baner już tam jest.
        public static bool AttachToStatue(StatueDefinition statue, BannerDefinition banner)
        {
            if (statue == null || banner == null)
                return false;

            foreach (BannerDefinition existing in statue.Banners)
            {
                if (existing == banner)
                    return false;
            }

            var so = new SerializedObject(statue);
            SerializedProperty list = so.FindProperty("banners");
            int at = list.arraySize;
            list.InsertArrayElementAtIndex(at);
            list.GetArrayElementAtIndex(at).objectReferenceValue = banner;
            so.ApplyModifiedProperties();
            so.Dispose();
            return true;
        }

        // Wypełnia nową statuę walutą (nazwa w trzech formach i ikona).
        public static void FillCurrency(CurrencyDefinition currency, string one, string few, string many, Sprite icon)
        {
            var so = new SerializedObject(currency);
            so.FindProperty("one").stringValue = one ?? string.Empty;
            so.FindProperty("few").stringValue = few ?? string.Empty;
            so.FindProperty("many").stringValue = many ?? string.Empty;
            so.FindProperty("icon").objectReferenceValue = icon;
            so.ApplyModifiedPropertiesWithoutUndo();
            so.Dispose();
        }

        // To samo z ID waluty (trafia do zapisu, więc ma być unikalne) i saldem początkowym nowej gry.
        public static void FillCurrency(CurrencyDefinition currency, string one, string few, string many, Sprite icon,
            string id, int startingAmount)
        {
            FillCurrency(currency, one, few, many, icon);
            var so = new SerializedObject(currency);
            so.FindProperty("id").stringValue = id ?? string.Empty;
            so.FindProperty("startingAmount").intValue = Mathf.Max(0, startingAmount);
            so.ApplyModifiedPropertiesWithoutUndo();
            so.Dispose();
        }

        // Wpis puli ustawiamy wprost, bo Unity kopiuje do nowego elementu poprzedni wpis.
        private static void AddEntry(SerializedProperty entries, RewardDefinition reward, int amount, int weight, bool customGuarantee, int guaranteeWeight)
        {
            int at = entries.arraySize;
            entries.InsertArrayElementAtIndex(at);
            SerializedProperty added = entries.GetArrayElementAtIndex(at);
            added.FindPropertyRelative("reward").objectReferenceValue = reward;
            added.FindPropertyRelative("amount").intValue = Mathf.Max(1, amount);
            added.FindPropertyRelative("weight").intValue = Mathf.Max(0, weight);
            added.FindPropertyRelative("customGuaranteeWeight").boolValue = customGuarantee;
            added.FindPropertyRelative("guaranteeWeight").intValue = Mathf.Max(0, guaranteeWeight);
        }
    }
}
