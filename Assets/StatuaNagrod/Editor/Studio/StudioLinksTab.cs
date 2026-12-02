using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace StatuaNagrod.EditorTools
{
    // Zakładka „Powiązania”: mapa „gdzie występuje dana nagroda” oraz lista problemów
    // (nagroda nigdzie nieużywana, materiał bez potwora, statua bez puli). Tylko do odczytu.
    internal sealed class StudioLinksTab : StudioTab
    {
        private readonly Dictionary<string, UnityEngine.Object> assetsByKey = new Dictionary<string, UnityEngine.Object>();
        private LinkMapResult map;
        private List<LinkReward> rewards = new List<LinkReward>();
        private string selectedKey = string.Empty;
        private VisualElement listHost;
        private VisualElement detailHost;

        public StudioLinksTab(StudioContext context) : base(context)
        {
        }

        public override void OnSearchChanged()
        {
            RenderList();
        }

        public override void Rebuild()
        {
            Content.Clear();
            listHost = null;
            detailHost = null;
            VisualElement page = StudioUi.Div("sn-page");
            Content.Add(page);

            LinkInput input = BuildInput();
            map = LinkMap.Build(input);
            rewards = input.Rewards;

            if (rewards.Count == 0)
            {
                page.Add(StudioUi.Text(Loc.T("W projekcie nie ma jeszcze żadnych nagród (Create → Statua Nagród → Nagroda)."), "sn-empty"));
                return;
            }

            page.Add(StudioUi.Callout(CalloutKind.Info,
                Loc.T("Mapa pokazuje, gdzie w projekcie występuje każda nagroda: w której puli (i w jakiej porze), w drobach z których materiałów i w ręcznych kombinacjach. Wybierz nagrodę z listy po lewej.")));

            BuildProblems(page);

            VisualElement columns = StudioUi.Row("sn-two-cols");
            page.Add(columns);

            VisualElement left = StudioUi.Div("sn-col-left");
            VisualElement leftBody;
            left.Add(StudioUi.Card(Loc.T("Nagrody"), out leftBody));
            listHost = StudioUi.Div();
            leftBody.Add(listHost);
            columns.Add(left);

            VisualElement right = StudioUi.Div("sn-col-right");
            detailHost = StudioUi.Div();
            right.Add(detailHost);
            columns.Add(right);

            BuildMonsters(page);

            RenderList();
            RenderDetail();
        }

        // ---------------------------------------------------------------- dane z projektu

        private LinkInput BuildInput()
        {
            assetsByKey.Clear();
            var input = new LinkInput();

            foreach (RewardDefinition reward in LoadAll<RewardDefinition>())
            {
                string key = KeyOf(reward);
                input.Rewards.Add(new LinkReward(key, reward.DisplayName, reward.Rarity));
            }

            foreach (RewardPool pool in LoadAll<RewardPool>())
            {
                var rewardKeys = new List<string>();
                foreach (PoolEntry entry in pool.Entries)
                {
                    if (entry != null && entry.reward != null)
                        rewardKeys.Add(KeyOf(entry.reward));
                }
                input.Pools.Add(new LinkPool(KeyOf(pool), pool.DisplayName, rewardKeys));
            }

            var materials = LoadAll<MaterialDefinition>();
            foreach (MaterialDefinition material in materials)
            {
                var dropKeys = new List<string>();
                foreach (MaterialDrop drop in material.Drops)
                {
                    if (drop != null && drop.reward != null)
                        dropKeys.Add(KeyOf(drop.reward));
                }
                input.Materials.Add(new LinkMaterial(KeyOf(material), material.DisplayName, material.MonsterName, dropKeys));
            }

            foreach (StatueDefinition statue in LoadAll<StatueDefinition>())
                input.Statues.Add(BuildStatue(statue, materials));

            return input;
        }

        private LinkStatue BuildStatue(StatueDefinition statue, List<MaterialDefinition> allMaterials)
        {
            var pools = new List<LinkPoolUse>();
            if (statue.BasePool != null)
                pools.Add(new LinkPoolUse(KeyOf(statue.BasePool), string.Empty));

            foreach (SeasonPoolSlot slot in statue.SeasonPools)
            {
                if (slot != null && slot.pool != null)
                    pools.Add(new LinkPoolUse(KeyOf(slot.pool), slot.seasonId ?? string.Empty));
            }

            // Statua z włączonym „przyjmuj wszystkie materiały” przyjmuje każdy materiał z projektu,
            // nawet jeśli jej lista nie zdążyła się jeszcze uzupełnić.
            var accepted = new List<string>();
            if (statue.AcceptAllMaterials)
            {
                foreach (MaterialDefinition material in allMaterials)
                    accepted.Add(KeyOf(material));
            }
            else
            {
                foreach (MaterialDefinition material in statue.AcceptedMaterials)
                {
                    if (material != null)
                        accepted.Add(KeyOf(material));
                }
            }

            var combinationRewards = new List<string>();
            foreach (MaterialCombination combination in statue.ManualCombinations)
            {
                if (combination == null || combination.drops == null)
                    continue;

                foreach (MaterialDrop drop in combination.drops)
                {
                    if (drop != null && drop.reward != null)
                        combinationRewards.Add(KeyOf(drop.reward));
                }
            }

            return new LinkStatue(KeyOf(statue), statue.DisplayName, pools, accepted, combinationRewards);
        }

        private string KeyOf(UnityEngine.Object asset)
        {
            string path = AssetDatabase.GetAssetPath(asset);
            if (string.IsNullOrEmpty(path))
                path = asset.name;

            assetsByKey[path] = asset;
            return path;
        }

        private static List<T> LoadAll<T>() where T : UnityEngine.Object
        {
            var result = new List<T>();
            string[] guids = AssetDatabase.FindAssets("t:" + typeof(T).Name);
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var asset = AssetDatabase.LoadAssetAtPath<T>(path);
                if (asset != null)
                    result.Add(asset);
            }
            return result;
        }

        private void PingKey(string key)
        {
            UnityEngine.Object asset;
            if (assetsByKey.TryGetValue(key, out asset) && asset != null)
                StudioUi.Ping(asset);
        }

        // ---------------------------------------------------------------- problemy

        private void BuildProblems(VisualElement page)
        {
            if (map.Problems.Count == 0)
            {
                page.Add(StudioUi.Callout(CalloutKind.Ok, Loc.T("Brak problemów w powiązaniach: każda nagroda i materiał jest gdzieś użyty.")));
                return;
            }

            VisualElement body;
            page.Add(StudioUi.Card(Loc.F("Do sprawdzenia ({0})", map.Problems.Count), out body));

            foreach (LinkProblem problem in map.Problems)
            {
                CalloutKind kind = IsSerious(problem.Kind) ? CalloutKind.Warning : CalloutKind.Info;
                VisualElement line = StudioUi.Row("sn-problem-row");
                VisualElement callout = StudioUi.Callout(kind, problem.Message);
                callout.AddToClassList("sn-grow");
                line.Add(callout);

                string key = problem.Key;
                line.Add(StudioUi.Btn(Loc.T("Pokaż"), () => PingKey(key), Loc.T("Zaznacza ten element w oknie Project."), false, true));
                body.Add(line);
            }
        }

        private static bool IsSerious(LinkProblemKind kind)
        {
            return kind == LinkProblemKind.StatueNoPool || kind == LinkProblemKind.MaterialNoDrops;
        }

        // ---------------------------------------------------------------- lista nagród

        private void RenderList()
        {
            if (listHost == null)
                return;

            listHost.Clear();

            int shown = 0;
            foreach (LinkReward reward in rewards)
            {
                if (!SearchText.Matches(Ctx.Search, reward.Name, EditorText.Rarity(reward.Rarity)))
                    continue;

                shown++;
                LinkReward captured = reward;
                int count = map.UsagesOf(reward.Key).Count;

                VisualElement item = StudioUi.Row("sn-list-item");
                if (reward.Key == selectedKey)
                    item.AddToClassList("sn-selected");

                Label chip;
                VisualElement chipRoot = StudioUi.Chip(reward.Rarity, out chip);
                chipRoot.AddToClassList("sn-gap-right");
                item.Add(chipRoot);

                item.Add(StudioUi.Text(reward.Name, "sn-grow"));

                Label badge = StudioUi.Text(count.ToString(), "sn-badge");
                if (count == 0)
                    badge.AddToClassList("sn-badge-zero");
                badge.tooltip = count == 0 ? Loc.T("Ta nagroda nie występuje nigdzie.") : Loc.T("W tylu miejscach występuje ta nagroda.");
                item.Add(badge);

                item.RegisterCallback<ClickEvent>(evt =>
                {
                    selectedKey = captured.Key;
                    RenderList();
                    RenderDetail();
                });
                listHost.Add(item);
            }

            if (shown == 0)
                listHost.Add(StudioUi.Text(Loc.T("Nic nie pasuje do wyszukiwania."), "sn-empty"));
        }

        // ---------------------------------------------------------------- szczegóły nagrody

        private void RenderDetail()
        {
            if (detailHost == null)
                return;

            detailHost.Clear();

            LinkReward selected = null;
            foreach (LinkReward reward in rewards)
            {
                if (reward.Key == selectedKey)
                {
                    selected = reward;
                    break;
                }
            }

            VisualElement body;
            if (selected == null)
            {
                detailHost.Add(StudioUi.Card(Loc.T("Występuje w:"), out body));
                body.Add(StudioUi.Text(Loc.T("Wybierz nagrodę z listy po lewej."), "sn-muted"));
                return;
            }

            detailHost.Add(StudioUi.Card(Loc.F("„{0}” występuje w:", selected.Name), out body));

            VisualElement header = StudioUi.Row();
            Label chip;
            VisualElement chipRoot = StudioUi.Chip(selected.Rarity, out chip);
            chipRoot.AddToClassList("sn-gap-right");
            header.Add(chipRoot);
            string rewardKey = selected.Key;
            header.Add(StudioUi.Btn(Loc.T("Pokaż nagrodę w Project"), () => PingKey(rewardKey), null, false, true));
            body.Add(header);

            IReadOnlyList<LinkUsage> usages = map.UsagesOf(selected.Key);
            if (usages.Count == 0)
            {
                body.Add(StudioUi.Callout(CalloutKind.Warning,
                    Loc.T("Ta nagroda nie występuje w żadnej puli, drobach materiału ani ręcznej kombinacji. Gracz jej nie dostanie.")));
                return;
            }

            foreach (LinkUsage usage in usages)
            {
                VisualElement line = StudioUi.Row("sn-usage-row");
                line.Add(StudioUi.Text(KindLabel(usage.Kind), "sn-badge", "sn-gap-right"));
                line.Add(StudioUi.Text(usage.Text, "sn-grow"));

                string sourceKey = usage.SourceKey;
                line.Add(StudioUi.Btn(Loc.T("Pokaż"), () => PingKey(sourceKey), null, false, true));
                body.Add(line);
            }
        }

        private static string KindLabel(LinkUsageKind kind)
        {
            switch (kind)
            {
                case LinkUsageKind.Pool: return Loc.T("Pula");
                case LinkUsageKind.MaterialDrop: return Loc.T("Materiał");
                case LinkUsageKind.Combination: return Loc.T("Kombinacja");
                default: return kind.ToString();
            }
        }

        // ---------------------------------------------------------------- potwory i materiały

        private void BuildMonsters(VisualElement page)
        {
            if (map.Monsters.Count == 0)
                return;

            VisualElement body;
            page.Add(StudioUi.Card(Loc.T("Potwory → materiały"), out body));

            foreach (LinkMonsterGroup group in map.Monsters)
            {
                string title = string.IsNullOrEmpty(group.MonsterName) ? Loc.T("(materiały bez potwora)") : group.MonsterName;
                var foldout = new Foldout { text = title + " (" + group.Materials.Count + ")", value = false };
                foreach (LinkMaterial material in group.Materials)
                {
                    VisualElement line = StudioUi.Row("sn-usage-row");
                    line.Add(StudioUi.Text(material.Name, "sn-grow"));
                    line.Add(StudioUi.Text(Loc.F("{0} nagród w drobach", material.DropRewardKeys.Count), "sn-muted", "sn-mini", "sn-gap-right"));

                    string key = material.Key;
                    line.Add(StudioUi.Btn(Loc.T("Pokaż"), () => PingKey(key), null, false, true));
                    foldout.Add(line);
                }
                body.Add(foldout);
            }
        }
    }
}
