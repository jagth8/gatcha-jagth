using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace StatuaNagrod.EditorTools
{
    // Grupy obrazków w zakładce „Grafiki”.
    public enum ArtGroup
    {
        Statue = 0,
        Banner = 1,
        Season = 2,
        Pool = 3,
        Reward = 4,
        Material = 5,
        Currency = 6
    }

    // Jedno miejsce na obrazek: asset, nazwa jego pola typu Sprite i podpis w oknie.
    public sealed class ArtSlot
    {
        public ArtGroup Group;
        public UnityEngine.Object Owner;
        public string Property;
        public string Label;
        public string Tooltip;
    }

    // Zbiera wszystkie miejsca na własne grafiki dla statuy (czysta logika, bez rysowania, więc da się ją testować).
    public static class StudioArtSlots
    {
        public static List<ArtSlot> Collect(StatueDefinition statue, SeasonCatalog catalog, IEnumerable<MaterialDefinition> materials)
        {
            var slots = new List<ArtSlot>();

            if (statue != null)
            {
                slots.Add(new ArtSlot
                {
                    Group = ArtGroup.Statue,
                    Owner = statue,
                    Property = "portrait",
                    Label = Loc.T("Portret statuy"),
                    Tooltip = Loc.T("Mały portret obok tytułu okna statuy. Puste = portret z ikony puli albo brak.")
                });
                slots.Add(new ArtSlot
                {
                    Group = ArtGroup.Statue,
                    Owner = statue,
                    Property = "windowBackground",
                    Label = Loc.T("Tło okna statuy"),
                    Tooltip = Loc.T("Tło całego okna tej statuy. Puste = wspólne tło z komponentu okna (Panel Sprite).")
                });

                if (statue.Currency != null)
                {
                    slots.Add(new ArtSlot
                    {
                        Group = ArtGroup.Currency,
                        Owner = statue.Currency,
                        Property = "icon",
                        Label = statue.CurrencyNames.Title,
                        Tooltip = Loc.T("Ikona waluty obok salda w oknie statuy. Puste = sam tekst.")
                    });
                }

                var banners = new List<BannerDefinition>();
                foreach (BannerDefinition banner in statue.Banners)
                {
                    if (banner != null && !banners.Contains(banner))
                        banners.Add(banner);
                }

                foreach (BannerDefinition banner in banners)
                {
                    slots.Add(new ArtSlot
                    {
                        Group = ArtGroup.Banner,
                        Owner = banner,
                        Property = "bannerArt",
                        Label = banner.DisplayName,
                        Tooltip = Loc.T("Obrazek banera w pasku banera i w panelu wymiany. Puste = sam tekst.")
                    });
                }

                var pools = new List<RewardPool>();
                AddPool(pools, statue.BasePool);
                foreach (SeasonPoolSlot slot in statue.SeasonPools)
                {
                    if (slot != null)
                        AddPool(pools, slot.pool);
                }
                foreach (BannerDefinition banner in banners)
                    AddPool(pools, banner.Pool);

                var rewards = new List<RewardDefinition>();
                foreach (RewardPool pool in pools)
                {
                    foreach (PoolEntry entry in pool.Entries)
                    {
                        if (entry != null)
                            AddReward(rewards, entry.reward);
                    }
                }
                foreach (BannerDefinition banner in banners)
                {
                    foreach (RewardDefinition featured in banner.FeaturedRewards)
                        AddReward(rewards, featured);
                    foreach (BannerExchangeOffer offer in banner.ExchangeOffers)
                    {
                        if (offer != null)
                            AddReward(rewards, offer.reward);
                    }
                }

                AddSeasons(slots, catalog);

                foreach (RewardPool pool in pools)
                {
                    slots.Add(new ArtSlot
                    {
                        Group = ArtGroup.Pool,
                        Owner = pool,
                        Property = "icon",
                        Label = pool.DisplayName,
                        Tooltip = Loc.T("Ikona puli. Okno statuy użyje jej jako portretu, gdy statua nie ma własnego.")
                    });
                }

                foreach (RewardDefinition reward in rewards)
                {
                    slots.Add(new ArtSlot
                    {
                        Group = ArtGroup.Reward,
                        Owner = reward,
                        Property = "icon",
                        Label = reward.DisplayName,
                        Tooltip = Loc.T("Ikona nagrody w oknie losowania i w efekcie lotu nagrody. Puste = sam kolor rzadkości.")
                    });
                }
            }
            else
            {
                AddSeasons(slots, catalog);
            }

            if (materials != null)
            {
                var seen = new List<MaterialDefinition>();
                foreach (MaterialDefinition material in materials)
                {
                    if (material == null || seen.Contains(material))
                        continue;

                    seen.Add(material);
                    slots.Add(new ArtSlot
                    {
                        Group = ArtGroup.Material,
                        Owner = material,
                        Property = "icon",
                        Label = material.DisplayName,
                        Tooltip = Loc.T("Ikona materiału dla Twojej gry (np. ekwipunku). Okno statuy jeszcze jej nie rysuje.")
                    });
                }
            }

            return Order(slots);
        }

        // Slot pasuje do wpisanego w nagłówku tekstu (nazwa, bez rozróżniania wielkości liter). Pusty tekst pasuje do wszystkiego.
        public static bool Matches(ArtSlot slot, string search)
        {
            string needle = (search ?? string.Empty).Trim();
            if (needle.Length == 0)
                return true;

            return slot != null && slot.Label != null &&
                   slot.Label.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static void AddSeasons(List<ArtSlot> slots, SeasonCatalog catalog)
        {
            if (catalog == null)
                return;

            var seen = new List<SeasonDefinition>();
            foreach (SeasonDefinition season in catalog.Seasons)
            {
                if (season == null || seen.Contains(season))
                    continue;

                seen.Add(season);
                string id = string.IsNullOrEmpty(season.Id) ? string.Empty : " (" + season.Id + ")";
                slots.Add(new ArtSlot
                {
                    Group = ArtGroup.Season,
                    Owner = season,
                    Property = "icon",
                    Label = season.DisplayName + id,
                    Tooltip = Loc.T("Ikona pory roku obok jej nazwy w oknie statuy i w HUD. Puste = sam tekst.")
                });
            }
        }

        private static void AddPool(List<RewardPool> pools, RewardPool pool)
        {
            if (pool != null && !pools.Contains(pool))
                pools.Add(pool);
        }

        private static void AddReward(List<RewardDefinition> rewards, RewardDefinition reward)
        {
            if (reward != null && !rewards.Contains(reward))
                rewards.Add(reward);
        }

        // Grupy idą w stałej kolejności. Statua i pory zachowują kolejność z danych, reszta jest po nazwie.
        // OrderBy jest stabilne (List.Sort nie jest), więc równe nazwy nie zamieniają się miejscami.
        private static List<ArtSlot> Order(List<ArtSlot> slots)
        {
            var result = new List<ArtSlot>();
            foreach (ArtGroup group in Enum.GetValues(typeof(ArtGroup)))
            {
                IEnumerable<ArtSlot> inGroup = slots.Where(slot => slot.Group == group);
                if (group != ArtGroup.Statue && group != ArtGroup.Season)
                    inGroup = inGroup.OrderBy(slot => slot.Label, StringComparer.OrdinalIgnoreCase);
                result.AddRange(inGroup);
            }
            return result;
        }
    }
}
