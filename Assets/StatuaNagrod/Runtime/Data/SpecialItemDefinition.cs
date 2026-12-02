using System.Collections.Generic;
using UnityEngine;

namespace StatuaNagrod
{
    // Przedmiot specjalny (np. złoty klucz). Trafia do kieszeni "Przedmioty kluczowe";
    // użyty przy statui otwiera skrzynkę: jedno losowanie z własnej puli, bez kosztu.
    // Tworzysz go w Project: prawy klik > Create > Statua Nagród > Przedmiot specjalny.
    [CreateAssetMenu(fileName = "Przedmiot_", menuName = "Statua Nagród/Przedmiot specjalny", order = 6)]
    public class SpecialItemDefinition : ScriptableObject
    {
        [Tooltip("Stałe ID, np. zloty_klucz. Trafia do zapisu gry, więc po starcie gry go nie zmieniaj.")]
        [SerializeField] private string id;

        [Tooltip("Nazwa pokazywana graczowi, dowolna.")]
        [SerializeField] private string displayName;

        [SerializeField, TextArea(2, 4)] private string description;

        [Tooltip("Własny obrazek przedmiotu. Puste = sam tekst.")]
        [SerializeField] private Sprite icon;

        [Tooltip("Pula skrzynki. Puste = przedmiot nic nie otwiera.")]
        [SerializeField] private RewardPool pool;

        [Tooltip("Statuy, przy których przedmiot działa. Puste = przy wszystkich.")]
        [SerializeField] private List<StatueDefinition> acceptedStatues = new List<StatueDefinition>();

        [Tooltip("Ile sztuk schodzi przy jednym użyciu.")]
        [SerializeField, Min(1)] private int consumePerUse = 1;

        [Tooltip("Ile nagród wypada z jednej otwartej skrzynki (tyle razy losujemy z jej puli).")]
        [SerializeField, Min(1)] private int drawsPerUse = 1;

        public string Id => id ?? string.Empty;
        public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? name : displayName;
        public string Description => description ?? string.Empty;
        public Sprite Icon => icon;
        public RewardPool Pool => pool;
        public IReadOnlyList<StatueDefinition> AcceptedStatues => acceptedStatues;
        public int ConsumePerUse => Mathf.Max(1, consumePerUse);
        public int DrawsPerUse => Mathf.Clamp(drawsPerUse, 1, 100);

        public bool AcceptsStatue(StatueDefinition statue)
        {
            if (acceptedStatues == null || acceptedStatues.Count == 0)
                return true;
            return statue != null && acceptedStatues.Contains(statue);
        }
    }
}
