using UnityEngine;
using StatuaNagrod.Gameplay;

namespace StatuaNagrod.Demo
{
    // Przykład: jak podłączyć własną grę do zdarzeń statuy. Dodaj ten komponent do dowolnego obiektu w scenie,
    // wylosuj coś przy statui i zobacz wpisy w oknie Console. Potem skopiuj z niego to, czego potrzebujesz.
    //
    // Do własnej gry przenosisz tylko dwie rzeczy:
    // - w OnPullStarted: przepisanie nagród do własnego ekwipunku (zdarzenie leci zawsze, jeden raz na losowanie),
    // - w OnRewardRevealed: dźwięk, błysk, wibracja itp. (zdarzenie leci raz na nagrodę, w tempie okna statuy).
    // Stan gracza dodatku (żetony, ekwipunek dodatku, liczniki gwarancji) zostaje taki, jaki jest: to on jest źródłem prawdy
    // dla żetonów i gwarancji. Jeśli Twoja gra ma własny ekwipunek, wybierz jedno miejsce, z którego go czytasz,
    // i nie dodawaj tych samych nagród w dwóch zdarzeniach naraz.
    [DisallowMultipleComponent]
    public sealed class RewardEventsExample : MonoBehaviour
    {
        [SerializeField] private bool logPullStarted = true;
        [SerializeField] private bool logEveryReward = true;
        [SerializeField] private bool logPullFinished = true;

        private void OnEnable()
        {
            StatueEvents.OnPullStarted += HandlePullStarted;
            StatueEvents.OnRewardRevealed += HandleRewardRevealed;
            StatueEvents.OnPullFinished += HandlePullFinished;
        }

        private void OnDisable()
        {
            StatueEvents.OnPullStarted -= HandlePullStarted;
            StatueEvents.OnRewardRevealed -= HandleRewardRevealed;
            StatueEvents.OnPullFinished -= HandlePullFinished;
        }

        private void HandlePullStarted(PullStartedInfo info)
        {
            // TU przepisz nagrody do własnego ekwipunku, np.:
            //   foreach (PullOutcome outcome in info.Outcomes)
            //       MojEkwipunek.Dodaj(outcome.RewardId, outcome.Amount);
            if (!logPullStarted)
                return;

            string source = info.FromMaterials ? "z materiałów albo wymiany punktów" : "za żetony (" + info.TokensSpent + ")";
            Debug.Log("[Statua] Start: " + info.StatueName + ", " + info.PullCount + " prób " + source +
                      ", najlepsza rzadkość: " + RarityLabels.Polish(info.HighestRarity) + ".");
        }

        private void HandleRewardRevealed(RewardRevealedInfo info)
        {
            // TU dźwięk, błysk, wibracja. info.IsHighlight = nagroda rzadka lub z gwarancji, info.Skipped = bez animacji.
            if (!logEveryReward)
                return;

            string tags = (info.IsHighlight ? " [wyróżniona]" : string.Empty) +
                          (info.Guaranteed ? " [gwarancja]" : string.Empty) +
                          (info.Skipped ? " [pominięta]" : string.Empty);
            Debug.Log("[Statua] Nagroda " + (info.Index + 1) + "/" + info.Total + ": " + info.RewardName +
                      " ×" + info.Amount + " (" + RarityLabels.Polish(info.Rarity) + ")" + tags);
        }

        private void HandlePullFinished(PullFinishedInfo info)
        {
            if (!logPullFinished)
                return;

            Debug.Log("[Statua] Koniec serii: " + info.PullCount + " prób, różnych nagród: " + info.Summary.Count +
                      (info.Skipped ? " (pominięta)." : "."));
        }
    }
}
