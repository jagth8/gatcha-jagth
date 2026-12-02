using UnityEngine;
using UnityEngine.InputSystem;

namespace StatuaNagrod.Gameplay
{
    // Dodaj ten komponent do obiektu statuy (2D albo 3D) i przypisz StatueDefinition.
    // Gdy gracz podejdzie bliżej niż Interact Radius, pojawia się podpowiedź, a klawisz (domyślnie E) otwiera okno statuy.
    // Odległość liczymy między pozycjami obiektów, więc działa tak samo w 2D i w 3D.
    //
    // Gracza wskazujesz w polu Player. Gdy zostawisz je puste, statua szuka obiektu z tagiem „Player”.
    // PlayerStateHolder i RewardLookup też możesz zostawić puste: wtedy statua używa tych, które są w scenie.
    [DisallowMultipleComponent]
    public sealed class StatueInteractable : MonoBehaviour
    {
        [Header("Statua")]
        [SerializeField] private StatueDefinition statue;

        [Tooltip("ID pory roku (np. A). Puste = aktualna pora z PlayerStateHolder (a gdy ta też jest pusta, pula podstawowa). " +
                 "Wpisz ID, żeby ta statua zawsze używała jednej, stałej pory.")]
        [SerializeField] private string seasonId = string.Empty;

        [Header("Interakcja")]
        [Tooltip("Obiekt gracza. Puste = obiekt z tagiem Player.")]
        [SerializeField] private Transform player;

        [SerializeField, Min(0.1f)] private float interactRadius = 2f;

        [Tooltip("Klawisz otwierający okno. Zmień na Enter, jeśli wolisz.")]
        [SerializeField] private Key interactKey = Key.E;

        [Header("Powiązania (opcjonalne)")]
        [SerializeField] private PlayerStateHolder stateHolder;
        [SerializeField] private RewardLookup rewardLookup;

        [Header("Oprawa losowania (opcjonalne)")]
        [Tooltip("Obiekt, z którego wylatują nagrody. Puste = ten obiekt (statua).")]
        [SerializeField] private Transform effectOrigin;

        [Tooltip("Własny efekt wylatującej nagrody (prefab z RewardFlyEffect, patrz menu Tools → Statua Nagród → Utwórz prefab efektu nagrody). " +
                 "Puste = efekt domyślny okna statuy.")]
        [SerializeField] private RewardFlyEffect flyEffectPrefab;

        private float nextPlayerSearchTime;

        public StatueDefinition Statue
        {
            get { return statue; }
        }

        private void Update()
        {
            StatueWindow window = StatueWindow.GetOrCreate();
            if (window.IsOpen)
                return;

            if (statue == null)
                return;

            Transform target = ResolvePlayer();
            if (target == null)
                return;

            float radius = interactRadius;
            bool inRange = (target.position - transform.position).sqrMagnitude <= radius * radius;
            if (!inRange)
            {
                window.ClearPrompt(this);
                return;
            }

            window.SetPrompt(this, Texts.F("Naciśnij [{0}]: {1}", interactKey, statue.DisplayName));

            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || interactKey == Key.None || window.ClosedThisFrame)
                return;

            if (keyboard[interactKey].wasPressedThisFrame)
            {
                PlayerStateHolder holder = ResolveHolder();
                string season = !string.IsNullOrEmpty(seasonId)
                    ? seasonId
                    : (holder != null ? holder.ActiveSeasonId : string.Empty);
                window.Open(statue, season, holder, ResolveLookup(),
                    effectOrigin != null ? effectOrigin : transform, flyEffectPrefab);
            }
        }

        private void OnDisable()
        {
            StatueWindow window = StatueWindow.Current;
            if (window != null)
                window.ClearPrompt(this);
        }

        private Transform ResolvePlayer()
        {
            if (player != null)
                return player;

            // Gracza, który pojawia się w scenie później, szukamy co sekundę.
            if (Time.unscaledTime >= nextPlayerSearchTime)
            {
                nextPlayerSearchTime = Time.unscaledTime + 1f;
                GameObject tagged = GameObject.FindWithTag("Player");
                if (tagged != null)
                    player = tagged.transform;
            }
            return player;
        }

        private PlayerStateHolder ResolveHolder()
        {
            return stateHolder != null ? stateHolder : PlayerStateHolder.Current;
        }

        private RewardLookup ResolveLookup()
        {
            return rewardLookup != null ? rewardLookup : RewardLookup.Current;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.8f, 0.2f, 0.9f);
            Gizmos.DrawWireSphere(transform.position, interactRadius);
        }
    }
}
