using System;
using System.Collections.Generic;

namespace StatuaNagrod
{
    public sealed class MaterialUseResult
    {
        private MaterialUseResult()
        {
        }

        public bool Success { get; private set; }
        public MaterialError Error { get; private set; }

        // Komunikat dla gracza. Pusty przy sukcesie.
        public string Message { get; private set; }

        // Wyniki losowań (te same obiekty co przy zwykłej statui, więc OutcomeSummary też je obsłuży).
        public IReadOnlyList<PullOutcome> Outcomes { get; private set; }

        // Ile sztuk materiałów zużyto łącznie.
        public int MaterialsUsed { get; private set; }

        internal static MaterialUseResult Ok(IReadOnlyList<PullOutcome> outcomes, int materialsUsed)
        {
            return new MaterialUseResult
            {
                Success = true,
                Error = MaterialError.None,
                Message = string.Empty,
                Outcomes = outcomes,
                MaterialsUsed = materialsUsed
            };
        }

        internal static MaterialUseResult Fail(MaterialError error, string message)
        {
            return new MaterialUseResult
            {
                Success = false,
                Error = error,
                Message = message ?? string.Empty,
                Outcomes = new PullOutcome[0],
                MaterialsUsed = 0
            };
        }
    }

    // Losowanie nagród z włożonych materiałów. Czysty C#, bez Unity.
    //
    // Zasady:
    // - Losowanie jest darmowe: nie rusza żetonów ani licznika gwarancji.
    // - Najpierw sprawdzamy wybór, pulę i ilość materiałów w kieszeni. Dopiero potem cokolwiek zużywamy.
    // - Zużycie materiałów, nagrody i historia zmieniają się razem: liczymy na kopii stanu i podmieniamy ją na końcu.
    //   Gdy coś się nie uda, stan gracza zostaje dokładnie taki jak był.
    // - Gracz wkłada określoną liczbę sztuk każdego materiału. Głos rodzaju w puli jest proporcjonalny do liczby jego sztuk
    //   (każda sztuka losuje ze swojej tabeli), a losowań jest (suma sztuk × DrawsPerMaterial). Jedno losowanie zużywa jedną liczbę
    //   z generatora (tak jak w PullEngine).
    public static class MaterialEngine
    {
        // Wersja „po jednej sztuce każdego materiału z listy”.
        public static MaterialUseResult Use(PlayerState state, MaterialConfig config,
            IReadOnlyList<string> materialIds, IRandomSource rng)
        {
            var stacks = new List<MaterialStack>();
            if (materialIds != null)
            {
                for (int i = 0; i < materialIds.Count; i++)
                    stacks.Add(new MaterialStack(materialIds[i], 1));
            }
            return Use(state, config, stacks, rng);
        }

        public static MaterialUseResult Use(PlayerState state, MaterialConfig config,
            IReadOnlyList<MaterialStack> stacks, IRandomSource rng)
        {
            if (state == null) throw new ArgumentNullException("state");
            if (config == null) throw new ArgumentNullException("config");
            if (rng == null) throw new ArgumentNullException("rng");

            // Pula zależy od włożonych rodzajów i od liczby sztuk (głos rodzaju = jego sztuki).
            MaterialPoolResult built = MaterialPoolBuilder.BuildWeighted(config, stacks);
            if (!built.Success)
                return MaterialUseResult.Fail(built.Error, built.Message);

            MaterialPool pool = built.Pool;

            // Wybór jest poprawny (ID znane i bez powtórzeń), więc sprawdzamy sztuki.
            var counts = new Dictionary<string, int>(StringComparer.Ordinal);
            long totalPieces = 0;
            for (int i = 0; i < stacks.Count; i++)
            {
                MaterialStack stack = stacks[i];
                if (stack.Count < 1)
                {
                    return MaterialUseResult.Fail(MaterialError.InvalidSelection,
                        Texts.F("Ilość materiału „{0}” musi wynosić co najmniej 1.", config.Find(stack.MaterialId).Name));
                }

                counts[stack.MaterialId] = stack.Count;
                totalPieces += stack.Count;
            }

            if (totalPieces > config.MaxPieces)
            {
                return MaterialUseResult.Fail(MaterialError.InvalidSelection,
                    Texts.F("Za dużo sztuk: statua przyjmuje najwyżej {0} naraz, a włożono {1}.", config.MaxPieces, totalPieces));
            }

            foreach (string id in pool.MaterialIds)
            {
                int have = state.GetMaterialAmount(id);
                int need = counts[id];
                if (have < need)
                {
                    return MaterialUseResult.Fail(MaterialError.NotEnoughMaterial,
                        Texts.F("Brakuje materiału „{0}”: potrzeba {1}, masz {2}.", config.Find(id).Name, need, have));
                }
            }

            PlayerState work = state.Clone();
            foreach (string id in pool.MaterialIds)
                work.TryRemoveMaterial(id, counts[id]);

            int pieces = (int)totalPieces;
            int draws = pieces * config.DrawsPerMaterial;
            var outcomes = new List<PullOutcome>(draws);
            for (int index = 1; index <= draws; index++)
            {
                int picked = PoolMath.Pick(pool.Weights, rng);
                if (picked < 0 || picked >= pool.Entries.Count)
                    throw new InvalidOperationException("Losowanie z materiałów nie znalazło nagrody. Pula powinna była zostać odrzucona wcześniej.");

                PoolEntrySnapshot reward = pool.Entries[picked];

                work.AddReward(reward.RewardId, reward.Amount);
                work.totalPulls++;
                work.AddHistory(new PullRecord
                {
                    number = work.totalPulls,
                    statueId = config.StatueId,
                    seasonId = string.Empty,
                    rewardId = reward.RewardId,
                    amount = reward.Amount,
                    rarity = reward.Rarity,
                    guaranteed = false
                });

                outcomes.Add(new PullOutcome(index, reward.RewardId, reward.RewardName, reward.Rarity, reward.Amount,
                    false, picked));
            }

            // Jedyny moment, w którym prawdziwy stan gracza się zmienia.
            state.CopyFrom(work);

            return MaterialUseResult.Ok(outcomes, pieces);
        }
    }
}
