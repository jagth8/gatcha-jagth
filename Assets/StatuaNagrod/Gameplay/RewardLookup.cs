using System.Collections.Generic;
using UnityEngine;

namespace StatuaNagrod.Gameplay
{
    // Zamienia ID nagrody (to jest w zapisie i ekwipunku) z powrotem na nazwę, ikonę i rzadkość do pokazania w oknach.
    // Statua rejestruje tu swoje nagrody sama, więc lista w Inspectorze jest opcjonalna:
    // wpisz tu dodatkowe nagrody, które chcesz widzieć w ekwipunku, a nie pochodzą z żadnej statuy w scenie.
    [DisallowMultipleComponent]
    public sealed class RewardLookup : MonoBehaviour
    {
        public static RewardLookup Current { get; private set; }

        [SerializeField] private List<RewardDefinition> rewards = new List<RewardDefinition>();

        private readonly Dictionary<string, RewardDefinition> byId = new Dictionary<string, RewardDefinition>();

        public bool TryGet(string rewardId, out RewardDefinition reward)
        {
            reward = null;
            if (string.IsNullOrEmpty(rewardId))
                return false;
            return byId.TryGetValue(rewardId, out reward);
        }

        // Nazwa dla gracza. Gdy nagroda jest nieznana, pokazujemy samo ID, żeby nic nie zniknęło z ekwipunku.
        public string NameOf(string rewardId)
        {
            RewardDefinition reward;
            return TryGet(rewardId, out reward) ? reward.DisplayName : rewardId;
        }

        public Color ColorOf(string rewardId)
        {
            RewardDefinition reward;
            return TryGet(rewardId, out reward) ? RarityColors.For(reward.Rarity) : RarityColors.For(Rarity.Common);
        }

        public Sprite IconOf(string rewardId)
        {
            RewardDefinition reward;
            return TryGet(rewardId, out reward) ? reward.Icon : null;
        }

        public void Register(RewardDefinition reward)
        {
            if (reward == null || string.IsNullOrEmpty(reward.Id))
                return;
            byId[reward.Id] = reward;
        }

        // Rejestruje wszystkie nagrody z puli podstawowej i z pul pór tej statuy.
        public void RegisterStatue(StatueDefinition statue)
        {
            if (statue == null)
                return;

            RegisterPool(statue.BasePool);
            foreach (SeasonPoolSlot slot in statue.SeasonPools)
            {
                if (slot != null)
                    RegisterPool(slot.pool);
            }

            // Nagrody z materiałów (tabele materiałów i ręczne kombinacje) też trafiają do ekwipunku.
            foreach (MaterialDefinition material in statue.AcceptedMaterials)
            {
                if (material != null)
                    RegisterDrops(material.Drops);
            }
            foreach (MaterialCombination combination in statue.ManualCombinations)
            {
                if (combination != null)
                    RegisterDrops(combination.drops);
            }
        }

        private void RegisterDrops(IReadOnlyList<MaterialDrop> drops)
        {
            if (drops == null)
                return;

            foreach (MaterialDrop drop in drops)
            {
                if (drop != null)
                    Register(drop.reward);
            }
        }

        private void RegisterPool(RewardPool pool)
        {
            if (pool == null)
                return;

            foreach (PoolEntry entry in pool.Entries)
            {
                if (entry != null)
                    Register(entry.reward);
            }
        }

        private void Awake()
        {
            Current = this;
            foreach (RewardDefinition reward in rewards)
                Register(reward);
        }

        private void OnDestroy()
        {
            if (Current == this)
                Current = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = null;
        }
    }
}
