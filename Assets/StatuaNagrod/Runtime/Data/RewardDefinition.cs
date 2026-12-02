using UnityEngine;

namespace StatuaNagrod
{
    // Jedna nagroda, np. Moneta. Tworzysz ją w Project: prawy klik > Create > Statua Nagród > Nagroda.
    [CreateAssetMenu(fileName = "Nagroda_", menuName = "Statua Nagród/Nagroda", order = 0)]
    public class RewardDefinition : ScriptableObject
    {
        [Tooltip("Stałe ID, które trafia do zapisu gry, np. reward_coin. Po starcie gry go nie zmieniaj.")]
        [SerializeField] private string id;

        [Tooltip("Nazwa pokazywana graczowi.")]
        [SerializeField] private string displayName;

        [Tooltip("Ikona w oknie statuy. Możesz zostawić puste i podmienić na własny sprite później.")]
        [SerializeField] private Sprite icon;

        [SerializeField] private Rarity rarity = Rarity.Common;

        public string Id => id;
        public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? name : displayName;
        public Sprite Icon => icon;
        public Rarity Rarity => rarity;

        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(id))
                Debug.LogWarning($"Nagroda „{name}”: brak ID. Wpisz stałe ID, np. reward_coin.", this);
        }
    }
}
