using System;
using System.Collections.Generic;

namespace StatuaNagrod
{
    // Ile sztuk danej nagrody gracz ma w ekwipunku.
    [Serializable]
    public class InventoryEntry
    {
        public string rewardId;
        public int amount;
    }

    // Ile sztuk danego materiału (z pokonanych potworów) gracz ma w swojej kieszeni materiałów.
    [Serializable]
    public class MaterialEntry
    {
        public string materialId;
        public int amount;
    }

    // Punkty jednego banera (do wymiany na nagrody).
    [Serializable]
    public class SpecialItemEntry
    {
        public string itemId;
        public int amount;
    }

    // Klucz eventowy pobrany z serwera twórcy. Odblokowuje baner do chwili wygaśnięcia (UTC, w tickach).
    [Serializable]
    public class EventKeyEntry
    {
        public string keyId;
        public string displayName;
        public string bannerId;
        public long expiresUtcTicks;
    }

    // Okno czasowe pory albo banera ustawione przez serwer (nadpisuje okno z assetu). Daty w UTC (DateWindow.Format).
    [Serializable]
    public class WindowOverrideEntry
    {
        public string id;
        public string startUtc;
        public string endUtc;
    }

    [Serializable]
    public class BannerPointsEntry
    {
        public string bannerId;
        public int points;
    }

    // Saldo jednej waluty (np. kryształów). Żetony (pusty identyfikator) leżą w polu PlayerState.tokens, nie tutaj.
    [Serializable]
    public class CurrencyBalanceEntry
    {
        public string currencyId;
        public int amount;
    }

    // Aktywny baner jednej statuy. Dzięki temu dwie statuy mogą mieć jednocześnie różne aktywne bannery.
    [Serializable]
    public class StatueBannerEntry
    {
        public string statueId;
        public string bannerId;
    }

    // Licznik gwarancji jednej statuy: ile prób z rzędu nie trafiło rzadkiej nagrody.
    [Serializable]
    public class StatueProgress
    {
        public string statueId;
        public int missesSinceRare;

        // Gwarancja 50/50 banera: ostatnia nagroda „rzadka lub lepsza” nie była wyróżniona, więc następna będzie.
        public bool lostFeatured;
    }

    // Jeden wpis historii wyników.
    [Serializable]
    public class PullRecord
    {
        public long number;
        public string statueId;
        public string seasonId;
        public string rewardId;
        public int amount;
        public Rarity rarity;
        public bool guaranteed;

        public PullRecord Clone()
        {
            return (PullRecord)MemberwiseClone();
        }
    }

    // Stan gracza: to się zmienia w trakcie gry i trafia do zapisu. Definicje (ScriptableObject) pozostają nietknięte.
    // Używamy list zamiast słowników, bo JsonUtility (zapis w etapie E) nie obsługuje słowników.
    [Serializable]
    public class PlayerState
    {
        public const int MaxHistory = 50;

        public int tokens;
        public long totalPulls;
        public List<InventoryEntry> inventory = new List<InventoryEntry>();
        public List<StatueProgress> progress = new List<StatueProgress>();
        public List<PullRecord> history = new List<PullRecord>();   // najstarszy wpis jest pierwszy
        public List<MaterialEntry> materials = new List<MaterialEntry>();   // osobna kieszeń na materiały z potworów
        public string currentSeasonId = string.Empty;   // aktualna pora roku w świecie gry (puste = pula podstawowa)
        public List<BannerPointsEntry> bannerPoints = new List<BannerPointsEntry>();   // punkty wymiany osobno dla każdego banera
        public string activeBannerId = string.Empty;   // aktywny baner (puste = brak); ustawia gra przez SetActiveBanner
        public List<CurrencyBalanceEntry> currencyBalances = new List<CurrencyBalanceEntry>();   // salda walut innych niż żetony
        public List<StatueBannerEntry> statueBanners = new List<StatueBannerEntry>();   // aktywny baner osobno dla każdej statuy
        public List<SpecialItemEntry> specialItems = new List<SpecialItemEntry>();   // przedmioty kluczowe (np. złoty klucz)
        public List<EventKeyEntry> eventKeys = new List<EventKeyEntry>();   // klucze eventowe z serwera
        public List<WindowOverrideEntry> seasonOverrides = new List<WindowOverrideEntry>();   // okna pór z serwera
        public List<WindowOverrideEntry> bannerOverrides = new List<WindowOverrideEntry>();   // okna banerów z serwera
        public int ognikLevel;   // poziom Ognika: zwiększa szansę wybranych nagród statuy (RateUpSettings); 0 = bez bonusu

        // Saldo waluty o danym identyfikatorze. Pusty identyfikator to żetony (pole tokens).
        public int GetBalance(string currencyId)
        {
            if (string.IsNullOrEmpty(currencyId))
                return tokens;

            CurrencyBalanceEntry entry = FindBalance(currencyId);
            return entry != null ? entry.amount : 0;
        }

        // Dodaje (albo odejmuje) z salda. Wynik zawsze mieści się w 0..int.MaxValue.
        public void AddBalance(string currencyId, long amount)
        {
            if (string.IsNullOrEmpty(currencyId))
            {
                tokens = ClampBalance((long)tokens + amount);
                return;
            }

            CurrencyBalanceEntry entry = FindBalance(currencyId);
            if (entry == null)
            {
                if (amount <= 0)
                    return;
                entry = new CurrencyBalanceEntry { currencyId = currencyId, amount = 0 };
                currencyBalances.Add(entry);
            }
            entry.amount = ClampBalance((long)entry.amount + amount);
        }

        // Pobiera całą kwotę albo nic: gdy salda brakuje (lub kwota jest ujemna), nic się nie zmienia.
        public bool TrySpend(string currencyId, int amount)
        {
            if (amount < 0 || GetBalance(currencyId) < amount)
                return false;

            AddBalance(currencyId, -(long)amount);
            return true;
        }

        private CurrencyBalanceEntry FindBalance(string currencyId)
        {
            foreach (var entry in currencyBalances)
            {
                if (entry != null && entry.currencyId == currencyId)
                    return entry;
            }
            return null;
        }

        private static int ClampBalance(long value)
        {
            if (value < 0)
                return 0;
            return value > int.MaxValue ? int.MaxValue : (int)value;
        }

        // Ustawia aktywny baner statuy. Pusty bannerId usuwa wpis (statua wraca do starego pola activeBannerId albo do braku banera).
        public void SetActiveBanner(string statueId, string bannerId)
        {
            if (string.IsNullOrEmpty(statueId))
                return;

            for (int i = 0; i < statueBanners.Count; i++)
            {
                if (statueBanners[i] == null || statueBanners[i].statueId != statueId)
                    continue;

                if (string.IsNullOrEmpty(bannerId))
                    statueBanners.RemoveAt(i);
                else
                    statueBanners[i].bannerId = bannerId;
                return;
            }

            if (!string.IsNullOrEmpty(bannerId))
                statueBanners.Add(new StatueBannerEntry { statueId = statueId, bannerId = bannerId });
        }

        // Aktywny baner statuy: jej własny wpis. Bez wpisu działa stare, wspólne activeBannerId, ale tylko gdy statua ma taki baner.
        public string GetActiveBannerId(string statueId, Func<string, bool> statueHasBanner)
        {
            if (!string.IsNullOrEmpty(statueId))
            {
                foreach (var entry in statueBanners)
                {
                    if (entry != null && entry.statueId == statueId && !string.IsNullOrEmpty(entry.bannerId))
                        return entry.bannerId;
                }
            }

            if (!string.IsNullOrEmpty(activeBannerId) && statueHasBanner != null && statueHasBanner(activeBannerId))
                return activeBannerId;

            return string.Empty;
        }

        public int GetAmount(string rewardId)
        {
            foreach (var entry in inventory)
            {
                if (entry.rewardId == rewardId)
                    return entry.amount;
            }
            return 0;
        }

        // Duplikaty zwiększają ilość przedmiotu, który już jest w ekwipunku.
        public void AddReward(string rewardId, int amount)
        {
            if (amount <= 0)
                return;

            foreach (var entry in inventory)
            {
                if (entry.rewardId != rewardId)
                    continue;

                entry.amount = (int)Math.Min((long)entry.amount + amount, int.MaxValue);
                return;
            }
            inventory.Add(new InventoryEntry { rewardId = rewardId, amount = amount });
        }

        public int GetMaterialAmount(string materialId)
        {
            foreach (var entry in materials)
            {
                if (entry.materialId == materialId)
                    return entry.amount;
            }
            return 0;
        }

        // Duplikaty zwiększają ilość materiału, który już jest w kieszeni.
        public void AddMaterial(string materialId, int amount)
        {
            if (amount <= 0)
                return;

            foreach (var entry in materials)
            {
                if (entry.materialId != materialId)
                    continue;

                entry.amount = (int)Math.Min((long)entry.amount + amount, int.MaxValue);
                return;
            }
            materials.Add(new MaterialEntry { materialId = materialId, amount = amount });
        }

        // Zabiera materiał. Gdy go brakuje, nic nie zmienia i zwraca false. Wpis z ilością 0 znika.
        public bool TryRemoveMaterial(string materialId, int amount)
        {
            if (amount <= 0)
                return false;

            for (int i = 0; i < materials.Count; i++)
            {
                MaterialEntry entry = materials[i];
                if (entry.materialId != materialId)
                    continue;

                if (entry.amount < amount)
                    return false;

                entry.amount -= amount;
                if (entry.amount == 0)
                    materials.RemoveAt(i);
                return true;
            }
            return false;
        }

        public int GetSpecialAmount(string itemId)
        {
            foreach (var entry in specialItems)
            {
                if (entry.itemId == itemId)
                    return entry.amount;
            }
            return 0;
        }

        public void AddSpecial(string itemId, int amount)
        {
            if (amount <= 0 || string.IsNullOrEmpty(itemId))
                return;

            foreach (var entry in specialItems)
            {
                if (entry.itemId != itemId)
                    continue;

                entry.amount = (int)Math.Min((long)entry.amount + amount, int.MaxValue);
                return;
            }
            specialItems.Add(new SpecialItemEntry { itemId = itemId, amount = amount });
        }

        // Gdy brakuje sztuk, nic nie zmienia i zwraca false. Wpis z ilością 0 znika.
        public bool TryRemoveSpecial(string itemId, int amount)
        {
            if (amount <= 0)
                return false;

            for (int i = 0; i < specialItems.Count; i++)
            {
                SpecialItemEntry entry = specialItems[i];
                if (entry.itemId != itemId)
                    continue;

                if (entry.amount < amount)
                    return false;

                entry.amount -= amount;
                if (entry.amount == 0)
                    specialItems.RemoveAt(i);
                return true;
            }
            return false;
        }

        // Bez duplikatów: ten sam klucz zostaje jeden, wygrywa późniejsza data wygaśnięcia.
        // Zwraca true, gdy klucz jest nowy albo przedłużony.
        public bool AddEventKey(EventKeyEntry key)
        {
            if (key == null || string.IsNullOrEmpty(key.keyId))
                return false;

            foreach (var entry in eventKeys)
            {
                if (entry.keyId != key.keyId)
                    continue;

                if (key.expiresUtcTicks <= entry.expiresUtcTicks)
                    return false;

                entry.displayName = key.displayName ?? string.Empty;
                entry.bannerId = key.bannerId ?? string.Empty;
                entry.expiresUtcTicks = key.expiresUtcTicks;
                return true;
            }
            eventKeys.Add(new EventKeyEntry
            {
                keyId = key.keyId,
                displayName = key.displayName ?? string.Empty,
                bannerId = key.bannerId ?? string.Empty,
                expiresUtcTicks = key.expiresUtcTicks
            });
            return true;
        }

        public WindowOverrideEntry FindSeasonOverride(string seasonId)
        {
            return FindOverride(seasonOverrides, seasonId);
        }

        public WindowOverrideEntry FindBannerOverride(string bannerId)
        {
            return FindOverride(bannerOverrides, bannerId);
        }

        public void SetSeasonOverride(string seasonId, string startUtc, string endUtc)
        {
            SetOverride(seasonOverrides, seasonId, startUtc, endUtc);
        }

        public void SetBannerOverride(string bannerId, string startUtc, string endUtc)
        {
            SetOverride(bannerOverrides, bannerId, startUtc, endUtc);
        }

        private static WindowOverrideEntry FindOverride(List<WindowOverrideEntry> list, string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;
            foreach (WindowOverrideEntry entry in list)
            {
                if (entry != null && entry.id == id)
                    return entry;
            }
            return null;
        }

        private static void SetOverride(List<WindowOverrideEntry> list, string id, string startUtc, string endUtc)
        {
            if (string.IsNullOrEmpty(id))
                return;
            WindowOverrideEntry entry = FindOverride(list, id);
            if (entry == null)
            {
                entry = new WindowOverrideEntry { id = id };
                list.Add(entry);
            }
            entry.startUtc = startUtc ?? string.Empty;
            entry.endUtc = endUtc ?? string.Empty;
        }

        private static List<WindowOverrideEntry> CleanOverrides(List<WindowOverrideEntry> source)
        {
            var result = new List<WindowOverrideEntry>();
            if (source == null)
                return result;
            foreach (WindowOverrideEntry entry in source)
            {
                if (entry == null || string.IsNullOrEmpty(entry.id))
                    continue;
                bool invalid;
                DateWindow.Parse(entry.startUtc, entry.endUtc, out invalid);
                if (invalid)
                    continue;
                SetOverride(result, entry.id, entry.startUtc, entry.endUtc);
            }
            return result;
        }

        private static List<WindowOverrideEntry> CopyOverrides(List<WindowOverrideEntry> source)
        {
            var result = new List<WindowOverrideEntry>();
            if (source == null)
                return result;
            foreach (WindowOverrideEntry entry in source)
            {
                if (entry != null)
                    result.Add(new WindowOverrideEntry { id = entry.id, startUtc = entry.startUtc, endUtc = entry.endUtc });
            }
            return result;
        }

        // Usuwa klucze, które wygasły. Zwraca, ile usunął.
        public int PruneExpired(long nowUtcTicks)
        {
            return eventKeys.RemoveAll(e => e.expiresUtcTicks <= nowUtcTicks);
        }

        public bool HasActiveEventKey(string keyId, long nowUtcTicks)
        {
            if (string.IsNullOrEmpty(keyId))
                return false;

            foreach (var entry in eventKeys)
            {
                if (entry.keyId == keyId && entry.expiresUtcTicks > nowUtcTicks)
                    return true;
            }
            return false;
        }

        public int GetMisses(string statueId)
        {
            foreach (var entry in progress)
            {
                if (entry.statueId == statueId)
                    return entry.missesSinceRare;
            }
            return 0;
        }

        public void SetMisses(string statueId, int value)
        {
            foreach (var entry in progress)
            {
                if (entry.statueId != statueId)
                    continue;

                entry.missesSinceRare = value;
                return;
            }
            progress.Add(new StatueProgress { statueId = statueId, missesSinceRare = value });
        }

        public int GetPoints(string bannerId)
        {
            foreach (var entry in bannerPoints)
            {
                if (entry.bannerId == bannerId)
                    return entry.points;
            }
            return 0;
        }

        // Dodaje punkty banera (wartość ujemna i zero nic nie robią).
        public void AddPoints(string bannerId, int amount)
        {
            if (amount <= 0 || string.IsNullOrEmpty(bannerId))
                return;

            foreach (var entry in bannerPoints)
            {
                if (entry.bannerId != bannerId)
                    continue;

                entry.points = (int)Math.Min((long)entry.points + amount, int.MaxValue);
                return;
            }
            bannerPoints.Add(new BannerPointsEntry { bannerId = bannerId, points = amount });
        }

        // Zabiera punkty banera. Gdy ich brakuje, nic nie zmienia i zwraca false.
        public bool TrySpendPoints(string bannerId, int amount)
        {
            if (amount <= 0)
                return false;

            for (int i = 0; i < bannerPoints.Count; i++)
            {
                BannerPointsEntry entry = bannerPoints[i];
                if (entry.bannerId != bannerId)
                    continue;

                if (entry.points < amount)
                    return false;

                entry.points -= amount;
                if (entry.points == 0)
                    bannerPoints.RemoveAt(i);
                return true;
            }
            return false;
        }

        public bool GetLostFeatured(string statueId)
        {
            foreach (var entry in progress)
            {
                if (entry.statueId == statueId)
                    return entry.lostFeatured;
            }
            return false;
        }

        public void SetLostFeatured(string statueId, bool value)
        {
            foreach (var entry in progress)
            {
                if (entry.statueId != statueId)
                    continue;

                entry.lostFeatured = value;
                return;
            }
            if (value)
                progress.Add(new StatueProgress { statueId = statueId, lostFeatured = true });
        }

        // Dopisuje wynik i trzyma tylko ostatnie MaxHistory wpisów.
        public void AddHistory(PullRecord record)
        {
            history.Add(record);
            int extra = history.Count - MaxHistory;
            if (extra > 0)
                history.RemoveRange(0, extra);
        }

        // Naprawia stan wczytany z pliku, który ktoś mógł zmienić ręcznie albo który się uszkodził:
        // ujemne liczby zerowane, puste i zdublowane wpisy usuwane (duplikaty się sumują), historia przycięta do MaxHistory.
        public void Sanitize()
        {
            if (tokens < 0)
                tokens = 0;
            if (totalPulls < 0)
                totalPulls = 0;
            if (currentSeasonId == null)
                currentSeasonId = string.Empty;
            if (ognikLevel < 0)
                ognikLevel = 0;
            if (activeBannerId == null)
                activeBannerId = string.Empty;

            List<InventoryEntry> oldInventory = inventory;
            inventory = new List<InventoryEntry>();
            if (oldInventory != null)
            {
                foreach (var entry in oldInventory)
                {
                    if (entry != null && !string.IsNullOrEmpty(entry.rewardId))
                        AddReward(entry.rewardId, entry.amount);
                }
            }

            List<MaterialEntry> oldMaterials = materials;
            materials = new List<MaterialEntry>();
            if (oldMaterials != null)
            {
                foreach (var entry in oldMaterials)
                {
                    if (entry != null && !string.IsNullOrEmpty(entry.materialId))
                        AddMaterial(entry.materialId, entry.amount);
                }
            }

            List<SpecialItemEntry> oldSpecial = specialItems;
            specialItems = new List<SpecialItemEntry>();
            if (oldSpecial != null)
            {
                foreach (var entry in oldSpecial)
                {
                    if (entry != null && !string.IsNullOrEmpty(entry.itemId))
                        AddSpecial(entry.itemId, entry.amount);
                }
            }

            List<EventKeyEntry> oldKeys = eventKeys;
            eventKeys = new List<EventKeyEntry>();
            if (oldKeys != null)
            {
                foreach (var entry in oldKeys)
                    AddEventKey(entry);
            }

            seasonOverrides = CleanOverrides(seasonOverrides);
            bannerOverrides = CleanOverrides(bannerOverrides);

            List<BannerPointsEntry> oldPoints = bannerPoints;
            bannerPoints = new List<BannerPointsEntry>();
            if (oldPoints != null)
            {
                foreach (var entry in oldPoints)
                {
                    if (entry != null && !string.IsNullOrEmpty(entry.bannerId))
                        AddPoints(entry.bannerId, entry.points);
                }
            }

            List<CurrencyBalanceEntry> oldBalances = currencyBalances;
            currencyBalances = new List<CurrencyBalanceEntry>();
            if (oldBalances != null)
            {
                foreach (var entry in oldBalances)
                {
                    if (entry != null && !string.IsNullOrEmpty(entry.currencyId))
                        AddBalance(entry.currencyId, Math.Max(0, entry.amount));
                }
            }

            List<StatueBannerEntry> oldBanners = statueBanners;
            statueBanners = new List<StatueBannerEntry>();
            if (oldBanners != null)
            {
                foreach (var entry in oldBanners)
                {
                    if (entry != null && !string.IsNullOrEmpty(entry.statueId) && !string.IsNullOrEmpty(entry.bannerId))
                        SetActiveBanner(entry.statueId, entry.bannerId);
                }
            }

            List<StatueProgress> oldProgress = progress;
            progress = new List<StatueProgress>();
            if (oldProgress != null)
            {
                foreach (var entry in oldProgress)
                {
                    if (entry == null || string.IsNullOrEmpty(entry.statueId))
                        continue;

                    bool seen = false;
                    foreach (var kept in progress)
                    {
                        if (kept.statueId == entry.statueId)
                        {
                            seen = true;
                            break;
                        }
                    }
                    if (seen)
                        continue;

                    progress.Add(new StatueProgress
                    {
                        statueId = entry.statueId,
                        missesSinceRare = Math.Max(0, entry.missesSinceRare),
                        lostFeatured = entry.lostFeatured
                    });
                }
            }

            List<PullRecord> oldHistory = history;
            history = new List<PullRecord>();
            if (oldHistory != null)
            {
                foreach (var record in oldHistory)
                {
                    if (record == null)
                        continue;
                    if (!Enum.IsDefined(typeof(Rarity), record.rarity))
                        record.rarity = Rarity.Common;
                    if (record.amount < 0)
                        record.amount = 0;
                    history.Add(record);
                }
            }
            int extra = history.Count - MaxHistory;
            if (extra > 0)
                history.RemoveRange(0, extra);
        }

        public PlayerState Clone()
        {
            var copy = new PlayerState();
            copy.CopyFrom(this);
            return copy;
        }

        // Kopiuje cały stan z innego obiektu (głęboko, bez dzielenia list).
        public void CopyFrom(PlayerState other)
        {
            tokens = other.tokens;
            totalPulls = other.totalPulls;
            currentSeasonId = other.currentSeasonId ?? string.Empty;
            ognikLevel = other.ognikLevel;
            activeBannerId = other.activeBannerId ?? string.Empty;

            inventory = new List<InventoryEntry>(other.inventory.Count);
            foreach (var entry in other.inventory)
                inventory.Add(new InventoryEntry { rewardId = entry.rewardId, amount = entry.amount });

            progress = new List<StatueProgress>(other.progress.Count);
            foreach (var entry in other.progress)
                progress.Add(new StatueProgress { statueId = entry.statueId, missesSinceRare = entry.missesSinceRare, lostFeatured = entry.lostFeatured });

            history = new List<PullRecord>(other.history.Count);
            foreach (var record in other.history)
                history.Add(record.Clone());

            bannerPoints = new List<BannerPointsEntry>(other.bannerPoints.Count);
            foreach (var entry in other.bannerPoints)
                bannerPoints.Add(new BannerPointsEntry { bannerId = entry.bannerId, points = entry.points });

            currencyBalances = new List<CurrencyBalanceEntry>();
            if (other.currencyBalances != null)
            {
                foreach (var entry in other.currencyBalances)
                {
                    if (entry != null)
                        currencyBalances.Add(new CurrencyBalanceEntry { currencyId = entry.currencyId, amount = entry.amount });
                }
            }

            statueBanners = new List<StatueBannerEntry>();
            if (other.statueBanners != null)
            {
                foreach (var entry in other.statueBanners)
                {
                    if (entry != null)
                        statueBanners.Add(new StatueBannerEntry { statueId = entry.statueId, bannerId = entry.bannerId });
                }
            }

            specialItems = new List<SpecialItemEntry>();
            if (other.specialItems != null)
            {
                foreach (var entry in other.specialItems)
                {
                    if (entry != null)
                        specialItems.Add(new SpecialItemEntry { itemId = entry.itemId, amount = entry.amount });
                }
            }

            eventKeys = new List<EventKeyEntry>();
            if (other.eventKeys != null)
            {
                foreach (var entry in other.eventKeys)
                {
                    if (entry != null)
                        eventKeys.Add(new EventKeyEntry { keyId = entry.keyId, displayName = entry.displayName, bannerId = entry.bannerId, expiresUtcTicks = entry.expiresUtcTicks });
                }
            }

            seasonOverrides = CopyOverrides(other.seasonOverrides);
            bannerOverrides = CopyOverrides(other.bannerOverrides);

            materials = new List<MaterialEntry>(other.materials.Count);
            foreach (var entry in other.materials)
                materials.Add(new MaterialEntry { materialId = entry.materialId, amount = entry.amount });
        }
    }
}
