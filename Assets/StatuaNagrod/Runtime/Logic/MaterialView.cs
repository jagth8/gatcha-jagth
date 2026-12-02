using System;
using System.Collections.Generic;
using System.Text;

namespace StatuaNagrod
{
    // Jeden materiał na liście okna: ile gracz ma sztuk, ile włożył i czy można zmienić ilość.
    public sealed class MaterialSlotView
    {
        internal MaterialSlotView(string materialId, string name, string monsterName, int owned, int count,
            bool canIncrease, bool canDecrease)
        {
            MaterialId = materialId;
            Name = name;
            MonsterName = monsterName;
            Owned = owned;
            Count = count;
            CanIncrease = canIncrease;
            CanDecrease = canDecrease;
        }

        public string MaterialId { get; }
        public string Name { get; }
        public string MonsterName { get; }
        public int Owned { get; }

        // Ile sztuk tego materiału włożono.
        public int Count { get; }

        public bool Selected
        {
            get { return Count > 0; }
        }

        // Można dołożyć sztukę: gracz ma jeszcze taką w kieszeni, jest miejsce na sztuki i (dla nowego rodzaju) na rodzaj.
        public bool CanIncrease { get; }

        // Można odjąć sztukę (włożony materiał można zawsze wyjąć).
        public bool CanDecrease { get; }

        // Zgodność ze starym oknem „włóż / wyjmij”: włożony można wyjąć, nowy włożyć.
        public bool CanToggle
        {
            get { return Count > 0 || CanIncrease; }
        }
    }

    // Jeden wiersz podglądu puli policzonej z włożonych materiałów.
    public sealed class MaterialPoolRowView
    {
        internal MaterialPoolRowView(string rewardName, Rarity rarity, int amount, double percent, bool isMixBonus = false)
        {
            IsMixBonus = isMixBonus;
            RewardName = rewardName;
            Rarity = rarity;
            Amount = amount;
            Percent = percent;
            PercentText = PoolChances.FormatPercent(percent);
        }

        public string RewardName { get; }
        public Rarity Rarity { get; }
        public int Amount { get; }
        public double Percent { get; }
        public string PercentText { get; }

        // true: nagroda wypada tylko dzięki mieszance (drop „tylko w mieszance” albo „tylko razem z”).
        public bool IsMixBonus { get; }
    }

    // Wszystko, co okno gracza pokazuje w widoku materiałów. Czysty C#, bez Unity, więc da się to przetestować.
    public sealed class MaterialView
    {
        public static string NothingSelectedHint { get { return Texts.T("Włóż materiały, a statua policzy pulę."); } }

        private MaterialView()
        {
        }

        public IReadOnlyList<MaterialSlotView> Slots { get; private set; }

        // Ile różnych materiałów włożono.
        public int SelectedCount { get; private set; }
        public int MaxMaterials { get; private set; }

        // Ile sztuk włożono łącznie i ile wolno naraz.
        public int TotalPieces { get; private set; }
        public int MaxPieces { get; private set; }

        // Ile losowań wykona statua po użyciu: włożone sztuki × losowania na sztukę.
        public int Draws { get; private set; }

        // Wybór słowami, np. „Łuska Smoka ×5, Kieł Wilka ×3”. Pusty, gdy nic nie włożono.
        public string SelectionText { get; private set; }

        // Czy z włożonych materiałów da się policzyć pulę.
        public bool PoolValid { get; private set; }

        // Czy pula pochodzi z ręcznej kombinacji ustawionej w edytorze.
        public bool IsManualPool { get; private set; }

        // Podpowiedź albo powód, dla którego puli nie ma.
        public string PoolMessage { get; private set; }

        public IReadOnlyList<MaterialPoolRowView> PoolRows { get; private set; }

        public bool CanUse { get; private set; }

        // Pusty tekst, gdy CanUse == true.
        public string UseBlockedReason { get; private set; }

        // Wersja „po jednej sztuce każdego z listy”.
        public static MaterialView Create(PlayerState state, MaterialConfig config, IReadOnlyList<string> selectedIds)
        {
            var stacks = new List<MaterialStack>();
            if (selectedIds != null)
            {
                for (int i = 0; i < selectedIds.Count; i++)
                    stacks.Add(new MaterialStack(selectedIds[i], 1));
            }
            return Create(state, config, stacks);
        }

        public static MaterialView Create(PlayerState state, MaterialConfig config, IReadOnlyList<MaterialStack> selection)
        {
            if (state == null)
                throw new ArgumentNullException("state");
            if (config == null)
                throw new ArgumentNullException("config");

            // Wybór ograniczamy do materiałów, które statua jeszcze zna (po zmianie projektu stare ID są pomijane),
            // bez powtórzeń i tylko z ilością co najmniej 1.
            var selected = new List<MaterialStack>();
            var counts = new Dictionary<string, int>(StringComparer.Ordinal);
            long total = 0;
            if (selection != null)
            {
                for (int i = 0; i < selection.Count; i++)
                {
                    string id = selection[i].MaterialId ?? string.Empty;
                    int count = selection[i].Count;
                    if (config.Find(id) != null && count >= 1 && !counts.ContainsKey(id))
                    {
                        counts[id] = count;
                        selected.Add(new MaterialStack(id, count));
                        total += count;
                    }
                }
            }

            int totalPieces = (int)Math.Min(total, int.MaxValue);

            var slots = new List<MaterialSlotView>();
            var text = new StringBuilder();
            foreach (MaterialSnapshot material in config.Materials)
            {
                int owned = state.GetMaterialAmount(material.Id);
                int count;
                counts.TryGetValue(material.Id, out count);
                bool canIncrease = owned > count && totalPieces < config.MaxPieces &&
                                   (count > 0 || selected.Count < config.MaxMaterials);
                slots.Add(new MaterialSlotView(material.Id, material.Name, material.MonsterName, owned, count,
                    canIncrease, count > 0));
            }

            foreach (MaterialStack stack in selected)
            {
                if (text.Length > 0)
                    text.Append(", ");
                text.Append(config.Find(stack.MaterialId).Name).Append(" ×").Append(stack.Count);
            }

            var view = new MaterialView
            {
                Slots = slots,
                SelectedCount = selected.Count,
                MaxMaterials = config.MaxMaterials,
                TotalPieces = totalPieces,
                MaxPieces = config.MaxPieces,
                Draws = (int)Math.Min((long)totalPieces * config.DrawsPerMaterial, int.MaxValue),
                SelectionText = text.ToString(),
                PoolRows = new List<MaterialPoolRowView>(),
                UseBlockedReason = string.Empty
            };

            if (selected.Count == 0)
            {
                view.PoolValid = false;
                view.PoolMessage = NothingSelectedHint;
                view.UseBlockedReason = NothingSelectedHint;
                return view;
            }

            MaterialPoolResult result = MaterialPoolBuilder.BuildWeighted(config, selected);
            if (!result.Success)
            {
                view.PoolValid = false;
                view.PoolMessage = result.Message;
                view.UseBlockedReason = result.Message;
                return view;
            }

            view.PoolValid = true;
            view.IsManualPool = result.Pool.IsManual;
            view.PoolMessage = string.Empty;

            var rows = new List<MaterialPoolRowView>();
            for (int i = 0; i < result.Pool.Entries.Count; i++)
            {
                PoolEntrySnapshot entry = result.Pool.Entries[i];
                rows.Add(new MaterialPoolRowView(entry.RewardName, entry.Rarity, entry.Amount,
                    result.Pool.Percentages[i], result.Pool.MixEntries[i]));
            }
            view.PoolRows = rows;

            if (total > config.MaxPieces)
            {
                view.CanUse = false;
                view.UseBlockedReason = Texts.F("Za dużo sztuk: najwyżej {0} naraz.", config.MaxPieces);
                return view;
            }

            foreach (MaterialStack stack in selected)
            {
                int owned = state.GetMaterialAmount(stack.MaterialId);
                if (owned >= stack.Count)
                    continue;

                view.CanUse = false;
                view.UseBlockedReason = Texts.F("Brakuje materiału „{0}”: potrzeba {1}, masz {2}.",
                    config.Find(stack.MaterialId).Name, stack.Count, owned);
                return view;
            }

            view.CanUse = true;
            return view;
        }
    }
}
