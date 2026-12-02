using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace StatuaNagrod.Gameplay
{
    // Widok „Wymiana” w oknie statuy: nieprzezroczysta nakładka na panel (legacy Text i UiBuilder, tak jak MaterialPanel).
    // Pokazuje punkty aktywnego banera i jego oferty: nagroda, ilość sztuk, koszt w punktach i przycisk „Wymień”.
    // Niczego nie liczy: dane dostaje w StatueView, a kliknięcie „Wymień” oddaje oknu przez onExchange (ID nagrody).
    // Ikon nagród okno jeszcze nie rysuje.
    internal sealed class ExchangePanel
    {
        // Tyle wysokości potrzebuje nakładka. Okno statuy powiększa panel do tej wysokości, gdy jest niższy.
        public const float PreferredHeight = 560f;

        private const float Pad = 24f;
        private const float RowHeight = 52f;
        private const float RowGap = 4f;
        private const float ListY = 100f;
        private const float ListHeight = 260f;
        private const float ResultLabelY = 372f;
        private const float ResultY = 394f;
        private const float ResultHeight = 50f;
        private const float MessageY = 448f;
        private const float MessageHeight = 40f;
        private const float ButtonsY = 496f;
        private const float ButtonHeight = 56f;

        private static readonly Color OverlayColor = new Color(0.11f, 0.12f, 0.17f, 1f);
        private static readonly Color RowColor = new Color(1f, 1f, 1f, 0.07f);
        private static readonly Color ViewportColor = new Color(0f, 0f, 0f, 0.25f);
        private static readonly Color MutedColor = new Color(0.62f, 0.65f, 0.72f, 1f);
        private static readonly Color WarnColor = new Color(1f, 0.72f, 0.30f, 1f);
        private static readonly Color ErrorColor = new Color(1f, 0.42f, 0.42f, 1f);
        private static readonly Color PointsColor = new Color(1f, 0.90f, 0.55f, 1f);
        private static readonly Color ExchangeColor = new Color(0.20f, 0.55f, 0.40f, 1f);

        private sealed class OfferRowUi
        {
            public string rewardId;
            public int pointCost;
            public Image background;
            public Text cost;
            public Button button;
        }

        private readonly Font font;
        private readonly Sprite buttonSprite;
        private readonly Sprite rowSprite;
        private readonly Action<string> onExchange;
        private readonly float innerWidth;

        private readonly GameObject root;
        private readonly Text titleText;
        private readonly Image bannerArtImage;
        private readonly Text subtitleText;
        private readonly RectTransform listContent;
        private readonly ScrollRect listScroll;
        private readonly Text resultText;
        private readonly Text messageText;

        private readonly List<OfferRowUi> offerRows = new List<OfferRowUi>();

        public ExchangePanel(RectTransform panel, Font font, Sprite buttonSprite, Sprite rowSprite,
            Action<string> onExchange, Action onBack)
        {
            this.font = font != null ? font : UiBuilder.DefaultFont();
            this.buttonSprite = buttonSprite;
            this.rowSprite = rowSprite;
            this.onExchange = onExchange;
            innerWidth = panel.sizeDelta.x - 2f * Pad;

            Image overlay = UiBuilder.CreateImage("WymianaNakladka", panel, OverlayColor, null, true);
            UiBuilder.Stretch(overlay.rectTransform, 0f, 0f, 0f, 0f);
            root = overlay.gameObject;
            Transform parent = overlay.transform;

            titleText = UiBuilder.CreateText("Tytul", parent, string.Empty, 36, Color.white, TextAnchor.MiddleCenter, this.font);
            titleText.fontStyle = FontStyle.Bold;
            UiBuilder.PlaceTopLeft(titleText.rectTransform, Pad, 20f, innerWidth, 44f);

            bannerArtImage = UiBuilder.CreateImage("ObrazekBanera", parent, Color.white, null, false);
            UiBuilder.PlaceTopLeft(bannerArtImage.rectTransform, Pad, 8f, 96f, 56f);
            bannerArtImage.preserveAspect = true;
            bannerArtImage.gameObject.SetActive(false);

            subtitleText = UiBuilder.CreateText("Podtytul", parent, string.Empty, 22, PointsColor, TextAnchor.MiddleCenter, this.font);
            UiBuilder.PlaceTopLeft(subtitleText.rectTransform, Pad, 66f, innerWidth, 28f);

            Image listBackground = UiBuilder.CreateImage("ListaOfert", parent, ViewportColor, null, true);
            UiBuilder.PlaceTopLeft(listBackground.rectTransform, Pad, ListY, innerWidth, ListHeight);

            RectTransform viewport = UiBuilder.CreateRect("Okno", listBackground.rectTransform);
            UiBuilder.Stretch(viewport, 0f, 0f, 0f, 0f);
            viewport.gameObject.AddComponent<RectMask2D>();

            listContent = UiBuilder.CreateRect("Zawartosc", viewport);
            UiBuilder.PlaceTopLeft(listContent, 0f, 0f, innerWidth, 10f);

            listScroll = listBackground.gameObject.AddComponent<ScrollRect>();
            listScroll.viewport = viewport;
            listScroll.content = listContent;
            listScroll.horizontal = false;
            listScroll.vertical = true;
            listScroll.movementType = ScrollRect.MovementType.Clamped;
            listScroll.scrollSensitivity = 30f;

            Text resultLabel = UiBuilder.CreateText("WynikEtykieta", parent, "Ostatnia wymiana", 20, MutedColor,
                TextAnchor.MiddleLeft, this.font);
            UiBuilder.PlaceTopLeft(resultLabel.rectTransform, Pad, ResultLabelY, innerWidth, 22f);

            resultText = UiBuilder.CreateText("Wynik", parent, string.Empty, 22, Color.white, TextAnchor.UpperLeft, this.font);
            UiBuilder.PlaceTopLeft(resultText.rectTransform, Pad, ResultY, innerWidth, ResultHeight);

            messageText = UiBuilder.CreateText("Komunikat", parent, string.Empty, 18, ErrorColor, TextAnchor.UpperLeft, this.font);
            UiBuilder.PlaceTopLeft(messageText.rectTransform, Pad, MessageY, innerWidth, MessageHeight);

            const float backWidth = 180f;
            Text backLabel;
            Button backButton = UiBuilder.CreateButton("PrzyciskWroc", parent, "Wróć", 22, new Color(0.36f, 0.38f, 0.44f),
                buttonSprite, this.font, () => { if (onBack != null) onBack(); }, out backLabel);
            UiBuilder.PlaceTopLeft((RectTransform)backButton.transform, Pad + innerWidth - backWidth, ButtonsY, backWidth, ButtonHeight);

            root.SetActive(false);
        }

        public bool IsVisible
        {
            get { return root != null && root.activeSelf; }
        }

        // bannerArt: własny obrazek banera (opcjonalny). Pokazuje się w lewym górnym rogu nagłówka.
        public void Show(StatueView view, Sprite bannerArt = null)
        {
            titleText.text = Texts.F("Wymiana: {0}", view.BannerName);
            UiBuilder.SetSprite(bannerArtImage, bannerArt);
            bannerArtImage.gameObject.SetActive(bannerArt != null);
            RebuildRows(view);
            root.SetActive(true);
            listScroll.verticalNormalizedPosition = 1f;
        }

        public void Hide()
        {
            root.SetActive(false);
        }

        // result: gotowy tekst ostatniej wymiany albo podpowiedź; errorText: komunikat o błędzie albo pusty.
        public void Refresh(StatueView view, string result, string errorText)
        {
            int points = view.BannerPoints;
            subtitleText.text = Texts.F("Punkty: {0}", points) + (view.PointsPerPull > 0
                ? "  •  " + Texts.F("+{0} za każdą próbę losowania", view.PointsPerPull)
                : string.Empty);

            // Liczba ofert nie zmienia się w trakcie otwartego okna (baner jest ustalany przy otwarciu), więc tylko odświeżamy wiersze.
            for (int i = 0; i < offerRows.Count; i++)
            {
                OfferRowUi row = offerRows[i];
                bool affordable = points >= row.pointCost;
                row.button.interactable = affordable;
                row.cost.color = affordable ? Color.white : WarnColor;
            }

            resultText.text = result ?? string.Empty;
            messageText.text = errorText ?? string.Empty;
        }

        private void RebuildRows(StatueView view)
        {
            for (int i = listContent.childCount - 1; i >= 0; i--)
            {
                GameObject old = listContent.GetChild(i).gameObject;
                old.SetActive(false);
                UnityEngine.Object.Destroy(old);
            }
            offerRows.Clear();

            const float buttonWidth = 150f;
            const float costWidth = 140f;
            float buttonX = innerWidth - 8f - buttonWidth;
            float costX = buttonX - 12f - costWidth;

            IReadOnlyList<ExchangeOffer> offers = view.ExchangeOffers;
            for (int i = 0; i < offers.Count; i++)
            {
                ExchangeOffer offer = offers[i];

                Image background = UiBuilder.CreateImage("Oferta " + (i + 1), listContent, RowColor, rowSprite, false);
                UiBuilder.PlaceTopLeft(background.rectTransform, 0f, i * (RowHeight + RowGap), innerWidth, RowHeight);

                Image bar = UiBuilder.CreateImage("Rzadkosc", background.transform, RarityColors.For(offer.Rarity), null, false);
                UiBuilder.PlaceTopLeft(bar.rectTransform, 0f, 0f, 6f, RowHeight);

                Text name = UiBuilder.CreateText("Nazwa", background.transform, offer.RewardName + "  ×" + offer.Amount, 22,
                    RarityColors.For(offer.Rarity), TextAnchor.MiddleLeft, font);
                UiBuilder.PlaceTopLeft(name.rectTransform, 18f, 0f, costX - 30f, RowHeight);

                Text cost = UiBuilder.CreateText("Koszt", background.transform, Texts.F("{0} pkt", offer.PointCost), 22, Color.white,
                    TextAnchor.MiddleRight, font);
                UiBuilder.PlaceTopLeft(cost.rectTransform, costX, 0f, costWidth, RowHeight);

                string id = offer.RewardId;
                Text buttonLabel;
                Button button = UiBuilder.CreateButton("Wymien", background.transform, "Wymień", 20, ExchangeColor,
                    buttonSprite, font, () => { if (onExchange != null) onExchange(id); }, out buttonLabel);
                UiBuilder.PlaceTopLeft((RectTransform)button.transform, buttonX, 6f, buttonWidth, RowHeight - 12f);

                offerRows.Add(new OfferRowUi
                {
                    rewardId = id,
                    pointCost = offer.PointCost,
                    background = background,
                    cost = cost,
                    button = button
                });
            }

            float contentHeight = Mathf.Max(RowHeight, offers.Count * (RowHeight + RowGap) - RowGap);
            UiBuilder.PlaceTopLeft(listContent, 0f, 0f, innerWidth, contentHeight);
        }
    }
}
