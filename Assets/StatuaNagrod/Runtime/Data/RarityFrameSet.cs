using UnityEngine;

namespace StatuaNagrod
{
    // Zestaw własnych ramek rzadkości. Tworzysz go w Project: prawy klik > Create > Statua Nagród > Ramki rzadkości,
    // wskazujesz sprite dla każdej rzadkości i przypisujesz zestaw w komponencie okna statuy (pole Rarity Frames).
    // Puste pole sprite'a = ta rzadkość zostaje z kolorowym tłem. Najlepiej użyć sprite'a z przezroczystym środkiem (ramka).
    [CreateAssetMenu(fileName = "Ramki_", menuName = "Statua Nagród/Ramki rzadkości", order = 6)]
    public class RarityFrameSet : ScriptableObject
    {
        [SerializeField] private Sprite common;
        [SerializeField] private Sprite uncommon;
        [SerializeField] private Sprite rare;
        [SerializeField] private Sprite legendary;

        [Tooltip("Czy barwić ramkę kolorem rzadkości. Wyłącz, jeśli ramki mają już własne kolory.")]
        [SerializeField] private bool tintWithRarityColor;

        public bool TintWithRarityColor => tintWithRarityColor;

        // Sprite ramki dla rzadkości albo null, gdy go nie ustawiono.
        public Sprite For(Rarity rarity)
        {
            switch (rarity)
            {
                case Rarity.Uncommon: return uncommon;
                case Rarity.Rare: return rare;
                case Rarity.Legendary: return legendary;
                default: return common;
            }
        }
    }
}
