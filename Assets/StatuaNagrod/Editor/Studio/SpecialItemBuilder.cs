using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace StatuaNagrod.EditorTools
{
    // Czysta logika kreatora przedmiotów specjalnych (bez okien, więc testowalna): wypełnianie assetów
    // przez SerializedObject oraz budowa puli skrzynki z procentów rzadkości.
    public static class SpecialItemBuilder
    {
        public static void FillItem(SpecialItemDefinition item, string id, string displayName, string description, Sprite icon,
            RewardPool pool, int consumePerUse, IEnumerable<StatueDefinition> acceptedStatues, int drawsPerUse = 1)
        {
            var so = new SerializedObject(item);
            so.FindProperty("id").stringValue = id ?? string.Empty;
            so.FindProperty("displayName").stringValue = displayName ?? string.Empty;
            so.FindProperty("description").stringValue = description ?? string.Empty;
            so.FindProperty("icon").objectReferenceValue = icon;
            so.FindProperty("pool").objectReferenceValue = pool;
            so.FindProperty("consumePerUse").intValue = Mathf.Max(1, consumePerUse);
            so.FindProperty("drawsPerUse").intValue = Mathf.Clamp(drawsPerUse, 1, 100);

            SerializedProperty accepted = so.FindProperty("acceptedStatues");
            accepted.ClearArray();
            if (acceptedStatues != null)
            {
                foreach (StatueDefinition statue in acceptedStatues)
                {
                    if (statue == null)
                        continue;
                    accepted.InsertArrayElementAtIndex(accepted.arraySize);
                    accepted.GetArrayElementAtIndex(accepted.arraySize - 1).objectReferenceValue = statue;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            so.Dispose();
        }

        // Zamienia procenty rzadkości ("20% legendarnych") na wagi wpisów skrzynki. percents ma 4 pozycje
        // (Pospolita, Niepospolita, Rzadka, Legendarna) i musi dawać 100. Nagrody wchodzą po jednej sztuce.
        // Zwraca false z opisem błędu, gdy procent jest ustawiony dla rzadkości bez nagrody albo suma jest zła.
        public static bool FillChestPool(RewardPool pool, string displayName, IList<RewardDefinition> rewards,
            double[] percents, out string error)
        {
            var counts = new int[RarityShares.RarityCount];
            var unique = new List<RewardDefinition>();
            if (rewards != null)
            {
                foreach (RewardDefinition reward in rewards)
                {
                    if (reward == null || unique.Contains(reward))
                        continue;
                    unique.Add(reward);
                    counts[(int)reward.Rarity]++;
                }
            }

            int[] weights;
            if (!RarityShares.TryToWeights(percents, counts, out weights, out error))
                return false;

            var so = new SerializedObject(pool);
            so.FindProperty("displayName").stringValue = displayName ?? string.Empty;
            SerializedProperty entries = so.FindProperty("entries");
            entries.ClearArray();
            foreach (RewardDefinition reward in unique)
            {
                int weight = weights[(int)reward.Rarity];
                if (weight <= 0)
                    continue;

                int at = entries.arraySize;
                entries.InsertArrayElementAtIndex(at);
                SerializedProperty added = entries.GetArrayElementAtIndex(at);
                added.FindPropertyRelative("reward").objectReferenceValue = reward;
                added.FindPropertyRelative("amount").intValue = 1;
                added.FindPropertyRelative("weight").intValue = weight;
                added.FindPropertyRelative("customGuaranteeWeight").boolValue = false;
                added.FindPropertyRelative("guaranteeWeight").intValue = 0;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            so.Dispose();
            error = string.Empty;
            return true;
        }
    }
}
