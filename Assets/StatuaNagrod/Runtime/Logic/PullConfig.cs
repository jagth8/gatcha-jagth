using System;
using System.Collections.Generic;

namespace StatuaNagrod
{
    // Zasada gwarancji w postaci liczb (kopia z StatueDefinition.Guarantee).
    public readonly struct GuaranteeRule
    {
        // softStart i softStepBasisPoints opisują miękką gwarancję (patrz SoftPityMath); 0 = bez miękkiej gwarancji.
        public GuaranteeRule(bool enabled, int threshold, Rarity minRarity, int softStart = 0, int softStepBasisPoints = 0)
        {
            Enabled = enabled;
            Threshold = threshold;
            MinRarity = minRarity;
            SoftStart = softStart;
            SoftStepBasisPoints = softStepBasisPoints;
        }

        public bool Enabled { get; }

        // Po ilu nietrafieniach z rzędu zaczyna rosnąć szansa na rzadką nagrodę. 0 = miękka gwarancja nieustawiona.
        public int SoftStart { get; }

        // O ile (w setnych procenta, 500 = 5 punktów) rośnie ta szansa z każdym kolejnym nietrafieniem. 0 = nieustawione.
        public int SoftStepBasisPoints { get; }

        // Czy ktoś w ogóle ustawił miękką gwarancję (nawet błędnie albo przy wyłączonej gwarancji).
        public bool HasSoftSettings
        {
            get { return SoftStart != 0 || SoftStepBasisPoints != 0; }
        }

        // Czy miękka gwarancja realnie działa: gwarancja włączona oraz poprawny start i krok.
        public bool SoftEnabled
        {
            get { return Enabled && SoftStart >= 1 && SoftStepBasisPoints >= 1; }
        }

        // N: próba numer N po N-1 nietrafieniach z rzędu przyznaje nagrodę rzadką lub lepszą.
        public int Threshold { get; }

        public Rarity MinRarity { get; }

        public static GuaranteeRule Off
        {
            get { return new GuaranteeRule(false, 20, Rarity.Rare); }
        }

        // Czy to trafienie "rzadkie lub lepsze" (zeruje licznik i spełnia gwarancję).
        public bool IsRareOrBetter(Rarity rarity)
        {
            return (int)rarity >= (int)MinRarity;
        }

        // Czy wpis może wypaść z gwarancji: ma wagę gwarancji większą od 0 (własną albo zwykłą) i wystarczającą rzadkość.
        public bool IsEligible(PoolEntrySnapshot entry)
        {
            return entry.EffectiveGuaranteeWeight > 0 && IsRareOrBetter(entry.Rarity);
        }

        // Czy przy tylu nietrafieniach z rzędu następna próba jest gwarantowana.
        public bool TriggersAfter(int misses)
        {
            return Enabled && misses >= Threshold - 1;
        }
    }

    // Jeden wpis puli w postaci liczb i tekstu, bez zależności od Unity.
    public sealed class PoolEntrySnapshot
    {
        // guaranteeWeight: ujemna wartość (domyślnie -1) = brak własnej wagi, w próbie gwarantowanej liczy się zwykła waga.
        public PoolEntrySnapshot(string rewardId, string rewardName, Rarity rarity, int amount, int weight,
            int guaranteeWeight = -1)
        {
            RewardId = rewardId ?? string.Empty;
            RewardName = rewardName ?? string.Empty;
            Rarity = rarity;
            Amount = amount;
            Weight = weight;
            GuaranteeWeight = guaranteeWeight < 0 ? -1 : guaranteeWeight;
        }

        public string RewardId { get; }
        public string RewardName { get; }
        public Rarity Rarity { get; }
        public int Amount { get; }
        public int Weight { get; }

        // Własna waga w próbie gwarantowanej albo -1, gdy jej nie ustawiono.
        public int GuaranteeWeight { get; }

        public bool HasCustomGuaranteeWeight
        {
            get { return GuaranteeWeight >= 0; }
        }

        // Waga, która obowiązuje w próbie gwarantowanej: własna, a bez niej zwykła (ujemna liczy się jak 0).
        public int EffectiveGuaranteeWeight
        {
            get
            {
                if (HasCustomGuaranteeWeight)
                    return GuaranteeWeight;
                return Weight > 0 ? Weight : 0;
            }
        }
    }

    // Migawka statuy dla jednej pory: wszystko, czego potrzebuje losowanie.
    // Dzięki niej testy i symulator nie potrzebują obiektów ScriptableObject.
    public sealed class PullConfig
    {
        // modifiers i rateUps opisują, co zmieniło pulę (poziom Ognika, mnożnik ilości). Wpisy podaj już ze zmianami.
        public PullConfig(string statueId, string statueName, string poolName, string seasonId,
            int costPerPull, int multiPullCount, GuaranteeRule guarantee, IReadOnlyList<PoolEntrySnapshot> entries,
            PullModifiers modifiers = null, IReadOnlyList<AppliedRateUp> rateUps = null, string levelName = null,
            BannerRule banner = null, CurrencyName currency = null, string currencyId = null)
        {
            if (entries == null)
                throw new ArgumentNullException("entries");

            StatueId = statueId ?? string.Empty;
            StatueName = statueName ?? string.Empty;
            PoolName = poolName ?? string.Empty;
            SeasonId = seasonId ?? string.Empty;
            CostPerPull = costPerPull;
            MultiPullCount = multiPullCount;
            Guarantee = guarantee;
            Modifiers = modifiers ?? PullModifiers.None;
            Banner = banner;
            Currency = currency ?? CurrencyName.Tokens;
            CurrencyId = currencyId ?? string.Empty;
            LevelName = string.IsNullOrWhiteSpace(levelName) ? string.Empty : levelName.Trim();

            var appliedCopy = new List<AppliedRateUp>();
            if (rateUps != null)
            {
                foreach (AppliedRateUp rateUp in rateUps)
                {
                    if (rateUp != null)
                        appliedCopy.Add(rateUp);
                }
            }
            RateUps = appliedCopy;

            var copy = new PoolEntrySnapshot[entries.Count];
            for (int i = 0; i < copy.Length; i++)
                copy[i] = entries[i];
            Entries = copy;
        }

        public string StatueId { get; }
        public string StatueName { get; }
        public string PoolName { get; }
        public string SeasonId { get; }
        public int CostPerPull { get; }
        public int MultiPullCount { get; }
        public int MultiPullCost
        {
            get { return CostPerPull * MultiPullCount; }
        }
        public GuaranteeRule Guarantee { get; }
        public IReadOnlyList<PoolEntrySnapshot> Entries { get; }

        // Poziom Ognika i mnożnik ilości użyte przy budowie tej konfiguracji (PullModifiers.None, gdy gra ich nie podała).
        public PullModifiers Modifiers { get; }

        // Aktywny banner (wyróżnione nagrody) albo null, gdy statua losuje bez banera.
        public BannerRule Banner { get; }

        // Waluta losowania (nazwa w trzech formach). Domyślnie żetony.
        public CurrencyName Currency { get; }

        // Identyfikator waluty, z której płaci się za losowanie (puste = żetony, czyli PlayerState.tokens).
        public string CurrencyId { get; }

        // Nazwa poziomu nadana przez autora (np. imię towarzysza). Pusta = bez własnej nazwy.
        public string LevelName { get; }

        // Nagrody z podbitą szansą na tym poziomie Ognika. Pusta lista = brak podbicia.
        public IReadOnlyList<AppliedRateUp> RateUps { get; }
    }
}
