using System;
using UnityEngine;

namespace StatuaNagrod.Gameplay
{
    // Zdarzenia losowania statuy. Podłącz tu własny ekwipunek, dźwięki albo efekty, nie ruszając kodu dodatku.
    //
    //   void OnEnable()  { StatueEvents.OnPullStarted += HandleStarted; StatueEvents.OnRewardRevealed += HandleRevealed; }
    //   void OnDisable() { StatueEvents.OnPullStarted -= HandleStarted; StatueEvents.OnRewardRevealed -= HandleRevealed; }
    //
    // Kolejność przy jednym losowaniu:
    // 1. OnPullStarted: losowanie się udało, żetony pobrane, nagrody już są w stanie gracza. Dostajesz wszystkie wyniki naraz
    //    (info.Outcomes). To dobre miejsce na przepisanie nagród do własnego ekwipunku, bo zdarzenie leci zawsze,
    //    także gdy gracz zaraz zamknie okno.
    // 2. OnRewardRevealed: nagrody są pokazywane graczowi po jednej, w tempie z okna statuy. Dla ×10 to dziesięć zdarzeń.
    //    Każda nagroda dostaje dokładnie jedno takie zdarzenie, w kolejności prób. Pole Skipped = true oznacza, że okno
    //    pokazało ją „na skróty” (gracz zamknął okno albo losuje dalej), więc nie rób dla niej długiej animacji.
    // 3. OnPullFinished: cała seria odsłonięta, z podsumowaniem (info.Summary).
    //
    // Zasady:
    // - Zawsze odpinaj się w OnDisable (-=), inaczej zdarzenie wywoła zniszczony obiekt.
    // - Wyjątek w Twoim obsługiwaczu trafia do Console i nie psuje losowania ani innych obsługiwaczy.
    // - Zdarzenia lecą z głównego wątku Unity (z Update okna statuy), więc możesz w nich używać API Unity.
    public static class StatueEvents
    {
        private static RevealDirector director;

        // Dyrygent oprawy używany przez okno statuy. Wywołujesz go sam tylko wtedy, gdy budujesz własne okno.
        public static RevealDirector Director
        {
            get
            {
                if (director == null)
                    director = new RevealDirector { ErrorHandler = LogHandlerError };
                return director;
            }
        }

        // Losowanie się udało. Wszystkie wyniki są już znane i zapisane w stanie gracza.
        public static event Action<PullStartedInfo> OnPullStarted
        {
            add { Director.PullStarted += value; }
            remove { Director.PullStarted -= value; }
        }

        // Jedna nagroda została pokazana graczowi.
        public static event Action<RewardRevealedInfo> OnRewardRevealed
        {
            add { Director.RewardRevealed += value; }
            remove { Director.RewardRevealed -= value; }
        }

        // Cała seria została pokazana (albo pominięta).
        public static event Action<PullFinishedInfo> OnPullFinished
        {
            add { Director.PullFinished += value; }
            remove { Director.PullFinished -= value; }
        }

        // Pobieranie kluczy eventowych z serwera zakończyło się (ok = udało się, added = ile nowych lub przedłużonych kluczy).
        public static event Action<bool, int, string> OnEventKeysRefreshed;

        internal static void RaiseEventKeysRefreshed(bool ok, int added, string message)
        {
            Action<bool, int, string> handler = OnEventKeysRefreshed;
            if (handler == null)
                return;
            try
            {
                handler(ok, added, message);
            }
            catch (Exception exception)
            {
                LogHandlerError(exception);
            }
        }

        private static void LogHandlerError(Exception exception)
        {
            Debug.LogError("Statua Nagród: obsługiwacz zdarzenia losowania zgłosił błąd. Losowanie i zapis nie zostały przerwane.");
            Debug.LogException(exception);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            director = null;
        }
    }
}
