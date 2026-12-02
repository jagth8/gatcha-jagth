using System;
using System.Collections.Generic;
using UnityEngine;

namespace StatuaNagrod
{
    // Jeden wpis w puli: co wypada, ile sztuk i z jaką wagą.
    [Serializable]
    public class PoolEntry
    {
        public RewardDefinition reward;

        [Min(1)] public int amount = 1;

        [Tooltip("Waga, a nie procent. Wagi 7, 2 i 1 działają tak samo jak 70, 20 i 10.")]
        [Min(0)] public int weight = 1;

        [Tooltip("Zaznacz, żeby ustawić własny suwak tej nagrody w próbie gwarantowanej. Odznaczone = siła liczona ze zwykłej wagi.")]
        public bool customGuaranteeWeight;

        [Tooltip("Siła tej nagrody w próbie gwarantowanej w setnych procenta (10000 = suwak na 100). Szansa = siła ÷ suma sił " +
                 "uprawnionych nagród. Działa tylko przy zaznaczonym polu wyżej i tylko dla nagród o rzadkości co najmniej " +
                 "równej minimalnej rzadkości gwarancji statuy.")]
        [Min(0)] public int guaranteeWeight;
    }

    // Pula nagród. Szansa wpisu = jego waga / suma wag (liczenie dojdzie w etapie B).
    // Tworzysz ją w Project: prawy klik > Create > Statua Nagród > Pula nagród.
    [CreateAssetMenu(fileName = "Pula_", menuName = "Statua Nagród/Pula nagród", order = 1)]
    public class RewardPool : ScriptableObject
    {
        [SerializeField] private string displayName;

        [Tooltip("Ikona puli (opcjonalna). Pokazuje się w edytorze i jako zapasowy portret statuy, gdy statua nie ma własnego.")]
        [SerializeField] private Sprite icon;

        [SerializeField] private List<PoolEntry> entries = new List<PoolEntry>();

        public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? name : displayName;
        public Sprite Icon => icon;
        public IReadOnlyList<PoolEntry> Entries => entries;
        public bool IsEmpty => entries == null || entries.Count == 0;

        // Lekkie ostrzeżenia w Console. Pełna walidacja z wskazaniem statuy i puli pojawi się w etapie C.
        private void OnValidate()
        {
            if (entries == null) return;

            int totalWeight = 0;
            var seen = new HashSet<RewardDefinition>();

            foreach (var entry in entries)
            {
                if (entry == null) continue;

                if (entry.reward == null)
                {
                    Debug.LogWarning($"Pula „{name}”: wpis bez przypisanej nagrody.", this);
                    continue;
                }

                if (!seen.Add(entry.reward))
                    Debug.LogWarning($"Pula „{name}”: nagroda „{entry.reward.name}” występuje więcej niż raz.", this);

                totalWeight += entry.weight;
            }

            if (entries.Count > 0 && totalWeight == 0)
                Debug.LogWarning($"Pula „{name}”: suma wag wynosi 0, nic nie może wypaść.", this);
        }
    }
}
