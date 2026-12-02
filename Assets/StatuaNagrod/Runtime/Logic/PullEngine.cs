using System;
using System.Collections.Generic;

namespace StatuaNagrod
{
    public enum PullError
    {
        None = 0,
        InvalidRequest = 1,
        InvalidPool = 2,
        NotEnoughTokens = 3
    }

    // Jeden wynik losowania.
    public sealed class PullOutcome
    {
        public PullOutcome(int index, string rewardId, string rewardName, Rarity rarity, int amount, bool guaranteed,
            int entryIndex = -1, bool softBoosted = false, bool featured = false, bool isBonus = false)
        {
            IsBonus = isBonus;
            Featured = featured;
            Index = index;
            EntryIndex = entryIndex;
            SoftBoosted = softBoosted;
            RewardId = rewardId;
            RewardName = rewardName;
            Rarity = rarity;
            Amount = amount;
            Guaranteed = guaranteed;
        }

        // Numer próby w tej operacji, liczony od 1.
        public int Index { get; }

        // Numer wpisu w puli (liczony od 0), z którego wypadła nagroda. -1, gdy nieznany.
        public int EntryIndex { get; }
        public string RewardId { get; }
        public string RewardName { get; }
        public Rarity Rarity { get; }
        public int Amount { get; }

        // Czy ta próba była gwarantowana (zadziałał licznik gwarancji).
        public bool Guaranteed { get; }

        // Czy to dodatkowa nagroda pory (nie z puli statuy).
        public bool IsBonus { get; }

        // Czy nagroda jest wyróżniona w aktywnym banerze.
        public bool Featured { get; }

        // Czy ta próba miała podbitą szansę na rzadką nagrodę (miękka gwarancja). Nie dotyczy prób gwarantowanych.
        public bool SoftBoosted { get; }
    }

    public sealed class PullResult
    {
        private PullResult()
        {
        }

        public bool Success { get; private set; }
        public PullError Error { get; private set; }
        public string ErrorMessage { get; private set; }
        public IReadOnlyList<ValidationIssue> Issues { get; private set; }
        public IReadOnlyList<PullOutcome> Outcomes { get; private set; }
        public int TokensSpent { get; private set; }
        public int TokensLeft { get; private set; }
        public int GuaranteesTriggered { get; private set; }

        // Punkty banera zdobyte w tej operacji (0, gdy baner jest wyłączony albo nie daje punktów).
        public int PointsEarned { get; private set; }

        internal static PullResult Fail(PullError error, string message, IReadOnlyList<ValidationIssue> issues, int tokensLeft)
        {
            return new PullResult
            {
                Success = false,
                Error = error,
                ErrorMessage = message,
                Issues = issues ?? new ValidationIssue[0],
                Outcomes = new PullOutcome[0],
                TokensSpent = 0,
                TokensLeft = tokensLeft,
                GuaranteesTriggered = 0
            };
        }

        internal static PullResult Ok(IReadOnlyList<PullOutcome> outcomes, int tokensSpent, int tokensLeft,
            int guaranteesTriggered, IReadOnlyList<ValidationIssue> issues, int pointsEarned = 0)
        {
            return new PullResult
            {
                Success = true,
                Error = PullError.None,
                ErrorMessage = string.Empty,
                Issues = issues ?? new ValidationIssue[0],
                Outcomes = outcomes,
                TokensSpent = tokensSpent,
                TokensLeft = tokensLeft,
                GuaranteesTriggered = guaranteesTriggered,
                PointsEarned = pointsEarned
            };
        }
    }

    // Losowanie nagród. Czysty C#, bez Unity.
    //
    // Zasady:
    // - Jedna próba zużywa dokładnie jedną liczbę z generatora. Dlatego ×10 daje to samo co dziesięć pojedynczych prób.
    // - Przed pobraniem żetonów sprawdzamy całą pulę i saldo.
    // - Koszt, nagrody, liczniki i historia zmieniają się razem: liczymy na kopii stanu i podmieniamy ją na końcu.
    //   Gdy coś się nie uda, stan gracza zostaje dokładnie taki jak był.
    // - Licznik gwarancji rośnie tylko wtedy, gdy gwarancja jest włączona.
    // - Miękka gwarancja (SoftPityMath) tylko zmienia wagi w zwykłej próbie; nadal jedna próba = jedna liczba z generatora.
    public static class PullEngine
    {
        public static PullResult Pull(PlayerState state, PullConfig config, int count, IRandomSource rng)
        {
            if (state == null) throw new ArgumentNullException("state");
            if (config == null) throw new ArgumentNullException("config");
            if (rng == null) throw new ArgumentNullException("rng");

            if (count < 1)
            {
                return PullResult.Fail(PullError.InvalidRequest,
                    Texts.T("Liczba prób musi wynosić co najmniej 1."), null, state.GetBalance(config.CurrencyId));
            }

            List<ValidationIssue> issues = PoolValidator.Validate(config);
            if (PoolValidator.HasErrors(issues))
            {
                return PullResult.Fail(PullError.InvalidPool,
                    PoolValidator.JoinErrors(issues), issues, state.GetBalance(config.CurrencyId));
            }

            long cost = (long)count * config.CostPerPull;
            int balance = state.GetBalance(config.CurrencyId);
            if (balance < cost)
            {
                return PullResult.Fail(PullError.NotEnoughTokens,
                    Texts.F("Za mało {0}: ta operacja kosztuje {1}, a masz {2}.", Texts.T(config.Currency.Many), cost, balance),
                    issues, balance);
            }

            PlayerState work = state.Clone();
            work.AddBalance(config.CurrencyId, -cost);

            var outcomes = new List<PullOutcome>(count);
            int guaranteesTriggered = 0;
            int pointsEarned = 0;
            BannerRule banner = config.Banner;
            for (int index = 1; index <= count; index++)
            {
                PullOutcome outcome = DrawOne(work, config, rng, index);
                if (outcome.Guaranteed)
                    guaranteesTriggered++;
                outcomes.Add(outcome);

                if (banner != null && banner.PointsPerPull > 0)
                {
                    work.AddPoints(banner.Id, banner.PointsPerPull);
                    pointsEarned += banner.PointsPerPull;
                }
            }

            // Jedyny moment, w którym prawdziwy stan gracza się zmienia.
            state.CopyFrom(work);

            return PullResult.Ok(outcomes, (int)cost, state.GetBalance(config.CurrencyId), guaranteesTriggered, issues, pointsEarned);
        }

        private static PullOutcome DrawOne(PlayerState work, PullConfig config, IRandomSource rng, int index)
        {
            GuaranteeRule rule = config.Guarantee;
            BannerRule banner = config.Banner;
            bool lostFeatured = banner != null && work.GetLostFeatured(config.StatueId);
            int misses = work.GetMisses(config.StatueId);
            bool guaranteed = rule.TriggersAfter(misses);

            // Zbieramy wpisy, z których można losować: z wagą większą od 0, a przy gwarancji tylko rzadkie lub lepsze,
            // i wtedy z wagą gwarancji (własną albo zwykłą).
            IReadOnlyList<PoolEntrySnapshot> entries = config.Entries;
            var candidateIndex = new int[entries.Count];
            int candidateCount = 0;
            int picked;

            // Miękka gwarancja: w zwykłej próbie po kilku nietrafieniach wagi rzadkich nagród są podbite (SoftPityMath).
            bool softBoosted = !guaranteed && SoftPityMath.Applies(rule, misses);
            if (softBoosted)
            {
                long[] boosted = SoftPityMath.Weights(config, misses);
                var candidateWeights = new long[entries.Count];
                for (int i = 0; i < boosted.Length; i++)
                {
                    if (boosted[i] <= 0)
                        continue;

                    candidateIndex[candidateCount] = i;
                    candidateWeights[candidateCount] = boosted[i];
                    candidateCount++;
                }

                if (banner != null)
                    candidateWeights = BannerWeights(entries, candidateIndex, candidateWeights, candidateCount, banner, lostFeatured);

                picked = SoftPityMath.Pick(candidateWeights, rng);
            }
            else
            {
                var candidateWeight = new int[entries.Count];
                for (int i = 0; i < entries.Count; i++)
                {
                    PoolEntrySnapshot entry = entries[i];
                    int weight = guaranteed ? entry.EffectiveGuaranteeWeight : entry.Weight;
                    if (weight <= 0)
                        continue;
                    if (guaranteed && !rule.IsEligible(entry))
                        continue;

                    candidateIndex[candidateCount] = i;
                    candidateWeight[candidateCount] = weight;
                    candidateCount++;
                }

                if (banner != null)
                {
                    var asLong = new long[candidateWeight.Length];
                    for (int i = 0; i < asLong.Length; i++)
                        asLong[i] = candidateWeight[i];
                    picked = SoftPityMath.Pick(
                        BannerWeights(entries, candidateIndex, asLong, candidateCount, banner, lostFeatured), rng);
                }
                else
                {
                    picked = PoolMath.Pick(candidateWeight, rng);
                }
            }

            if (picked < 0 || picked >= candidateCount)
                throw new InvalidOperationException("Losowanie nie znalazło nagrody. Pula powinna była zostać odrzucona przez walidację.");

            PoolEntrySnapshot reward = entries[candidateIndex[picked]];

            if (rule.Enabled)
                work.SetMisses(config.StatueId, rule.IsRareOrBetter(reward.Rarity) ? 0 : misses + 1);

            bool featuredHit = banner != null && banner.IsFeatured(reward.RewardId);
            if (banner != null && banner.IsTopTier(reward.Rarity))
                work.SetLostFeatured(config.StatueId, !featuredHit && banner.GuaranteeFeatured);

            work.AddReward(reward.RewardId, reward.Amount);
            work.totalPulls++;
            work.AddHistory(new PullRecord
            {
                number = work.totalPulls,
                statueId = config.StatueId,
                seasonId = config.SeasonId,
                rewardId = reward.RewardId,
                amount = reward.Amount,
                rarity = reward.Rarity,
                guaranteed = guaranteed
            });

            return new PullOutcome(index, reward.RewardId, reward.RewardName, reward.Rarity, reward.Amount, guaranteed,
                candidateIndex[picked], softBoosted, featuredHit);
        }

        // Wagi kandydatów po regule banera. Tablice kandydatów są krótsze od puli, więc liczymy na wpisach kandydatów.
        private static long[] BannerWeights(IReadOnlyList<PoolEntrySnapshot> entries, int[] candidateIndex,
            long[] candidateWeights, int candidateCount, BannerRule banner, bool lostFeatured)
        {
            var candidateEntries = new PoolEntrySnapshot[candidateCount];
            var weights = new long[candidateCount];
            for (int i = 0; i < candidateCount; i++)
            {
                candidateEntries[i] = entries[candidateIndex[i]];
                weights[i] = candidateWeights[i];
            }

            long[] changed = BannerMath.Weights(candidateEntries, weights, banner, lostFeatured);

            var result = new long[candidateWeights.Length];
            for (int i = 0; i < candidateCount; i++)
                result[i] = changed[i];
            return result;
        }
    }
}
