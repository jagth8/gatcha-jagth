using System;
using System.Collections.Generic;
using UnityEngine;

namespace StatuaNagrod
{
    // Jeden drop z materiału: co może wypaść, ile sztuk i jak silny jest jego suwak.
    [Serializable]
    public class MaterialDrop
    {
        public RewardDefinition reward;

        [Min(1)] public int amount = 1;

        [Tooltip("Siła suwaka tego dropu w setnych (10000 = suwak na 100). Szansa w tym materiale = siła ÷ suma sił " +
                 "wszystkich dropów materiału. Suwaki są niezależne.")]
        [Min(0)] public int strength;

        [Tooltip("Włączone: ten drop wchodzi do puli dopiero wtedy, gdy gracz włożył do statuy jeszcze jakiś INNY rodzaj materiału. " +
                 "Samego tego materiału drop nie widzi, więc zachęca do mieszania i walki z kilkoma potworami.")]
        public bool mixOnly;

        [Tooltip("Opcjonalnie: ten drop wchodzi do puli dopiero wtedy, gdy włożono WSZYSTKIE wymienione tu materiały " +
                 "(razem z tym, do którego należy drop). Puste = bez wymagań. Działa tylko w tabeli materiału, nie w ręcznej kombinacji.")]
        public List<MaterialDefinition> onlyWith = new List<MaterialDefinition>();
    }

    // Materiał z pokonanego potwora, np. Łuska Smoka. Tworzysz go w Project:
    // prawy klik > Create > Statua Nagród > Materiał (albo w oknie edytora, zakładka „Materiały”).
    // Gracz wkłada materiały do statuy, a statua sama liczy z nich pulę nagród.
    [CreateAssetMenu(fileName = "Material_", menuName = "Statua Nagród/Materiał", order = 3)]
    public class MaterialDefinition : ScriptableObject
    {
        [Tooltip("Stałe ID, które trafia do zapisu gry, np. material_luska_smoka. Po starcie gry go nie zmieniaj.")]
        [SerializeField] private string id;

        [Tooltip("Nazwa pokazywana graczowi.")]
        [SerializeField] private string displayName;

        [Tooltip("Nazwa potwora, z którego wypada materiał. Służy do wyszukiwania w oknie edytora.")]
        [SerializeField] private string monsterName;

        [Tooltip("Ikona materiału. Okno gracza jeszcze jej nie rysuje.")]
        [SerializeField] private Sprite icon;

        [SerializeField] private List<MaterialDrop> drops = new List<MaterialDrop>();

        public string Id => id;
        public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? name : displayName;
        public string MonsterName => monsterName ?? string.Empty;
        public Sprite Icon => icon;
        public IReadOnlyList<MaterialDrop> Drops => drops;

        // Lekkie ostrzeżenia w Console. Pełna kontrola jest w oknie edytora, zakładka „Kontrola projektu”.
        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(id))
                Debug.LogWarning($"Materiał „{name}”: brak ID. Wpisz stałe ID, np. material_luska_smoka.", this);

            bool anyStrength = false;
            if (drops != null)
            {
                foreach (MaterialDrop drop in drops)
                {
                    if (drop != null && drop.strength > 0)
                        anyStrength = true;
                }
            }

            if (!anyStrength)
                Debug.LogWarning($"Materiał „{name}”: żaden drop nie ma siły większej od 0, więc nic nie może z niego wypaść.", this);
        }
    }

    // Ręcznie ustawiona pula dla dokładnie takiego zestawu materiałów (kolejność bez znaczenia).
    // Gdy zestaw pasuje, ta tabela wygrywa z pulą liczoną automatycznie.
    [Serializable]
    public class MaterialCombination
    {
        public List<MaterialDefinition> materials = new List<MaterialDefinition>();
        public List<MaterialDrop> drops = new List<MaterialDrop>();
    }
}
