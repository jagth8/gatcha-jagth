using UnityEngine;

namespace StatuaNagrod
{
    // Waluta statuy zamiast „żetonów”, np. Kryształy. Tworzysz ją w Project: prawy klik > Create > Statua Nagród > Waluta
    // (albo w Studio, zakładka Statua). Przypisujesz ją w statui, w polu Currency.
    // Zmienia nazwę i ikonę w oknie gracza i w HUD. Każda waluta ma własne saldo w stanie gracza (PlayerState.GetBalance(id)),
    // a dodajesz je przez PlayerStateHolder.AddCurrency(waluta, ilość). Waluta bez ID (puste) to żetony (PlayerState.tokens).
    [CreateAssetMenu(fileName = "Waluta_", menuName = "Statua Nagród/Waluta", order = 7)]
    public class CurrencyDefinition : ScriptableObject
    {
        [Tooltip("Stałe ID waluty, np. krysztaly. Trafia do zapisu, więc po starcie gry go nie zmieniaj. Puste = to samo saldo co żetony.")]
        [SerializeField] private string id = string.Empty;

        [Tooltip("Ile tej waluty gracz ma na starcie nowej gry.")]
        [SerializeField, Min(0)] private int startingAmount;

        [Tooltip("1 sztuka, np. kryształ (1 kryształ).")]
        [SerializeField] private string one = "żeton";

        [Tooltip("2-4 sztuki, np. kryształy (2 kryształy). Ta forma jest też nazwą w etykietach (Kryształy: 5).")]
        [SerializeField] private string few = "żetony";

        [Tooltip("5 i więcej sztuk, np. kryształów (5 kryształów). Ta forma jest też po słowach „Za mało” (Za mało kryształów).")]
        [SerializeField] private string many = "żetonów";

        [Tooltip("Ikona waluty obok salda w oknie statuy. Puste = sam tekst.")]
        [SerializeField] private Sprite icon;

        public string Id => id ?? string.Empty;
        public int StartingAmount => Mathf.Max(0, startingAmount);
        public Sprite Icon => icon;

        public CurrencyName Names
        {
            get { return new CurrencyName(one, few, many); }
        }
    }
}
