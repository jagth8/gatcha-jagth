using System.Collections.Generic;

namespace StatuaNagrod
{
    // Zamienia przedmiot specjalny (ScriptableObject) na migawkę SpecialItemConfig dla wybranej statuy.
    public static class SpecialItemConfigFactory
    {
        public static SpecialItemConfig FromItem(SpecialItemDefinition item, StatueDefinition statue)
        {
            var entries = new List<PoolEntrySnapshot>();
            if (item.Pool != null)
            {
                foreach (var entry in item.Pool.Entries)
                {
                    if (entry == null)
                        continue;

                    RewardDefinition reward = entry.reward;
                    entries.Add(new PoolEntrySnapshot(
                        reward != null ? reward.Id : string.Empty,
                        reward != null ? reward.DisplayName : "(brak nagrody)",
                        reward != null ? reward.Rarity : Rarity.Common,
                        entry.amount,
                        entry.weight));
                }
            }

            string statueId = statue != null ? statue.Id : string.Empty;
            string statueName = statue != null ? statue.DisplayName : string.Empty;
            var chest = new PullConfig(statueId, statueName, item.DisplayName, string.Empty, 1, 1,
                GuaranteeRule.Off, entries);

            var accepted = new List<string>();
            foreach (StatueDefinition accept in item.AcceptedStatues)
            {
                if (accept != null)
                    accepted.Add(accept.Id);
            }

            return new SpecialItemConfig(item.Id, item.DisplayName, item.ConsumePerUse, accepted, chest, item.DrawsPerUse);
        }
    }
}
