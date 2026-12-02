using System;

namespace StatuaNagrod
{
    public enum ExchangeError
    {
        None = 0,
        InvalidRequest = 1,
        NoBanner = 2,
        UnknownOffer = 3,
        NotEnoughPoints = 4
    }

    public sealed class ExchangeResult
    {
        private ExchangeResult()
        {
        }

        public bool Success { get; private set; }
        public ExchangeError Error { get; private set; }
        public string Message { get; private set; }

        // Wymieniona nagroda i ile sztuk gracz dostał (oferta × liczba wymian). Null przy błędzie.
        public PullOutcome Outcome { get; private set; }
        public int PointsSpent { get; private set; }
        public int PointsLeft { get; private set; }

        internal static ExchangeResult Fail(ExchangeError error, string message, int pointsLeft)
        {
            return new ExchangeResult { Success = false, Error = error, Message = message, PointsLeft = pointsLeft };
        }

        internal static ExchangeResult Ok(PullOutcome outcome, int pointsSpent, int pointsLeft)
        {
            return new ExchangeResult
            {
                Success = true,
                Error = ExchangeError.None,
                Message = string.Empty,
                Outcome = outcome,
                PointsSpent = pointsSpent,
                PointsLeft = pointsLeft
            };
        }
    }

    // Wymiana punktów banera na nagrodę. Czysty C#, bez Unity.
    // Jak przy losowaniu: liczymy na kopii stanu i podmieniamy ją na końcu, więc przy błędzie nic się nie zmienia.
    // Wymiana nie losuje, nie zużywa żetonów i nie rusza liczników gwarancji.
    public static class ExchangeEngine
    {
        public static ExchangeResult Exchange(PlayerState state, BannerRule banner, string rewardId, int times = 1)
        {
            if (state == null) throw new ArgumentNullException("state");

            int pointsNow = banner != null ? state.GetPoints(banner.Id) : 0;

            if (banner == null)
                return ExchangeResult.Fail(ExchangeError.NoBanner, Texts.T("Ta statua nie ma aktywnego banera, więc nie ma czego wymieniać."), 0);
            if (times < 1)
                return ExchangeResult.Fail(ExchangeError.InvalidRequest, Texts.T("Liczba wymian musi wynosić co najmniej 1."), pointsNow);

            ExchangeOffer offer = null;
            foreach (ExchangeOffer candidate in banner.Offers)
            {
                if (candidate.RewardId == rewardId)
                {
                    offer = candidate;
                    break;
                }
            }
            if (offer == null || offer.PointCost < 1 || offer.Amount < 1)
                return ExchangeResult.Fail(ExchangeError.UnknownOffer, Texts.F("Baner „{0}” nie ma takiej oferty wymiany.", banner.Name), pointsNow);

            long cost = (long)offer.PointCost * times;
            long amount = (long)offer.Amount * times;
            if (pointsNow < cost || amount > int.MaxValue)
            {
                return ExchangeResult.Fail(ExchangeError.NotEnoughPoints,
                    Texts.F("Za mało punktów: ta wymiana kosztuje {0}, a masz {1}.", cost, pointsNow), pointsNow);
            }

            PlayerState work = state.Clone();
            work.TrySpendPoints(banner.Id, (int)cost);
            work.AddReward(offer.RewardId, (int)amount);
            state.CopyFrom(work);

            var outcome = new PullOutcome(1, offer.RewardId, offer.RewardName, offer.Rarity, (int)amount, false);
            return ExchangeResult.Ok(outcome, (int)cost, state.GetPoints(banner.Id));
        }
    }
}
