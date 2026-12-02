using System;
using System.Collections.Generic;

namespace StatuaNagrod
{
    // Jeden wiersz tabeli nagród w oknie gracza.
    public sealed class StatueRowView
    {
        internal StatueRowView(PoolEntrySnapshot entry, double normalPercent, double guaranteedPercent,
            bool eligibleForGuarantee, double currentPercent, int rateUpBonusPercent = 0)
        {
            RateUpBonusPercent = rateUpBonusPercent;
            RewardId = entry.RewardId;
            RewardName = entry.RewardName;
            Rarity = entry.Rarity;
            Amount = entry.Amount;
            Weight = entry.Weight;
            NormalPercent = normalPercent;
            GuaranteedPercent = guaranteedPercent;
            EligibleForGuarantee = eligibleForGuarantee;
            CurrentPercent = currentPercent;
        }

        public string RewardId { get; }
        public string RewardName { get; }
        public Rarity Rarity { get; }
        public int Amount { get; }
        public int Weight { get; }

        // Szansa w zwykłej próbie (waga / suma wag).
        public double NormalPercent { get; }

        // Szansa w próbie gwarantowanej. 0, gdy nagroda nie jest uprawniona albo gwarancja jest wyłączona.
        public double GuaranteedPercent { get; }

        // Czy ta nagroda może wypaść z gwarancji.
        public bool EligibleForGuarantee { get; }

        // O ile procent poziom Ognika zwiększył wagę tej nagrody (0 = bez zmian). Szanse powyżej już to uwzględniają.
        public int RateUpBonusPercent { get; }

        // Szansa, która obowiązuje w NASTĘPNEJ próbie: gwarantowana, gdy gwarancja jest właśnie aktywna, inaczej zwykła.
        public double CurrentPercent { get; }

        public string NormalPercentText
        {
            get { return PoolChances.FormatPercent(NormalPercent); }
        }

        public string GuaranteedPercentText
        {
            get { return PoolChances.FormatPercent(GuaranteedPercent); }
        }

        public string CurrentPercentText
        {
            get { return PoolChances.FormatPercent(CurrentPercent); }
        }
    }

    // Wszystko, co okno gracza pokazuje przed losowaniem: nazwa statuy, saldo, koszt, nagrody z szansami i gwarancja.
    // To zrzut stanu w danej chwili. Zbudowanie go niczego nie zużywa i niczego nie zmienia.
    public sealed class StatueView
    {
        private StatueView()
        {
        }

        public string StatueId { get; private set; }
        public string StatueName { get; private set; }
        public string PoolName { get; private set; }
        public string SeasonId { get; private set; }

        public int Tokens { get; private set; }

        // Nazwa waluty losowania (domyślnie żetony). Okno gracza używa jej w saldzie, koszcie i przyciskach.
        public CurrencyName Currency { get; private set; }
        public int CostSingle { get; private set; }
        public int MultiCount { get; private set; }
        public int CostMulti { get; private set; }

        // false = pula ma błąd, losowanie jest zablokowane, a PoolMessage mówi, którą statuę i pulę poprawić.
        public bool PoolValid { get; private set; }
        public string PoolMessage { get; private set; }

        public bool CanPullSingle { get; private set; }
        public bool CanPullMulti { get; private set; }

        // Dlaczego przycisk jest zablokowany (pusty tekst, gdy nie jest).
        public string SingleBlockedReason { get; private set; }
        public string MultiBlockedReason { get; private set; }

        public bool GuaranteeEnabled { get; private set; }
        public int GuaranteeThreshold { get; private set; }
        public Rarity GuaranteeMinRarity { get; private set; }

        // Ile prób z rzędu nie trafiło nagrody rzadkiej (0, gdy gwarancja jest wyłączona).
        public int Misses { get; private set; }

        // true = następna próba jest gwarantowana.
        public bool NextPullGuaranteed { get; private set; }

        // W której próbie licząc od teraz (1 = następna) gwarancja zadziała najpóźniej. 0, gdy gwarancja jest wyłączona.
        public int PullsUntilGuarantee { get; private set; }

        // true = seria ×N może uruchomić gwarancję (o ile wcześniej nie wypadnie rzadka nagroda).
        public bool MultiMayTriggerGuarantee { get; private set; }

        // Miękka gwarancja: po SoftPityStart nietrafieniach z rzędu rośnie szansa na rzadką nagrodę (patrz SoftPityMath).
        public bool SoftPityEnabled { get; private set; }
        public int SoftPityStart { get; private set; }

        // true = następna próba ma już podbitą szansę na rzadką nagrodę.
        public bool SoftPityActive { get; private set; }

        // Szansa na rzadką lub lepszą nagrodę w zwykłej próbie: z samej puli i teraz (z podbiciem). 0, gdy gwarancja jest wyłączona.
        public double RareChanceBasePercent { get; private set; }
        public double RareChanceNowPercent { get; private set; }

        // Poziom Ognika i mnożnik ilości, z którymi zbudowano tę statuę (patrz PullModifiers).
        public int OgnikLevel { get; private set; }

        // Nazwa poziomu od autora (może być pusta) i gotowy podpis poziomu: „Ognik poz. 3” albo „Poziom 3”.
        public string LevelName { get; private set; }

        public string LevelCaption
        {
            get
            {
                return string.IsNullOrEmpty(LevelName)
                    ? Texts.F("Poziom {0}", OgnikLevel)
                    : Texts.F("{0} poz. {1}", LevelName, OgnikLevel);
            }
        }
        public int QuantityMultiplier { get; private set; }

        // Nagrody z podbitą szansą na tym poziomie Ognika.
        public IReadOnlyList<AppliedRateUp> RateUps { get; private set; }

        // Gotowy komunikat o poziomie Ognika (podbite nagrody, mnożnik ilości). Pusty, gdy nic nie jest zmienione.
        public string RateUpText { get; private set; }

        // Aktywny baner: nazwa (pusta, gdy go nie ma), punkty gracza, punkty za próbę i oferty wymiany.
        public string BannerName { get; private set; }
        public int BannerPoints { get; private set; }
        public int PointsPerPull { get; private set; }
        public IReadOnlyList<ExchangeOffer> ExchangeOffers { get; private set; }

        // Gotowy komunikat o gwarancji dla gracza. Pusty, gdy gwarancja jest wyłączona.
        public string GuaranteeText { get; private set; }

        public IReadOnlyList<StatueRowView> Rows { get; private set; }

        public static StatueView Create(PlayerState state, PullConfig config)
        {
            if (state == null) throw new ArgumentNullException("state");
            if (config == null) throw new ArgumentNullException("config");

            var view = new StatueView();
            view.StatueId = config.StatueId;
            view.StatueName = config.StatueName;
            view.PoolName = config.PoolName;
            view.SeasonId = config.SeasonId;

            List<ValidationIssue> issues = PoolValidator.Validate(config);
            view.PoolValid = !PoolValidator.HasErrors(issues);
            view.PoolMessage = view.PoolValid ? string.Empty : PoolValidator.JoinErrors(issues);

            view.Tokens = state.GetBalance(config.CurrencyId);
            view.Currency = config.Currency;
            view.CostSingle = config.CostPerPull;
            view.MultiCount = config.MultiPullCount;
            view.CostMulti = config.MultiPullCost;

            view.SingleBlockedReason = BlockedReason(view.PoolValid, view.PoolMessage, view.Tokens, view.CostSingle, view.Currency);
            view.MultiBlockedReason = BlockedReason(view.PoolValid, view.PoolMessage, view.Tokens, view.CostMulti, view.Currency);
            view.CanPullSingle = view.SingleBlockedReason.Length == 0;
            view.CanPullMulti = view.MultiBlockedReason.Length == 0;

            GuaranteeRule rule = config.Guarantee;
            view.GuaranteeEnabled = rule.Enabled;
            view.GuaranteeThreshold = rule.Threshold;
            view.GuaranteeMinRarity = rule.MinRarity;
            view.Misses = rule.Enabled ? state.GetMisses(config.StatueId) : 0;
            view.NextPullGuaranteed = rule.Enabled && rule.TriggersAfter(view.Misses);
            view.PullsUntilGuarantee = rule.Enabled ? Math.Max(1, rule.Threshold - view.Misses) : 0;
            view.MultiMayTriggerGuarantee = rule.Enabled && view.PullsUntilGuarantee <= config.MultiPullCount;
            view.SoftPityEnabled = rule.SoftEnabled;
            view.SoftPityStart = rule.SoftEnabled ? rule.SoftStart : 0;
            view.SoftPityActive = SoftPityMath.Applies(rule, view.Misses);
            view.RareChanceBasePercent = rule.Enabled ? SoftPityMath.RareOrBetterPercent(config, 0) : 0.0;
            view.RareChanceNowPercent = rule.Enabled ? SoftPityMath.RareOrBetterPercent(config, view.Misses) : 0.0;
            view.GuaranteeText = BuildGuaranteeText(view);

            view.OgnikLevel = config.Modifiers.OgnikLevel;
            view.LevelName = config.LevelName;
            view.QuantityMultiplier = config.Modifiers.QuantityMultiplier;
            view.RateUps = config.RateUps;
            view.RateUpText = BuildRateUpText(view);

            BannerRule banner = config.Banner;
            view.BannerName = banner != null ? banner.Name : string.Empty;
            view.BannerPoints = banner != null ? state.GetPoints(banner.Id) : 0;
            view.PointsPerPull = banner != null ? banner.PointsPerPull : 0;
            view.ExchangeOffers = banner != null ? banner.Offers : new ExchangeOffer[0];

            double[] normal = PoolChances.ForNormalPull(config);
            double[] guaranteed = PoolChances.ForGuaranteedPull(config);
            double[] boosted = view.SoftPityActive ? SoftPityMath.Percentages(config, view.Misses) : normal;
            var rows = new List<StatueRowView>(config.Entries.Count);
            for (int i = 0; i < config.Entries.Count; i++)
            {
                PoolEntrySnapshot entry = config.Entries[i];
                bool eligible = rule.Enabled && rule.IsEligible(entry);
                double current = view.NextPullGuaranteed ? guaranteed[i] : boosted[i];
                rows.Add(new StatueRowView(entry, normal[i], guaranteed[i], eligible, current,
                    RateUpBonusFor(config.RateUps, entry.RewardId)));
            }
            view.Rows = rows;

            return view;
        }

        private static int RateUpBonusFor(IReadOnlyList<AppliedRateUp> rateUps, string rewardId)
        {
            foreach (AppliedRateUp rateUp in rateUps)
            {
                if (string.Equals(rateUp.RewardId, rewardId, StringComparison.Ordinal))
                    return rateUp.BonusPercent;
            }
            return 0;
        }

        private static string BuildRateUpText(StatueView view)
        {
            var parts = new List<string>();
            if (view.RateUps.Count > 0)
            {
                var names = new List<string>();
                foreach (AppliedRateUp rateUp in view.RateUps)
                    names.Add(rateUp.RewardName + " (+" + rateUp.BonusPercent + " %)");
                parts.Add(Texts.F("{0}: większa szansa na {1}.", view.LevelCaption, string.Join(", ", names)));
            }

            if (view.QuantityMultiplier > 1)
                parts.Add(Texts.F("Ilość nagród ×{0}.", view.QuantityMultiplier));

            return string.Join(" ", parts);
        }

        private static string BlockedReason(bool poolValid, string poolMessage, int tokens, int cost, CurrencyName currency)
        {
            if (!poolValid)
                return poolMessage;

            if ((long)tokens < cost)
            {
                long missing = (long)cost - tokens;
                return Texts.F("Za mało {0}: brakuje {1} (koszt {2}, saldo {3}).", Texts.T(currency.Many), missing, cost, tokens);
            }

            return string.Empty;
        }

        private static string BuildGuaranteeText(StatueView view)
        {
            if (!view.GuaranteeEnabled)
                return string.Empty;

            string rarity = RarityLabels.Polish(view.GuaranteeMinRarity);

            if (view.NextPullGuaranteed)
                return Texts.F("Gwarancja aktywna: następna próba przyznaje nagrodę {0} lub lepszą.", rarity);

            string text = Texts.F("Gwarancja: nagroda {0} lub lepsza najpóźniej w {1}. próbie od teraz.", rarity, view.PullsUntilGuarantee);
            if (view.MultiMayTriggerGuarantee)
                text += " " + Texts.F("Seria ×{0} może ją uruchomić.", view.MultiCount);

            if (view.SoftPityActive)
            {
                text += " " + Texts.F("Szansa na nagrodę {0} lub lepszą rośnie: teraz {1} (zwykle {2}).", rarity,
                    PoolChances.FormatPercent(view.RareChanceNowPercent), PoolChances.FormatPercent(view.RareChanceBasePercent));
            }
            else if (view.SoftPityEnabled)
            {
                text += " " + Texts.F("Szansa na nagrodę {0} lub lepszą zaczyna rosnąć po {1} nietrafieniach z rzędu.", rarity, view.SoftPityStart);
            }
            return text;
        }
    }
}
