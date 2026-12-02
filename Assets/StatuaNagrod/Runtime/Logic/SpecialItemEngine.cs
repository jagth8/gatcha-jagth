using System;
using System.Collections.Generic;

namespace StatuaNagrod
{
    public enum SpecialItemError
    {
        None = 0,
        NotEnough = 1,
        WrongStatue = 2,
        EmptyChest = 3,
        InvalidPool = 4
    }

    // Migawka przedmiotu specjalnego: co zużywa i z jakiej puli losuje. chest to pula skrzynki
    // (koszt 0, bez gwarancji i banera); może być null, gdy przedmiot niczego nie otwiera.
    public sealed class SpecialItemConfig
    {
        public SpecialItemConfig(string itemId, string itemName, int consumePerUse,
            IReadOnlyList<string> acceptedStatueIds, PullConfig chest, int drawsPerUse = 1)
        {
            DrawsPerUse = drawsPerUse < 1 ? 1 : (drawsPerUse > 100 ? 100 : drawsPerUse);
            ItemId = itemId ?? string.Empty;
            ItemName = itemName ?? string.Empty;
            ConsumePerUse = consumePerUse < 1 ? 1 : consumePerUse;
            AcceptedStatueIds = acceptedStatueIds ?? new string[0];
            Chest = chest;
        }

        public string ItemId { get; }
        public string ItemName { get; }
        public int ConsumePerUse { get; }
        public int DrawsPerUse { get; }
        public IReadOnlyList<string> AcceptedStatueIds { get; }
        public PullConfig Chest { get; }

        public bool AcceptsStatue(string statueId)
        {
            if (AcceptedStatueIds.Count == 0)
                return true;
            foreach (string id in AcceptedStatueIds)
            {
                if (id == statueId)
                    return true;
            }
            return false;
        }
    }

    public sealed class SpecialItemResult
    {
        private SpecialItemResult()
        {
        }

        public bool Success { get; private set; }
        public SpecialItemError Error { get; private set; }
        public string Message { get; private set; }
        public IReadOnlyList<PullOutcome> Outcomes { get; private set; }

        internal static SpecialItemResult Fail(SpecialItemError error, string message)
        {
            return new SpecialItemResult { Success = false, Error = error, Message = message, Outcomes = new PullOutcome[0] };
        }

        internal static SpecialItemResult Ok(IReadOnlyList<PullOutcome> outcomes)
        {
            return new SpecialItemResult { Success = true, Error = SpecialItemError.None, Message = string.Empty, Outcomes = outcomes };
        }
    }

    // Otwieranie skrzynki przedmiotem specjalnym: losowanie z puli przedmiotu (DrawsPerUse razy), bez kosztu, gwarancji, banera
    // i podbicia szans. Przy błędzie przedmiot nie znika.
    public static class SpecialItemEngine
    {
        public static SpecialItemResult Use(PlayerState state, SpecialItemConfig config, string statueId, IRandomSource rng)
        {
            if (state == null) throw new ArgumentNullException("state");
            if (config == null) throw new ArgumentNullException("config");
            if (rng == null) throw new ArgumentNullException("rng");

            if (!config.AcceptsStatue(statueId ?? string.Empty))
                return SpecialItemResult.Fail(SpecialItemError.WrongStatue, "Ten przedmiot nie działa przy tej statui.");

            if (config.Chest == null || config.Chest.Entries.Count == 0)
                return SpecialItemResult.Fail(SpecialItemError.EmptyChest, "Ten przedmiot nie ma skrzynki z nagrodami.");

            if (state.GetSpecialAmount(config.ItemId) < config.ConsumePerUse)
                return SpecialItemResult.Fail(SpecialItemError.NotEnough, "Za mało sztuk: " + config.ItemName + ".");

            PlayerState work = state.Clone();
            work.TryRemoveSpecial(config.ItemId, config.ConsumePerUse);

            // Silnik losowania wymaga kosztu >= 1, więc dokładamy jedną sztukę waluty i po losowaniu przywracamy saldo.
            // Gwarancja i baner są wyłączone niezależnie od tego, co ma konfiguracja skrzynki.
            PullConfig chest = config.Chest;
            var plain = new PullConfig(chest.StatueId, chest.StatueName, chest.PoolName, chest.SeasonId, 1, 1,
                GuaranteeRule.Off, chest.Entries, null, null, chest.LevelName, null, chest.Currency, chest.CurrencyId);
            int balanceBefore = work.GetBalance(plain.CurrencyId);
            work.AddBalance(plain.CurrencyId, config.DrawsPerUse);

            PullResult pull = PullEngine.Pull(work, plain, config.DrawsPerUse, rng);
            if (!pull.Success)
                return SpecialItemResult.Fail(SpecialItemError.InvalidPool, pull.ErrorMessage);

            work.AddBalance(plain.CurrencyId, (long)balanceBefore - work.GetBalance(plain.CurrencyId));

            state.CopyFrom(work);
            return SpecialItemResult.Ok(pull.Outcomes);
        }
    }
}
