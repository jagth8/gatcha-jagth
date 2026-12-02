using System;
using System.Collections.Generic;

namespace StatuaNagrod
{
    public enum Pocket
    {
        Materials,
        Currency,
        KeyItems,
        EventKeys
    }

    public enum PocketSort
    {
        NameAscending,
        NameDescending,
        AmountAscending,
        AmountDescending
    }

    // Jeden wiersz kieszeni. Source to dowolny obiekt gry (definicja materiału, przedmiotu itd.), który panel może pokazać.
    public sealed class PocketRow
    {
        public PocketRow(string id, string name, int amount, object source = null)
        {
            Id = id ?? string.Empty;
            Name = name ?? string.Empty;
            Amount = amount;
            Source = source;
        }

        public string Id { get; }
        public string Name { get; }
        public int Amount { get; }
        public object Source { get; }
    }

    // Katalog nazw: gra mówi, jak nazywają się jej materiały, waluty i przedmioty.
    public interface IInventoryCatalog
    {
        string MaterialName(string materialId);
        string SpecialName(string itemId);
        // Wszystkie waluty gry (bez żetonów); id i nazwa w liczbie mnogiej.
        IReadOnlyList<KeyValuePair<string, string>> Currencies();
        string TokensName();
    }

    public static class InventoryPockets
    {
        public const string TokensId = "";

        public static IReadOnlyList<PocketRow> Build(Pocket pocket, PlayerState state, IInventoryCatalog catalog,
            PocketSort sort, long nowUtcTicks)
        {
            var rows = new List<PocketRow>();
            if (state == null || catalog == null)
                return rows;

            switch (pocket)
            {
                case Pocket.Materials:
                    foreach (var entry in state.materials)
                    {
                        if (entry != null && entry.amount > 0)
                            rows.Add(new PocketRow(entry.materialId, catalog.MaterialName(entry.materialId), entry.amount));
                    }
                    break;

                case Pocket.Currency:
                    rows.Add(new PocketRow(TokensId, catalog.TokensName(), state.GetBalance(TokensId)));
                    foreach (var currency in catalog.Currencies())
                        rows.Add(new PocketRow(currency.Key, currency.Value, state.GetBalance(currency.Key)));
                    break;

                case Pocket.KeyItems:
                    foreach (var entry in state.specialItems)
                    {
                        if (entry != null && entry.amount > 0)
                            rows.Add(new PocketRow(entry.itemId, catalog.SpecialName(entry.itemId), entry.amount));
                    }
                    break;

                case Pocket.EventKeys:
                    foreach (var entry in state.eventKeys)
                    {
                        if (entry != null && entry.expiresUtcTicks > nowUtcTicks)
                            rows.Add(new PocketRow(entry.keyId,
                                string.IsNullOrEmpty(entry.displayName) ? entry.keyId : entry.displayName, 1, entry));
                    }
                    break;
            }

            return Sort(rows, sort);
        }

        // Stabilne sortowanie: nazwa bez wielkości liter i polskich znaków, remis w ilości rozstrzyga nazwa.
        public static List<PocketRow> Sort(IList<PocketRow> rows, PocketSort sort)
        {
            var indexed = new List<KeyValuePair<int, PocketRow>>(rows.Count);
            for (int i = 0; i < rows.Count; i++)
                indexed.Add(new KeyValuePair<int, PocketRow>(i, rows[i]));

            indexed.Sort((a, b) =>
            {
                int byName = string.CompareOrdinal(SearchText.Normalize(a.Value.Name), SearchText.Normalize(b.Value.Name));
                int result;
                switch (sort)
                {
                    case PocketSort.NameDescending:
                        result = -byName;
                        break;
                    case PocketSort.AmountAscending:
                        result = a.Value.Amount.CompareTo(b.Value.Amount);
                        if (result == 0) result = byName;
                        break;
                    case PocketSort.AmountDescending:
                        result = b.Value.Amount.CompareTo(a.Value.Amount);
                        if (result == 0) result = byName;
                        break;
                    default:
                        result = byName;
                        break;
                }
                return result != 0 ? result : a.Key.CompareTo(b.Key);
            });

            var sorted = new List<PocketRow>(indexed.Count);
            foreach (var pair in indexed)
                sorted.Add(pair.Value);
            return sorted;
        }
    }
}
