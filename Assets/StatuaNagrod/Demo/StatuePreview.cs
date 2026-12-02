using System.Collections.Generic;
using StatuaNagrod.Gameplay;
using UnityEngine;

namespace StatuaNagrod.Demo
{
    // Scena podglądu statuy bez świata gry: okno wybranej statuy jest cały czas otwarte (po zamknięciu otwiera się samo),
    // a HUD pozwala przełączać statuę i dodawać do ekwipunku żetony, materiały i przedmioty.
    // Tworzy ją menu Tools → Statua Nagród → Utwórz scenę podglądu statuy.
    public sealed class StatuePreview : MonoBehaviour
    {
        [Tooltip("Statuy do podglądu. Przycisk w HUD przełącza je po kolei.")]
        [SerializeField] private List<StatueDefinition> statues = new List<StatueDefinition>();
        [SerializeField] private PlayerStateHolder stateHolder;
        [SerializeField] private RewardLookup rewardLookup;

        [Tooltip("Po ilu sekundach od zamknięcia okno otwiera się znowu.")]
        [SerializeField, Min(0f)] private float reopenDelay = 0.35f;

        private int index;
        private float reopenAt = -1f;

        // Statua pokazywana teraz (null, gdy lista jest pusta).
        public StatueDefinition Current
        {
            get
            {
                List<StatueDefinition> valid = ValidStatues();
                return valid.Count == 0 ? null : valid[Mathf.Clamp(index, 0, valid.Count - 1)];
            }
        }

        public int Count
        {
            get { return ValidStatues().Count; }
        }

        // Następna statua z listy (po ostatniej wraca pierwsza). Okno otwiera się od nowa już dla niej.
        public void Next()
        {
            int count = Count;
            if (count == 0)
                return;

            index = (index + 1) % count;
            Reopen();
        }

        // Zamyka i otwiera okno od nowa. Poziom Ognika, mnożnik, baner i porę okno czyta przy otwarciu,
        // więc po ich zmianie w HUD trzeba je otworzyć ponownie.
        public void Reopen()
        {
            StatueWindow window = StatueWindow.GetOrCreate();
            if (window.IsOpen)
                window.Close();
            reopenAt = Time.unscaledTime + 0.05f;
        }

        private void Update()
        {
            StatueWindow window = StatueWindow.GetOrCreate();
            if (window.IsOpen)
            {
                reopenAt = -1f;
                return;
            }

            if (Current == null || window.ClosedThisFrame)
                return;

            if (reopenAt < 0f)
                reopenAt = Time.unscaledTime + reopenDelay;

            if (Time.unscaledTime < reopenAt)
                return;

            reopenAt = -1f;
            PlayerStateHolder holder = stateHolder != null ? stateHolder : PlayerStateHolder.Current;
            RewardLookup lookup = rewardLookup != null ? rewardLookup : RewardLookup.Current;
            if (holder == null)
                return;

            window.Open(Current, holder.ActiveSeasonId, holder, lookup, transform);
        }

        private List<StatueDefinition> ValidStatues()
        {
            var valid = new List<StatueDefinition>();
            foreach (StatueDefinition statue in statues)
            {
                if (statue != null && !valid.Contains(statue))
                    valid.Add(statue);
            }
            return valid;
        }
    }
}
