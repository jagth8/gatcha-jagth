using System.Collections.Generic;
using System.Text;
using StatuaNagrod.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace StatuaNagrod.Demo
{
    // Prosty HUD do sceny demo: saldo żetonów, ekwipunek, ostatnie wyniki oraz przyciski dodające testowe żetony i materiały.
    // Dzięki niemu widać, że nagroda z okna statuy faktycznie trafiła do ekwipunku i że żetony schodzą z salda.
    public sealed class DemoHud : MonoBehaviour
    {
        private const int HistoryLines = 6;

        [SerializeField] private PlayerStateHolder stateHolder;
        [SerializeField] private RewardLookup rewardLookup;
        [Tooltip("Własna czcionka. Puste = wbudowana czcionka Unity.")]
        [SerializeField] private Font font;
        [SerializeField, Min(1)] private int tokensPerClick = 100;

        [Header("Materiały z potworów (test)")]
        [Tooltip("Materiały, które dodaje przycisk testowy. Puste = HUD nie pokazuje przycisku materiałów.")]
        [SerializeField] private List<MaterialDefinition> testMaterials = new List<MaterialDefinition>();
        [Tooltip("Ile sztuk każdego testowego materiału dodaje jedno kliknięcie.")]
        [SerializeField, Min(1)] private int materialsPerClick = 5;

        [Header("Waluta (opcjonalna)")]
        [Tooltip("Waluta pokazywana w HUD (nazwa). Puste = żetony. W scenie podglądu HUD bierze walutę aktualnej statuy.")]
        [SerializeField] private CurrencyDefinition currency;

        [Header("Podgląd statuy (opcjonalny)")]
        [Tooltip("Scena podglądu: okno statuy jest zawsze otwarte, a HUD ma przyciski przełączania statuy i dodawania przedmiotów.")]
        [SerializeField] private StatuePreview preview;
        [Tooltip("Przedmioty (nagrody), które można dodać do ekwipunku przyciskiem testowym. Puste = HUD nie pokazuje przycisków przedmiotów.")]
        [SerializeField] private List<RewardDefinition> testItems = new List<RewardDefinition>();
        [Tooltip("Ile sztuk wybranego przedmiotu dodaje jedno kliknięcie.")]
        [SerializeField, Min(1)] private int itemsPerClick = 1;

        [Header("Bannery (test)")]
        [Tooltip("Bannery, które przełącza przycisk testowy (po kolei, na końcu „bez banera”). Puste = HUD nie pokazuje przycisku banera.")]
        [SerializeField] private List<BannerDefinition> testBanners = new List<BannerDefinition>();

        private PlayerStateHolder holder;
        private Text bannerButtonLabel;
        private Text addTokensLabel;
        private Text statueButtonLabel;
        private Text itemButtonLabel;
        private Text addItemLabel;
        private int itemIndex;
        private Image seasonIconImage;
        private Text tokensText;
        private Text materialsText;
        private Text inventoryText;
        private Text historyText;
        private Text seasonButtonLabel;
        private Text ognikButtonLabel;
        private Text multiplierButtonLabel;

        // Najwyższy poziom Ognika w przycisku testowym (po nim wraca 0).
        private const int DemoMaxOgnikLevel = 10;

        private void Start()
        {
            holder = stateHolder != null ? stateHolder : PlayerStateHolder.Current;
            if (holder == null)
            {
                Debug.LogError("DemoHud: w scenie brakuje PlayerStateHolder.", this);
                enabled = false;
                return;
            }

            UiBuilder.EnsureEventSystem();
            BuildUi();
            holder.Changed += Refresh;
            Refresh();
        }

        private void OnDestroy()
        {
            if (holder != null)
                holder.Changed -= Refresh;
        }

        private void BuildUi()
        {
            Font usedFont = font != null ? font : UiBuilder.DefaultFont();
            // W scenie podglądu okno statuy jest cały czas otwarte, więc HUD musi leżeć nad nim, żeby jego przyciski dało się klikać.
            Canvas canvas = UiBuilder.CreateCanvas("DemoHudCanvas", transform, preview != null ? 150 : 50);

            // Lewy górny róg: saldo, podpowiedź o klawiszach i przycisk testowych żetonów.
            Image left = UiBuilder.CreateImage("Saldo", canvas.transform, new Color(0f, 0f, 0f, 0.55f), null, false);
            RectTransform leftRect = left.rectTransform;
            leftRect.anchorMin = new Vector2(0f, 1f);
            leftRect.anchorMax = new Vector2(0f, 1f);
            leftRect.pivot = new Vector2(0f, 1f);
            leftRect.anchoredPosition = new Vector2(20f, -20f);
            bool showMaterials = HasTestMaterials();
            bool showSeasons = holder.Seasons != null && holder.Seasons.Ids().Count > 0;
            float seasonY = showMaterials ? 326f : 204f;
            float panelHeight = showMaterials ? 330f : 210f;
            if (showSeasons)
                panelHeight = seasonY + 60f;

            // Dolny rząd: testowy poziom Ognika i mnożnik ilości.
            float modifiersY = showSeasons ? seasonY + 58f : (showMaterials ? 326f : 204f);
            panelHeight = modifiersY + 58f;
            bool showBanners = HasTestBanners();
            float bannerY = modifiersY + 58f;
            if (showBanners)
                panelHeight = bannerY + 58f;
            // Scena podglądu: wiersz przełączania statuy i wiersz dodawania przedmiotów pod resztą przycisków.
            bool showStatues = preview != null && preview.Count > 1;
            bool showItems = preview != null && HasTestItems();
            float nextRowY = (showBanners ? bannerY : modifiersY) + 58f;
            float statueY = nextRowY;
            if (showStatues)
                nextRowY += 58f;
            float itemY = nextRowY;
            if (showItems)
                nextRowY += 58f;
            if (showStatues || showItems)
                panelHeight = nextRowY;
            leftRect.sizeDelta = new Vector2(560f, panelHeight);

            tokensText = UiBuilder.CreateText("Zetony", left.transform, string.Empty, 32, new Color(1f, 0.90f, 0.55f),
                TextAnchor.MiddleLeft, usedFont);
            UiBuilder.PlaceTopLeft(tokensText.rectTransform, 16f, 10f, 528f, 44f);
            tokensText.horizontalOverflow = HorizontalWrapMode.Overflow;

            Text hint = UiBuilder.CreateText("Podpowiedz", left.transform,
                preview != null
                    ? "Okno statuy jest zawsze otwarte (po zamknięciu otworzy się samo).\nDodawaj żetony, materiały i przedmioty przyciskami poniżej."
                    : "WASD lub strzałki: ruch\nE przy statui: otwórz okno   •   Enter: losuj ×1   •   Esc lub E: zamknij",
                18, new Color(0.80f, 0.83f, 0.90f), TextAnchor.UpperLeft, usedFont);
            UiBuilder.PlaceTopLeft(hint.rectTransform, 16f, 60f, 528f, 76f);

            Text buttonLabel;
            Button addButton = UiBuilder.CreateButton("DodajZetony", left.transform,
                "+" + tokensPerClick + " (test)", 22, new Color(0.20f, 0.60f, 0.40f), null, usedFont,
                AddTokens, out buttonLabel);
            addTokensLabel = buttonLabel;
            UiBuilder.PlaceTopLeft((RectTransform)addButton.transform, 16f, 146f, 320f, 48f);

            if (holder.SpecialItems.Count > 0)
            {
                Text specialLabel;
                Button addSpecial = UiBuilder.CreateButton("DodajPrzedmioty", left.transform,
                    "+1 przedmiot (test)", 20, new Color(0.75f, 0.55f, 0.15f), null, usedFont,
                    AddSpecialItems, out specialLabel);
                UiBuilder.PlaceTopLeft((RectTransform)addSpecial.transform, 346f, 146f, 198f, 48f);
            }

            if (showMaterials)
            {
                Text materialsLabel;
                Button addMaterials = UiBuilder.CreateButton("DodajMaterialy", left.transform,
                    "+" + PolishText.Materials(materialsPerClick) + " (test)", 22, new Color(0.45f, 0.35f, 0.70f), null,
                    usedFont, AddMaterials, out materialsLabel);
                UiBuilder.PlaceTopLeft((RectTransform)addMaterials.transform, 16f, 204f, 320f, 48f);

                materialsText = UiBuilder.CreateText("Materialy", left.transform, string.Empty, 20,
                    new Color(0.85f, 0.88f, 0.95f), TextAnchor.UpperLeft, usedFont);
                UiBuilder.PlaceTopLeft(materialsText.rectTransform, 16f, 262f, 528f, 56f);
            }

            if (showSeasons)
            {
                Button seasonButton = UiBuilder.CreateButton("NastepnaPora", left.transform, string.Empty, 22,
                    new Color(0.25f, 0.45f, 0.75f), null, usedFont, NextSeason, out seasonButtonLabel);
                UiBuilder.PlaceTopLeft((RectTransform)seasonButton.transform, 16f, seasonY, 480f, 48f);

                // Ikona pory (jeśli pora ją ma) po lewej stronie przycisku.
                seasonIconImage = UiBuilder.CreateImage("IkonaPory", seasonButton.transform, Color.white, null, false);
                seasonIconImage.preserveAspect = true;
                UiBuilder.PlaceTopLeft(seasonIconImage.rectTransform, 8f, 6f, 36f, 36f);
                seasonIconImage.gameObject.SetActive(false);
            }

            Button ognikButton = UiBuilder.CreateButton("PoziomOgnika", left.transform, string.Empty, 20,
                new Color(0.75f, 0.42f, 0.15f), null, usedFont, NextOgnikLevel, out ognikButtonLabel);
            UiBuilder.PlaceTopLeft((RectTransform)ognikButton.transform, 16f, modifiersY, 260f, 48f);

            Button multiplierButton = UiBuilder.CreateButton("MnoznikIlosci", left.transform, string.Empty, 20,
                new Color(0.55f, 0.35f, 0.65f), null, usedFont, ToggleQuantityMultiplier, out multiplierButtonLabel);
            UiBuilder.PlaceTopLeft((RectTransform)multiplierButton.transform, 288f, modifiersY, 256f, 48f);

            if (showBanners)
            {
                Button bannerButton = UiBuilder.CreateButton("AktywnyBaner", left.transform, string.Empty, 20,
                    new Color(0.70f, 0.25f, 0.45f), null, usedFont, NextBanner, out bannerButtonLabel);
                UiBuilder.PlaceTopLeft((RectTransform)bannerButton.transform, 16f, bannerY, 528f, 48f);
            }

            if (showStatues)
            {
                Button statueButton = UiBuilder.CreateButton("NastepnaStatua", left.transform, string.Empty, 20,
                    new Color(0.30f, 0.50f, 0.55f), null, usedFont, NextStatue, out statueButtonLabel);
                UiBuilder.PlaceTopLeft((RectTransform)statueButton.transform, 16f, statueY, 528f, 48f);
            }

            if (showItems)
            {
                Button itemButton = UiBuilder.CreateButton("WybierzPrzedmiot", left.transform, string.Empty, 20,
                    new Color(0.35f, 0.45f, 0.30f), null, usedFont, NextItem, out itemButtonLabel);
                UiBuilder.PlaceTopLeft((RectTransform)itemButton.transform, 16f, itemY, 330f, 48f);

                Button addItemButton = UiBuilder.CreateButton("DodajPrzedmiot", left.transform, string.Empty, 20,
                    new Color(0.20f, 0.60f, 0.40f), null, usedFont, AddItem, out addItemLabel);
                UiBuilder.PlaceTopLeft((RectTransform)addItemButton.transform, 360f, itemY, 184f, 48f);
            }

            // Prawy górny róg: ekwipunek i ostatnie wyniki.
            Image right = UiBuilder.CreateImage("Ekwipunek", canvas.transform, new Color(0f, 0f, 0f, 0.55f), null, false);
            RectTransform rightRect = right.rectTransform;
            rightRect.anchorMin = new Vector2(1f, 1f);
            rightRect.anchorMax = new Vector2(1f, 1f);
            rightRect.pivot = new Vector2(1f, 1f);
            rightRect.anchoredPosition = new Vector2(-20f, -20f);
            rightRect.sizeDelta = new Vector2(480f, 480f);

            Text inventoryLabel = UiBuilder.CreateText("EkwipunekEtykieta", right.transform, "Ekwipunek", 24, Color.white,
                TextAnchor.MiddleLeft, usedFont);
            inventoryLabel.fontStyle = FontStyle.Bold;
            UiBuilder.PlaceTopLeft(inventoryLabel.rectTransform, 16f, 8f, 448f, 34f);

            inventoryText = UiBuilder.CreateText("EkwipunekLista", right.transform, string.Empty, 22, Color.white,
                TextAnchor.UpperLeft, usedFont);
            UiBuilder.PlaceTopLeft(inventoryText.rectTransform, 16f, 46f, 448f, 190f);

            Text historyLabel = UiBuilder.CreateText("HistoriaEtykieta", right.transform, "Ostatnie wyniki", 24,
                Color.white, TextAnchor.MiddleLeft, usedFont);
            historyLabel.fontStyle = FontStyle.Bold;
            UiBuilder.PlaceTopLeft(historyLabel.rectTransform, 16f, 244f, 448f, 34f);

            historyText = UiBuilder.CreateText("HistoriaLista", right.transform, string.Empty, 20,
                new Color(0.85f, 0.88f, 0.95f), TextAnchor.UpperLeft, usedFont);
            UiBuilder.PlaceTopLeft(historyText.rectTransform, 16f, 282f, 448f, 190f);
        }

        private void AddTokens()
        {
            if (holder != null)
                holder.AddCurrency(CurrentCurrencyDefinition(), tokensPerClick);
        }

        private void NextSeason()
        {
            if (holder != null)
                holder.AdvanceSeason();
            ReopenPreview();
        }

        // W scenie podglądu okno czyta porę, baner, poziom i mnożnik przy otwarciu, więc po ich zmianie otwieramy je od nowa.
        private void ReopenPreview()
        {
            if (preview != null)
                preview.Reopen();
        }

        private void NextStatue()
        {
            if (preview == null)
                return;

            preview.Next();
            if (holder != null)
                holder.NotifyChanged();
        }

        private bool HasTestItems()
        {
            foreach (RewardDefinition item in testItems)
            {
                if (item != null && !string.IsNullOrEmpty(item.Id))
                    return true;
            }
            return false;
        }

        private List<RewardDefinition> ValidItems()
        {
            var valid = new List<RewardDefinition>();
            foreach (RewardDefinition item in testItems)
            {
                if (item != null && !string.IsNullOrEmpty(item.Id) && !valid.Contains(item))
                    valid.Add(item);
            }
            return valid;
        }

        private void NextItem()
        {
            List<RewardDefinition> items = ValidItems();
            if (items.Count == 0)
                return;

            itemIndex = (itemIndex + 1) % items.Count;
            if (holder != null)
                holder.NotifyChanged();
        }

        private void AddItem()
        {
            List<RewardDefinition> items = ValidItems();
            if (holder == null || items.Count == 0)
                return;

            RewardDefinition item = items[Mathf.Clamp(itemIndex, 0, items.Count - 1)];
            holder.AddReward(item.Id, itemsPerClick);
        }

        // Waluta (asset) aktualnej statuy w podglądzie, inaczej pole Currency. Null = żetony.
        private CurrencyDefinition CurrentCurrencyDefinition()
        {
            if (preview != null && preview.Current != null)
                return preview.Current.Currency;

            return currency;
        }

        // Nazwa poziomu ustawiona przez autora w statui (pole „Nazwa poziomu”); bez niej neutralnie „Poziom”.
        private string CurrentLevelName()
        {
            StatueDefinition statue = preview != null ? preview.Current : null;
            if (statue == null)
            {
                if (levelStatueCache == null)
                {
                    StatueInteractable first = FindFirstObjectByType<StatueInteractable>();
                    levelStatueCache = first != null ? first.Statue : null;
                }
                statue = levelStatueCache;
            }

            string name = statue != null && statue.RateUp != null ? statue.RateUp.levelName : null;
            return string.IsNullOrWhiteSpace(name) ? "Poziom" : name.Trim();
        }

        private StatueDefinition levelStatueCache;

        // Statua, do której należy baner o danym ID: najpierw statua z podglądu, potem statuy ze sceny.
        private StatueDefinition FindBannerOwner(string bannerId)
        {
            if (string.IsNullOrEmpty(bannerId))
                return null;

            if (preview != null && preview.Current != null && preview.Current.GetBanner(bannerId) != null)
                return preview.Current;

            foreach (StatueInteractable interactable in FindObjectsByType<StatueInteractable>(FindObjectsSortMode.None))
            {
                StatueDefinition statue = interactable.Statue;
                if (statue != null && statue.GetBanner(bannerId) != null)
                    return statue;
            }
            return null;
        }

        // Waluta do napisów HUD: w scenie podglądu waluta aktualnej statuy, inaczej pole Currency, a bez niego żetony.
        private CurrencyName CurrentCurrency()
        {
            if (preview != null && preview.Current != null)
                return preview.Current.CurrencyNames;

            return currency != null ? currency.Names : CurrencyName.Tokens;
        }

        // Testowy poziom Ognika: 0, 1, ..., DemoMaxOgnikLevel, potem znów 0. W prawdziwej grze ustawia go Twój system postępu.
        private void NextOgnikLevel()
        {
            if (holder != null)
            {
                holder.SetOgnikLevel(holder.OgnikLevel >= DemoMaxOgnikLevel ? 0 : holder.OgnikLevel + 1);
                ReopenPreview();
            }
        }

        // Testowy mnożnik ilości: ×1 albo ×10.
        private void ToggleQuantityMultiplier()
        {
            if (holder != null)
            {
                holder.SetQuantityMultiplier(holder.QuantityMultiplier > 1 ? 1 : 10);
                ReopenPreview();
            }
        }

        // Testowy baner: bez banera → pierwszy → drugi → ... → znów bez banera. Każdy baner włącza się tylko swojej statuie.
        // W prawdziwej grze wybierasz go sam przez SetActiveBanner(statua, id).
        private void NextBanner()
        {
            if (holder == null)
                return;

            var ids = new List<string>();
            foreach (BannerDefinition banner in testBanners)
            {
                if (banner != null && !string.IsNullOrEmpty(banner.Id) && !ids.Contains(banner.Id))
                    ids.Add(banner.Id);
            }

            int current = -1;
            for (int i = 0; i < ids.Count; i++)
            {
                StatueDefinition owner = FindBannerOwner(ids[i]);
                if (owner != null && holder.ActiveBannerIdFor(owner) == ids[i])
                {
                    current = i;
                    holder.SetActiveBanner(owner, string.Empty);
                    break;
                }
            }

            // Bannery zablokowane brakiem klucza eventowego są pomijane.
            for (int next = current + 1; next < ids.Count; next++)
            {
                StatueDefinition nextOwner = FindBannerOwner(ids[next]);
                if (nextOwner != null && holder.SetActiveBanner(nextOwner, ids[next]))
                    break;
            }
            ReopenPreview();
        }

        private bool HasTestBanners()
        {
            foreach (BannerDefinition banner in testBanners)
            {
                if (banner != null && !string.IsNullOrEmpty(banner.Id))
                    return true;
            }
            return false;
        }

        private string ActiveBannerName()
        {
            foreach (BannerDefinition banner in testBanners)
            {
                if (banner == null || string.IsNullOrEmpty(banner.Id))
                    continue;

                StatueDefinition owner = FindBannerOwner(banner.Id);
                if (owner != null && holder.ActiveBannerIdFor(owner) == banner.Id)
                    return banner.DisplayName;
            }
            return "brak";
        }

        // Salda pozostałych walut w jednym wierszu, np. „ · Monety: 20”. Pusto, gdy holder zna tylko jedną walutę.
        private string OtherBalancesText()
        {
            var text = new StringBuilder();
            CurrencyDefinition shown = CurrentCurrencyDefinition();
            foreach (CurrencyDefinition other in holder.Currencies)
            {
                if (other == null || other == shown || string.IsNullOrEmpty(other.Id))
                    continue;

                text.Append("  <size=18>").Append(other.Names.Title).Append(": ").Append(holder.GetBalance(other)).Append("</size>");
            }
            return text.ToString();
        }

        private bool HasTestMaterials()
        {
            foreach (MaterialDefinition material in testMaterials)
            {
                if (material != null && !string.IsNullOrEmpty(material.Id))
                    return true;
            }
            return false;
        }

        // Daje po 1 sztuce każdego przedmiotu specjalnego z listy w PlayerStateHolder (do testów).
        private void AddSpecialItems()
        {
            if (holder == null)
                return;

            foreach (SpecialItemDefinition item in holder.SpecialItems)
            {
                if (item != null && !string.IsNullOrEmpty(item.Id))
                    holder.AddSpecialItem(item.Id, 1);
            }
        }

        private void AddMaterials()
        {
            if (holder == null)
                return;

            foreach (MaterialDefinition material in testMaterials)
            {
                if (material != null && !string.IsNullOrEmpty(material.Id))
                    holder.AddMaterial(material.Id, materialsPerClick);
            }
        }

        // „Łuska Smoka ×5, Kieł Wilka ×5”. Nieznane ID pokazujemy jako samo ID, żeby nic nie zniknęło.
        private string DescribeMaterials(PlayerState state)
        {
            var names = new Dictionary<string, string>();
            foreach (MaterialDefinition material in testMaterials)
            {
                if (material != null && !string.IsNullOrEmpty(material.Id) && !names.ContainsKey(material.Id))
                    names.Add(material.Id, material.DisplayName);
            }

            var text = new StringBuilder();
            foreach (MaterialEntry entry in state.materials)
            {
                if (entry.amount <= 0)
                    continue;

                string name;
                if (!names.TryGetValue(entry.materialId, out name))
                    name = entry.materialId;

                if (text.Length > 0)
                    text.Append(", ");
                text.Append(name).Append(" ×").Append(entry.amount);
            }
            return text.Length == 0 ? "Materiały: brak" : "Materiały: " + text;
        }

        private void Refresh()
        {
            PlayerState state = holder.State;
            RewardLookup lookup = rewardLookup != null ? rewardLookup : RewardLookup.Current;

            CurrencyName names = CurrentCurrency();
            tokensText.text = names.Title + ": <b>" + holder.GetBalance(CurrentCurrencyDefinition()) + "</b>" +
                              OtherBalancesText() + "   (prób: " + state.totalPulls + ")";
            if (addTokensLabel != null)
                addTokensLabel.text = "+" + names.Format(tokensPerClick) + " (test)";

            if (statueButtonLabel != null && preview != null && preview.Current != null)
                statueButtonLabel.text = "Statua: " + preview.Current.DisplayName + "  (klik: następna)";

            if (itemButtonLabel != null)
            {
                List<RewardDefinition> items = ValidItems();
                if (items.Count > 0)
                {
                    RewardDefinition item = items[Mathf.Clamp(itemIndex, 0, items.Count - 1)];
                    itemButtonLabel.text = "Przedmiot: " + item.DisplayName + "  (klik: następny)";
                    if (addItemLabel != null)
                        addItemLabel.text = "+" + itemsPerClick + " do ekwipunku";
                }
            }

            if (materialsText != null)
                materialsText.text = DescribeMaterials(state);

            if (ognikButtonLabel != null)
                ognikButtonLabel.text = CurrentLevelName() + ": poz. " + holder.OgnikLevel + "  (klik: +1)";
            if (multiplierButtonLabel != null)
                multiplierButtonLabel.text = "Ilość: ×" + holder.QuantityMultiplier + "  (klik: zmień)";

            if (bannerButtonLabel != null)
                bannerButtonLabel.text = "Baner: " + ActiveBannerName() + "  (klik: następny)";

            if (seasonButtonLabel != null)
            {
                string seasonName = string.IsNullOrEmpty(holder.ActiveSeasonId) ? "pula podstawowa" : holder.ActiveSeasonName;
                seasonButtonLabel.text = "Pora: " + seasonName + "  (kliknij: następna)";

                Sprite seasonIcon = holder.Seasons != null ? holder.Seasons.IconOf(holder.ActiveSeasonId) : null;
                if (seasonIconImage != null)
                {
                    UiBuilder.SetSprite(seasonIconImage, seasonIcon);
                    seasonIconImage.gameObject.SetActive(seasonIcon != null);
                }
            }

            var inventory = new StringBuilder();
            foreach (InventoryEntry entry in state.inventory)
            {
                if (inventory.Length > 0)
                    inventory.Append('\n');

                string name = lookup != null ? lookup.NameOf(entry.rewardId) : entry.rewardId;
                string color = lookup != null ? ColorHex(lookup, entry.rewardId) : "#FFFFFF";
                inventory.Append("<color=").Append(color).Append('>').Append(name).Append("</color>   ×")
                    .Append(entry.amount);
            }
            inventoryText.text = inventory.Length == 0
                ? (preview != null
                    ? "<color=#9AA0AA>Pusty. Wylosuj nagrodę albo dodaj przedmiot przyciskiem.</color>"
                    : "<color=#9AA0AA>Pusty. Podejdź do statuy i wylosuj nagrodę.</color>")
                : inventory.ToString();

            var history = new StringBuilder();
            int shown = 0;
            for (int i = state.history.Count - 1; i >= 0 && shown < HistoryLines; i--, shown++)
            {
                PullRecord record = state.history[i];
                if (history.Length > 0)
                    history.Append('\n');

                string name = lookup != null ? lookup.NameOf(record.rewardId) : record.rewardId;
                history.Append('#').Append(record.number).Append("  ").Append(name).Append("  +").Append(record.amount);
                if (record.guaranteed)
                    history.Append("  (gwarancja)");
            }
            historyText.text = history.Length == 0 ? "<color=#9AA0AA>Brak losowań.</color>" : history.ToString();
        }

        private static string ColorHex(RewardLookup lookup, string rewardId)
        {
            return "#" + ColorUtility.ToHtmlStringRGB(lookup.ColorOf(rewardId));
        }
    }
}
