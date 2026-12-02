using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace StatuaNagrod.Gameplay
{
    // Widok „Ekwipunek” w oknie statuy: cztery kieszenie (Materiały, Waluta, Przedmioty kluczowe, Klucze eventowe),
    // sortowanie po nazwie i ilości, wiersze z ikoną. W Przedmiotach kluczowych każdy przedmiot ze skrzynką ma przycisk „Użyj”.
    // Niczego nie liczy: wiersze dostaje przez getRows, a kliknięcia oddaje oknu (onUse, onRefreshKeys, onBack).
    internal sealed class InventoryPanel
    {
        public const float PreferredHeight = 560f;

        private const float Pad = 24f;
        private const float RowHeight = 52f;
        private const float RowGap = 4f;
        private const float TabsY = 70f;
        private const float SortY = 118f;
        private const float ListY = 160f;
        private const float ListHeight = 300f;
        private const float MessageY = 466f;
        private const float MessageHeight = 24f;
        private const float ButtonsY = 496f;
        private const float ButtonHeight = 56f;

        private static readonly Color OverlayColor = new Color(0.11f, 0.12f, 0.17f, 1f);
        private static readonly Color RowColor = new Color(1f, 1f, 1f, 0.07f);
        private static readonly Color ViewportColor = new Color(0f, 0f, 0f, 0.25f);
        private static readonly Color MutedColor = new Color(0.62f, 0.65f, 0.72f, 1f);
        private static readonly Color TabIdle = new Color(0.30f, 0.32f, 0.38f, 1f);
        private static readonly Color TabActive = new Color(0.25f, 0.55f, 0.42f, 1f);
        private static readonly Color UseColor = new Color(0.62f, 0.45f, 0.05f, 1f);

        private static readonly string[] TabNames = { "Materiały", "Waluta", "Przedmioty kluczowe", "Klucze eventowe" };

        private readonly Font font;
        private readonly Sprite buttonSprite;
        private readonly Sprite rowSprite;
        private readonly Func<Pocket, PocketSort, IReadOnlyList<PocketRow>> getRows;
        private readonly Func<Pocket, PocketRow, Sprite> iconOf;
        private readonly Func<string, bool> canUse;
        private readonly Action<string> onUse;
        private readonly Action onRefreshKeys;
        private readonly Func<bool> canRefreshKeys;
        private readonly float innerWidth;

        private readonly GameObject root;
        private readonly RectTransform listContent;
        private readonly ScrollRect listScroll;
        private readonly Text messageText;
        private readonly Image[] tabImages = new Image[4];
        private readonly Image[] sortImages = new Image[2];
        private readonly Text[] sortLabels = new Text[2];
        private readonly Button refreshButton;

        private Pocket pocket = Pocket.Materials;
        private bool byAmount;
        private bool descending;
        private string message = string.Empty;

        public InventoryPanel(RectTransform panel, Font font, Sprite buttonSprite, Sprite rowSprite,
            Func<Pocket, PocketSort, IReadOnlyList<PocketRow>> getRows, Func<Pocket, PocketRow, Sprite> iconOf,
            Func<string, bool> canUse, Action<string> onUse, Action onRefreshKeys, Func<bool> canRefreshKeys, Action onBack)
        {
            this.font = font != null ? font : UiBuilder.DefaultFont();
            this.buttonSprite = buttonSprite;
            this.rowSprite = rowSprite;
            this.getRows = getRows;
            this.iconOf = iconOf;
            this.canUse = canUse;
            this.onUse = onUse;
            this.onRefreshKeys = onRefreshKeys;
            this.canRefreshKeys = canRefreshKeys;
            innerWidth = panel.sizeDelta.x - 2f * Pad;

            Image overlay = UiBuilder.CreateImage("EkwipunekNakladka", panel, OverlayColor, null, true);
            UiBuilder.Stretch(overlay.rectTransform, 0f, 0f, 0f, 0f);
            root = overlay.gameObject;
            Transform parent = overlay.transform;

            Text title = UiBuilder.CreateText("Tytul", parent, "Ekwipunek", 36, Color.white, TextAnchor.MiddleCenter, this.font);
            title.fontStyle = FontStyle.Bold;
            UiBuilder.PlaceTopLeft(title.rectTransform, Pad, 16f, innerWidth, 44f);

            float tabWidth = (innerWidth - 3f * 6f) / 4f;
            for (int i = 0; i < 4; i++)
            {
                Pocket target = (Pocket)i;
                Text label;
                Button tab = UiBuilder.CreateButton("Zakladka " + (i + 1), parent, TabNames[i], 17, TabIdle, buttonSprite,
                    this.font, () => SelectPocket(target), out label);
                UiBuilder.PlaceTopLeft((RectTransform)tab.transform, Pad + i * (tabWidth + 6f), TabsY, tabWidth, 40f);
                tabImages[i] = tab.GetComponent<Image>();
            }

            Text sortCaption = UiBuilder.CreateText("SortEtykieta", parent, "Sortuj:", 20, MutedColor, TextAnchor.MiddleLeft, this.font);
            UiBuilder.PlaceTopLeft(sortCaption.rectTransform, Pad, SortY, 80f, 36f);

            Text nameLabel;
            Button nameSort = UiBuilder.CreateButton("SortNazwa", parent, "Nazwa", 18, TabIdle, buttonSprite, this.font,
                () => ChooseSort(false), out nameLabel);
            UiBuilder.PlaceTopLeft((RectTransform)nameSort.transform, Pad + 90f, SortY, 150f, 36f);
            sortImages[0] = nameSort.GetComponent<Image>();
            sortLabels[0] = nameLabel;

            Text amountLabel;
            Button amountSort = UiBuilder.CreateButton("SortIlosc", parent, "Ilość", 18, TabIdle, buttonSprite, this.font,
                () => ChooseSort(true), out amountLabel);
            UiBuilder.PlaceTopLeft((RectTransform)amountSort.transform, Pad + 250f, SortY, 150f, 36f);
            sortImages[1] = amountSort.GetComponent<Image>();
            sortLabels[1] = amountLabel;

            Image listBackground = UiBuilder.CreateImage("Lista", parent, ViewportColor, null, true);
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

            messageText = UiBuilder.CreateText("Komunikat", parent, string.Empty, 18, new Color(1f, 0.90f, 0.55f),
                TextAnchor.MiddleLeft, this.font);
            UiBuilder.PlaceTopLeft(messageText.rectTransform, Pad, MessageY, innerWidth, MessageHeight);

            const float buttonWidth = 200f;
            Text refreshLabel;
            refreshButton = UiBuilder.CreateButton("OdswiezKlucze", parent, "Odśwież klucze", 20, TabActive, buttonSprite,
                this.font, () => { if (this.onRefreshKeys != null) this.onRefreshKeys(); }, out refreshLabel);
            UiBuilder.PlaceTopLeft((RectTransform)refreshButton.transform, Pad, ButtonsY, buttonWidth, ButtonHeight);

            const float backWidth = 180f;
            Text backLabel;
            Button back = UiBuilder.CreateButton("Wroc", parent, "Wróć", 22, new Color(0.36f, 0.38f, 0.44f), buttonSprite,
                this.font, () => { if (onBack != null) onBack(); }, out backLabel);
            UiBuilder.PlaceTopLeft((RectTransform)back.transform, Pad + innerWidth - backWidth, ButtonsY, backWidth, ButtonHeight);

            root.SetActive(false);
        }

        public bool IsVisible
        {
            get { return root != null && root.activeSelf; }
        }

        public void Show()
        {
            message = string.Empty;
            root.SetActive(true);
            Refresh();
        }

        public void Hide()
        {
            root.SetActive(false);
        }

        // Komunikat pod listą (wynik użycia przedmiotu, błąd, wynik pobierania kluczy).
        public void SetMessage(string text)
        {
            message = text ?? string.Empty;
            if (IsVisible)
                messageText.text = message;
        }

        public void Refresh()
        {
            if (!IsVisible)
                return;

            for (int i = 0; i < tabImages.Length; i++)
                tabImages[i].color = i == (int)pocket ? TabActive : TabIdle;

            sortImages[0].color = byAmount ? TabIdle : TabActive;
            sortImages[1].color = byAmount ? TabActive : TabIdle;
            sortLabels[0].text = Texts.T("Nazwa") + (!byAmount ? Arrow() : string.Empty);
            sortLabels[1].text = Texts.T("Ilość") + (byAmount ? Arrow() : string.Empty);

            bool keysTab = pocket == Pocket.EventKeys;
            refreshButton.gameObject.SetActive(keysTab && canRefreshKeys != null && canRefreshKeys());

            messageText.text = message;
            RebuildRows();
        }

        private string Arrow()
        {
            return descending ? "  ▼" : "  ▲";
        }

        private PocketSort CurrentSort()
        {
            if (byAmount)
                return descending ? PocketSort.AmountDescending : PocketSort.AmountAscending;
            return descending ? PocketSort.NameDescending : PocketSort.NameAscending;
        }

        private void SelectPocket(Pocket target)
        {
            pocket = target;
            message = string.Empty;
            Refresh();
            listScroll.verticalNormalizedPosition = 1f;
        }

        // Ponowne kliknięcie tego samego sortowania odwraca kierunek.
        private void ChooseSort(bool amount)
        {
            if (byAmount == amount)
            {
                descending = !descending;
            }
            else
            {
                byAmount = amount;
                descending = amount;
            }
            Refresh();
        }

        private void RebuildRows()
        {
            for (int i = listContent.childCount - 1; i >= 0; i--)
            {
                GameObject old = listContent.GetChild(i).gameObject;
                old.SetActive(false);
                UnityEngine.Object.Destroy(old);
            }

            IReadOnlyList<PocketRow> rows = getRows != null ? getRows(pocket, CurrentSort()) : new PocketRow[0];

            const float iconSize = 40f;
            const float useWidth = 130f;
            for (int i = 0; i < rows.Count; i++)
            {
                PocketRow row = rows[i];
                Image background = UiBuilder.CreateImage("Wiersz " + (i + 1), listContent, RowColor, rowSprite, false);
                UiBuilder.PlaceTopLeft(background.rectTransform, 0f, i * (RowHeight + RowGap), innerWidth, RowHeight);

                Sprite icon = iconOf != null ? iconOf(pocket, row) : null;
                Image iconImage = UiBuilder.CreateImage("Ikona", background.transform, Color.white, null, false);
                UiBuilder.SetSprite(iconImage, icon);
                iconImage.preserveAspect = true;
                iconImage.gameObject.SetActive(icon != null);
                UiBuilder.PlaceTopLeft(iconImage.rectTransform, 8f, (RowHeight - iconSize) * 0.5f, iconSize, iconSize);

                bool showUse = pocket == Pocket.KeyItems && canUse != null && canUse(row.Id);
                float right = showUse ? useWidth + 20f : 8f;

                Text name = UiBuilder.CreateText("Nazwa", background.transform, row.Name, 22, Color.white,
                    TextAnchor.MiddleLeft, font);
                const float amountWidth = 190f;
                UiBuilder.PlaceTopLeft(name.rectTransform, 58f, 0f, innerWidth - 58f - right - amountWidth - 8f, RowHeight);

                string amountText = pocket == Pocket.EventKeys ? ExpiryText(row) : "×" + row.Amount;
                Text amount = UiBuilder.CreateText("Ilosc", background.transform, amountText, pocket == Pocket.EventKeys ? 17 : 22,
                    pocket == Pocket.EventKeys ? MutedColor : Color.white, TextAnchor.MiddleRight, font);
                UiBuilder.PlaceTopLeft(amount.rectTransform, innerWidth - right - amountWidth, 0f, amountWidth, RowHeight);

                if (showUse)
                {
                    string id = row.Id;
                    Text useLabel;
                    Button use = UiBuilder.CreateButton("Uzyj", background.transform, "Użyj", 20, UseColor, buttonSprite,
                        font, () => { if (onUse != null) onUse(id); }, out useLabel);
                    UiBuilder.PlaceTopLeft((RectTransform)use.transform, innerWidth - 8f - useWidth, 6f, useWidth, RowHeight - 12f);
                }
            }

            if (rows.Count == 0)
            {
                Text empty = UiBuilder.CreateText("Pusto", listContent, "Tu jeszcze nic nie ma.", 20, MutedColor,
                    TextAnchor.MiddleCenter, font);
                UiBuilder.PlaceTopLeft(empty.rectTransform, 0f, 0f, innerWidth, 60f);
            }

            float contentHeight = Mathf.Max(RowHeight, rows.Count * (RowHeight + RowGap) - RowGap);
            UiBuilder.PlaceTopLeft(listContent, 0f, 0f, innerWidth, contentHeight);
        }

        private static string ExpiryText(PocketRow row)
        {
            EventKeyEntry key = row.Source as EventKeyEntry;
            if (key == null)
                return string.Empty;

            long ticks = Math.Max(0L, Math.Min(key.expiresUtcTicks, DateTime.MaxValue.Ticks - TimeSpan.TicksPerDay));
            var expiresUtc = new DateTime(ticks, DateTimeKind.Utc);
            DateTime expires = expiresUtc.ToLocalTime();
            TimeSpan left = expiresUtc - DateTime.UtcNow;
            string remaining = left.TotalDays >= 1 ? Texts.F("zostało dni: {0}", (int)left.TotalDays)
                : left.TotalHours >= 1 ? Texts.F("zostało godz.: {0}", (int)left.TotalHours)
                : Texts.T("mniej niż godzina");
            return Texts.F("do {0}", expires.ToString("yyyy-MM-dd HH:mm")) + "\n" + remaining;
        }
    }
}
