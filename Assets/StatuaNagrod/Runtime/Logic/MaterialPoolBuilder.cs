using System;
using System.Collections.Generic;

namespace StatuaNagrod
{
    public enum MaterialError
    {
        None = 0,

        // Zły wybór: nic nie włożono, za dużo materiałów albo ten sam dwa razy.
        InvalidSelection = 1,

        // Materiał, którego statua nie przyjmuje (albo którego nie ma już w projekcie).
        UnknownMaterial = 2,

        // Materiał (albo ręczna kombinacja) nie ma żadnego dropu z siłą większą od 0.
        EmptyDropTable = 3,

        // Gracz nie ma w kieszeni któregoś z włożonych materiałów.
        NotEnoughMaterial = 4,

        // Drop z siłą większą od 0, który nie ma nagrody albo ma ilość mniejszą niż 1 (błąd w danych materiału).
        InvalidDrop = 5
    }

    // Pula nagród policzona z włożonych materiałów.
    public sealed class MaterialPool
    {
        internal MaterialPool(IReadOnlyList<string> materialIds, IReadOnlyList<PoolEntrySnapshot> entries, bool isManual,
            IReadOnlyList<bool> mixEntries = null)
        {
            MaterialIds = materialIds;
            Entries = entries;
            IsManual = isManual;

            var mix = new bool[entries.Count];
            if (mixEntries != null)
            {
                for (int i = 0; i < mix.Length && i < mixEntries.Count; i++)
                    mix[i] = mixEntries[i];
            }
            MixEntries = mix;

            var weights = new int[entries.Count];
            for (int i = 0; i < weights.Length; i++)
                weights[i] = entries[i].Weight;
            Weights = weights;
            Percentages = PoolMath.Percentages(weights);
        }

        // ID włożonych materiałów, posortowane (kolejność wkładania nie ma znaczenia).
        public IReadOnlyList<string> MaterialIds { get; }

        public IReadOnlyList<PoolEntrySnapshot> Entries { get; }

        // Wagi wpisów w tej samej kolejności co Entries (do PoolMath.Pick).
        public IReadOnlyList<int> Weights { get; }

        // Szanse w procentach (suma 100), w kolejności Entries.
        public IReadOnlyList<double> Percentages { get; }

        // true, gdy pula pochodzi z ręcznej kombinacji, a nie z automatycznego łączenia.
        public bool IsManual { get; }

        // Dla każdego wpisu: true, gdy wypada WYŁĄCZNIE dzięki warunkowi („tylko w mieszance” albo „tylko razem z”).
        // Służy do oznaczenia nagród z mieszanki w podglądzie puli. Ręczna pula nie ma takich wpisów.
        public IReadOnlyList<bool> MixEntries { get; }
    }

    public sealed class MaterialPoolResult
    {
        private MaterialPoolResult()
        {
        }

        public bool Success { get; private set; }
        public MaterialError Error { get; private set; }
        public string Message { get; private set; }
        public MaterialPool Pool { get; private set; }

        internal static MaterialPoolResult Ok(MaterialPool pool)
        {
            return new MaterialPoolResult { Success = true, Error = MaterialError.None, Message = string.Empty, Pool = pool };
        }

        internal static MaterialPoolResult Fail(MaterialError error, string message)
        {
            return new MaterialPoolResult { Success = false, Error = error, Message = message, Pool = null };
        }
    }

    // Liczy pulę nagród z włożonych materiałów. Czysty C#, bez Unity. Korzysta z niej gra i okno edytora (podgląd).
    //
    // Reguła automatyczna: tabela dropów każdego materiału jest przeliczana na 100 %, potem uśredniana z wagą równą liczbie
    // włożonych sztuk (każda sztuka losuje ze swojej tabeli, więc 9 Łusek + 1 Kieł to 90 % / 10 %), a identyczne pozycje
    // (ta sama nagroda i ta sama ilość) są scalane. Drop z warunkiem („tylko w mieszance”, „tylko razem z”) bierze udział
    // w tabeli materiału tylko wtedy, gdy warunek jest spełniony.
    // Reguła ręczna: gdy autor podał pulę dla dokładnie takiego zestawu materiałów, ona wygrywa.
    public static class MaterialPoolBuilder
    {
        // Wagi znormalizowanych tabel liczymy w milionowych częściach, żeby zostały liczbami całkowitymi.
        public const long Scale = 1000000;

        // Po jednej sztuce każdego z wymienionych materiałów (podgląd kombinacji, stare wywołania).
        public static MaterialPoolResult Build(MaterialConfig config, IReadOnlyList<string> materialIds)
        {
            return BuildCore(config, materialIds, null);
        }

        // Z ilościami: głos każdego rodzaju w puli jest proporcjonalny do liczby włożonych sztuk.
        public static MaterialPoolResult BuildWeighted(MaterialConfig config, IReadOnlyList<MaterialStack> stacks)
        {
            if (config == null)
                throw new ArgumentNullException("config");

            var ids = new List<string>();
            var counts = new Dictionary<string, int>(StringComparer.Ordinal);
            if (stacks != null)
            {
                for (int i = 0; i < stacks.Count; i++)
                {
                    string id = stacks[i].MaterialId;
                    ids.Add(id);
                    counts[id] = stacks[i].Count;
                }
            }
            return BuildCore(config, ids, counts);
        }

        private static MaterialPoolResult BuildCore(MaterialConfig config, IReadOnlyList<string> materialIds,
            Dictionary<string, int> counts)
        {
            if (config == null)
                throw new ArgumentNullException("config");

            int count = materialIds == null ? 0 : materialIds.Count;
            if (count == 0)
                return MaterialPoolResult.Fail(MaterialError.InvalidSelection, Texts.T("Włóż co najmniej jeden materiał."));

            if (count > config.MaxMaterials)
            {
                return MaterialPoolResult.Fail(MaterialError.InvalidSelection,
                    Texts.F("Do statuy można włożyć najwyżej {0}.", PolishText.Materials(config.MaxMaterials)));
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < count; i++)
            {
                if (!seen.Add(materialIds[i] ?? string.Empty))
                {
                    return MaterialPoolResult.Fail(MaterialError.InvalidSelection,
                        Texts.T("Każdy materiał można włożyć tylko raz."));
                }
            }

            var sorted = new List<string>(count);
            for (int i = 0; i < count; i++)
            {
                string id = materialIds[i] ?? string.Empty;
                if (config.Find(id) == null)
                {
                    return MaterialPoolResult.Fail(MaterialError.UnknownMaterial,
                        Texts.F("Ta statua nie przyjmuje materiału „{0}”.", id));
                }
                sorted.Add(id);
            }
            sorted.Sort(StringComparer.Ordinal);

            CombinationSnapshot manual = FindCombination(config, sorted);
            if (manual != null)
                return BuildManual(config, sorted, manual);

            return BuildAutomatic(config, sorted, counts);
        }

        private static CombinationSnapshot FindCombination(MaterialConfig config, List<string> sortedIds)
        {
            foreach (CombinationSnapshot combination in config.Combinations)
            {
                if (combination.MaterialIds.Count != sortedIds.Count)
                    continue;

                var other = new List<string>(combination.MaterialIds);
                other.Sort(StringComparer.Ordinal);

                bool same = true;
                for (int i = 0; i < other.Count; i++)
                {
                    if (!string.Equals(other[i], sortedIds[i], StringComparison.Ordinal))
                    {
                        same = false;
                        break;
                    }
                }

                if (same)
                    return combination;
            }
            return null;
        }

        private static MaterialPoolResult BuildManual(MaterialConfig config, List<string> sortedIds,
            CombinationSnapshot combination)
        {
            var entries = new List<PoolEntrySnapshot>();
            foreach (PoolEntrySnapshot drop in combination.Drops)
            {
                if (drop.Weight > 0)
                    entries.Add(drop);
            }

            if (entries.Count == 0)
            {
                var names = new List<string>();
                foreach (string id in sortedIds)
                    names.Add(config.Find(id).Name);

                return MaterialPoolResult.Fail(MaterialError.EmptyDropTable,
                    Texts.F("Ręczna pula dla zestawu „{0}” nie ma żadnego dropu z siłą większą od 0.", string.Join(" + ", names)));
            }

            string problem = DropProblem(entries);
            if (problem != null)
            {
                var title = new List<string>();
                foreach (string materialId in sortedIds)
                    title.Add(config.Find(materialId).Name);

                return MaterialPoolResult.Fail(MaterialError.InvalidDrop,
                    Texts.F("Ręczna pula dla zestawu „{0}” ma {1}.", string.Join(" + ", title), problem));
            }

            return MaterialPoolResult.Ok(new MaterialPool(sortedIds, entries, true));
        }

        // Opis pierwszego dropu, który wchodzi do puli (siła > 0), ale nie ma nagrody albo ma ilość mniejszą niż 1.
        // Zwykłe losowanie blokuje to samo przez PoolValidator, więc materiały nie mogą wpisać do ekwipunku pustego ID.
        private static string DropProblem(IReadOnlyList<PoolEntrySnapshot> drops)
        {
            foreach (PoolEntrySnapshot drop in drops)
            {
                if (drop.Weight <= 0)
                    continue;

                if (string.IsNullOrEmpty(drop.RewardId))
                    return Texts.T("drop bez przypisanej nagrody (wybierz nagrodę w oknie edytora)");

                if (drop.Amount < 1)
                    return Texts.T("drop z ilością mniejszą niż 1 (ustaw ilość w oknie edytora)");
            }
            return null;
        }

        private static MaterialPoolResult BuildAutomatic(MaterialConfig config, List<string> sortedIds,
            Dictionary<string, int> counts)
        {
            var entries = new List<PoolEntrySnapshot>();
            var weights = new List<long>();
            var conditional = new List<bool>();
            var indexByKey = new Dictionary<string, int>(StringComparer.Ordinal);
            var selected = new HashSet<string>(sortedIds, StringComparer.Ordinal);

            foreach (string id in sortedIds)
            {
                MaterialSnapshot material = config.Find(id);

                int pieces = 1;
                int given;
                if (counts != null && counts.TryGetValue(id, out given) && given > 1)
                    pieces = given;

                // Dropy, które przy tym zestawie wchodzą do tabeli materiału (siła > 0 i spełniony warunek).
                var active = new List<int>();
                bool anyLocked = false;
                long sum = 0;
                for (int i = 0; i < material.Drops.Count; i++)
                {
                    if (material.Drops[i].Weight <= 0)
                        continue;

                    if (material.Rules[i].IsLocked(selected))
                    {
                        anyLocked = true;
                        continue;
                    }

                    active.Add(i);
                    sum += material.Drops[i].Weight;
                }

                if (sum == 0)
                {
                    if (anyLocked)
                    {
                        return MaterialPoolResult.Fail(MaterialError.EmptyDropTable,
                            Texts.F("Materiał „{0}” ma dropy tylko w mieszance: włóż go razem z innym materiałem (albo z tym, którego wymaga drop).", material.Name));
                    }

                    return MaterialPoolResult.Fail(MaterialError.EmptyDropTable,
                        Texts.F("Materiał „{0}” nie ma żadnych dropów: ustaw suwaki w oknie edytora.", material.Name));
                }

                var activeDrops = new List<PoolEntrySnapshot>(active.Count);
                foreach (int i in active)
                    activeDrops.Add(material.Drops[i]);

                string problem = DropProblem(activeDrops);
                if (problem != null)
                {
                    return MaterialPoolResult.Fail(MaterialError.InvalidDrop,
                        Texts.F("Materiał „{0}” ma {1}.", material.Name, problem));
                }

                foreach (int i in active)
                {
                    PoolEntrySnapshot drop = material.Drops[i];

                    // Udział dropu w tabeli materiału w milionowych częściach, zaokrąglony w górę od połowy,
                    // razy liczba sztuk tego materiału (głos rodzaju zależy od ilości).
                    long normalized = ((long)drop.Weight * Scale * 2 + sum) / (2 * sum);
                    if (normalized < 1)
                        normalized = 1;
                    normalized *= pieces;

                    bool isConditional = material.Rules[i].IsConditional;

                    string key = drop.RewardId + "\n" + drop.Amount;
                    int index;
                    if (indexByKey.TryGetValue(key, out index))
                    {
                        weights[index] += normalized;
                        conditional[index] = conditional[index] && isConditional;
                    }
                    else
                    {
                        indexByKey.Add(key, entries.Count);
                        entries.Add(drop);
                        weights.Add(normalized);
                        conditional.Add(isConditional);
                    }
                }
            }

            // Bardzo duże ilości mogłyby przepełnić int: wtedy zmniejszamy wszystkie wagi o tyle samo (proporcje zostają).
            long total = 0;
            foreach (long weight in weights)
                total += weight;
            while (total > int.MaxValue)
            {
                total = 0;
                for (int i = 0; i < weights.Count; i++)
                {
                    weights[i] = (weights[i] + 1) / 2;
                    total += weights[i];
                }
            }

            var merged = new List<PoolEntrySnapshot>(entries.Count);
            for (int i = 0; i < entries.Count; i++)
            {
                PoolEntrySnapshot first = entries[i];
                merged.Add(new PoolEntrySnapshot(first.RewardId, first.RewardName, first.Rarity, first.Amount,
                    (int)weights[i]));
            }

            return MaterialPoolResult.Ok(new MaterialPool(sortedIds, merged, false, conditional));
        }
    }
}
