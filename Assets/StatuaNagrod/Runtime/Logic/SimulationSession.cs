using System;
using System.Collections.Generic;
using UnityEngine;

namespace StatuaNagrod
{
    // Jeden wiersz zapisanej sesji symulatora (jeden wpis puli).
    [Serializable]
    public class SimulationSessionRow
    {
        public string rewardId = string.Empty;
        public string rewardName = string.Empty;
        public int rarity;
        public int amount = 1;
        public double normalChancePercent;
        public double observedPercent;
        public long hits;
        public long guaranteedHits;
    }

    // Zapisana sesja symulatora: ustawienia (żeby ją powtórzyć) i wynik (żeby go porównać z innym).
    // Zapisuje się jako zwykły plik JSON. Nowe pola na końcu nie psują starych plików (brakujące dostają wartości domyślne).
    [Serializable]
    public class SimulationSession
    {
        public const string FormatName = "StatuaNagrodSymulacja";
        public const int CurrentVersion = 1;

        // Puste domyślnie: plik bez tych pól (np. „{}”) nie ma przejść za sesję. Ustawiają je FromReport i Encode.
        public string format = string.Empty;
        public int version;
        public string savedAtUtc = string.Empty;

        // Ustawienia, przy których powstał raport.
        public string statueId = string.Empty;
        public string statueName = string.Empty;
        public string poolName = string.Empty;
        public string seasonId = string.Empty;
        public string bannerId = string.Empty;
        public int ognikLevel;
        public int quantityMultiplier = 1;
        public int requestedTrials;
        public int completedTrials;
        public int seed;
        public bool canceled;

        // Wynik.
        public int guaranteeMinRarity;
        public double rareOrBetterPercent;
        public double normalRareOrBetterPercent;
        public double guaranteesPercent;
        public List<SimulationSessionRow> rows = new List<SimulationSessionRow>();

        // Pełny raport tekstowy z chwili zapisu (do schowka bez ponownego liczenia).
        public string reportText = string.Empty;

        public static SimulationSession FromReport(SimulationReport report, string bannerId, int ognikLevel,
            int quantityMultiplier, string savedAtUtc)
        {
            if (report == null)
                throw new ArgumentNullException(nameof(report));

            var session = new SimulationSession
            {
                format = FormatName,
                version = CurrentVersion,
                savedAtUtc = savedAtUtc ?? string.Empty,
                statueId = report.StatueId ?? string.Empty,
                statueName = report.StatueName ?? string.Empty,
                poolName = report.PoolName ?? string.Empty,
                seasonId = report.SeasonId ?? string.Empty,
                bannerId = bannerId ?? string.Empty,
                ognikLevel = ognikLevel,
                quantityMultiplier = quantityMultiplier,
                requestedTrials = report.RequestedTrials,
                completedTrials = report.CompletedTrials,
                seed = report.Seed,
                canceled = report.Canceled,
                guaranteeMinRarity = (int)report.GuaranteeMinRarity,
                rareOrBetterPercent = report.RareOrBetterPercent,
                normalRareOrBetterPercent = report.NormalRareOrBetterPercent,
                guaranteesPercent = report.GuaranteesPercent,
                reportText = report.ToText()
            };

            foreach (SimulationRow row in report.Rows)
            {
                session.rows.Add(new SimulationSessionRow
                {
                    rewardId = row.RewardId ?? string.Empty,
                    rewardName = row.RewardName ?? string.Empty,
                    rarity = (int)row.Rarity,
                    amount = row.Amount,
                    normalChancePercent = row.NormalChancePercent,
                    observedPercent = row.ObservedPercent,
                    hits = row.Hits,
                    guaranteedHits = row.GuaranteedHits
                });
            }
            return session;
        }
    }

    // Zamienia sesję na tekst JSON i z powrotem. Nie dotyka dysku, więc da się go testować bez plików.
    public static class SimulationSessionCodec
    {
        public static string Encode(SimulationSession session)
        {
            if (session == null)
                throw new ArgumentNullException(nameof(session));

            session.format = SimulationSession.FormatName;
            session.version = SimulationSession.CurrentVersion;
            return JsonUtility.ToJson(session, true);
        }

        // Zwraca false i czytelny komunikat, gdy plik jest pusty, uszkodzony, z innego programu albo z nowszej wersji.
        public static bool TryDecode(string json, out SimulationSession session, out string error)
        {
            session = null;
            error = string.Empty;

            if (string.IsNullOrWhiteSpace(json))
            {
                error = Texts.T("Plik jest pusty.");
                return false;
            }

            SimulationSession parsed;
            try
            {
                parsed = JsonUtility.FromJson<SimulationSession>(json);
            }
            catch (ArgumentException)
            {
                error = Texts.T("To nie jest poprawny plik sesji symulatora (uszkodzony JSON).");
                return false;
            }

            if (parsed == null || parsed.format != SimulationSession.FormatName)
            {
                error = Texts.T("To nie jest plik sesji symulatora Statuy Nagród.");
                return false;
            }

            if (parsed.version > SimulationSession.CurrentVersion)
            {
                error = Texts.F("Plik pochodzi z nowszej wersji dodatku (format {0}, ta wersja zna format {1}). Zaktualizuj dodatek.",
                    parsed.version, SimulationSession.CurrentVersion);
                return false;
            }

            if (parsed.version < 1 || parsed.completedTrials < 0 || parsed.requestedTrials < 0 || parsed.rows == null)
            {
                error = Texts.T("Plik sesji ma nieprawidłowe dane (liczba prób albo lista nagród).");
                return false;
            }

            foreach (SimulationSessionRow row in parsed.rows)
            {
                if (row == null || row.rarity < 0 || row.rarity > (int)Rarity.Legendary)
                {
                    error = Texts.T("Plik sesji ma nieprawidłowe dane (liczba prób albo lista nagród).");
                    return false;
                }
            }

            if (parsed.quantityMultiplier < 1)
                parsed.quantityMultiplier = 1;
            if (parsed.ognikLevel < 0)
                parsed.ognikLevel = 0;

            session = parsed;
            return true;
        }
    }

    // Jedna nagroda w porównaniu dwóch sesji. Brak wyniku po jednej stronie oznacza, że wpisu nie było w tamtej puli.
    public sealed class SessionRowComparison
    {
        public SessionRowComparison(string rewardName, Rarity rarity, int amount, double? savedPercent, double? currentPercent)
        {
            RewardName = rewardName;
            Rarity = rarity;
            Amount = amount;
            SavedPercent = savedPercent;
            CurrentPercent = currentPercent;
        }

        public string RewardName { get; }
        public Rarity Rarity { get; }
        public int Amount { get; }
        public double? SavedPercent { get; }
        public double? CurrentPercent { get; }

        // Różnica w punktach procentowych (teraz minus zapisane) albo null, gdy wpisu brakuje po jednej ze stron.
        public double? Delta
        {
            get { return SavedPercent.HasValue && CurrentPercent.HasValue ? CurrentPercent.Value - SavedPercent.Value : (double?)null; }
        }
    }

    // Porównanie zapisanej sesji z bieżącym raportem.
    public sealed class SessionComparison
    {
        internal SessionComparison(bool sameStatue, bool sameSeason, bool sameBanner, bool sameModifiers, double savedRare,
            double currentRare, IReadOnlyList<SessionRowComparison> rows)
        {
            SameStatue = sameStatue;
            SameSeason = sameSeason;
            SameBanner = sameBanner;
            SameModifiers = sameModifiers;
            SavedRareOrBetterPercent = savedRare;
            CurrentRareOrBetterPercent = currentRare;
            Rows = rows;
        }

        public bool SameStatue { get; }
        public bool SameSeason { get; }
        public bool SameBanner { get; }
        public bool SameModifiers { get; }

        // Prawda, gdy obie sesje dotyczą tej samej statuy, pory, banera i modyfikatorów: wtedy różnice wynikają ze zmian w puli (albo z innego ziarna).
        public bool SameSetup
        {
            get { return SameStatue && SameSeason && SameBanner && SameModifiers; }
        }

        public double SavedRareOrBetterPercent { get; }
        public double CurrentRareOrBetterPercent { get; }

        public double RareOrBetterDelta
        {
            get { return CurrentRareOrBetterPercent - SavedRareOrBetterPercent; }
        }

        public IReadOnlyList<SessionRowComparison> Rows { get; }

        // Wpisy zestawiane są po ID nagrody i ilości. Najpierw wpisy z bieżącego raportu (w jego kolejności),
        // potem te, które były tylko w zapisanej sesji.
        public static SessionComparison Compare(SimulationSession saved, SimulationReport current, string currentBannerId,
            int currentOgnikLevel, int currentQuantityMultiplier)
        {
            if (saved == null)
                throw new ArgumentNullException(nameof(saved));
            if (current == null)
                throw new ArgumentNullException(nameof(current));

            var savedByKey = new Dictionary<string, SimulationSessionRow>();
            foreach (SimulationSessionRow row in saved.rows)
            {
                string key = Key(row.rewardId, row.amount);
                if (!savedByKey.ContainsKey(key))
                    savedByKey.Add(key, row);
            }

            var rows = new List<SessionRowComparison>();
            var used = new HashSet<string>();
            foreach (SimulationRow row in current.Rows)
            {
                string key = Key(row.RewardId, row.Amount);
                SimulationSessionRow match;
                if (savedByKey.TryGetValue(key, out match) && used.Add(key))
                    rows.Add(new SessionRowComparison(row.RewardName, row.Rarity, row.Amount, match.observedPercent, row.ObservedPercent));
                else
                    rows.Add(new SessionRowComparison(row.RewardName, row.Rarity, row.Amount, null, row.ObservedPercent));
            }

            foreach (SimulationSessionRow row in saved.rows)
            {
                if (!used.Contains(Key(row.rewardId, row.amount)))
                    rows.Add(new SessionRowComparison(row.rewardName, (Rarity)row.rarity, row.amount, row.observedPercent, null));
            }

            return new SessionComparison(
                saved.statueId == current.StatueId,
                saved.seasonId == current.SeasonId,
                (saved.bannerId ?? string.Empty) == (currentBannerId ?? string.Empty),
                saved.ognikLevel == currentOgnikLevel && saved.quantityMultiplier == Math.Max(1, currentQuantityMultiplier),
                saved.rareOrBetterPercent,
                current.RareOrBetterPercent,
                rows);
        }

        private static string Key(string rewardId, int amount)
        {
            return (rewardId ?? string.Empty) + "|" + amount;
        }
    }
}
