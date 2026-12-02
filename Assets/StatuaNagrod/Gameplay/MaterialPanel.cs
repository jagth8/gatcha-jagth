using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace StatuaNagrod.Gameplay
{
    // Widok „Materiały” w oknie statuy: nieprzezroczysta nakładka na panel (legacy Text i UiBuilder, tak jak reszta okna).
    // Pokazuje listę materiałów gracza z przyciskami „-” i „+” (ile sztuk włożyć), pulę policzoną z włożonych materiałów,
    // wynik ostatniego użycia i przyciski „Użyj”, „Powtórz z tymi samymi” i „Wróć”.
    // Niczego nie liczy: dane dostaje w MaterialView, a kliknięcia oddaje oknu przez onChange, onUse, onRepeat i onBack.
    // Ikon materiałów okno jeszcze nie rysuje.
    internal sealed class MaterialPanel
    {
        // Tyle wysokości potrzebuje nakładka. Okno statuy powiększa panel do tej wysokości, gdy jest niższy.
        public const float PreferredHeight = 700f;

        private const float Pad = 24f;
        private const float RowHeight = 48f;
        private const float RowGap = 4f;
        private const float ListY = 96f;
        private const float ListHeight = 208f;
        private const float PoolLabelY = 312f;
        private const float PoolViewY = 340f;
        private const float PoolViewHeight = 128f;
        private const float ResultLabelY = 474f;
        private const float ResultY = 496f;
        private const float ResultHeight = 74f;
        private const float MessageY = 574f;
        private const float MessageHeight = 44f;
        private const float ButtonsY = 626f;
        private const float ButtonHeight = 56f;

        private static readonly Color OverlayColor = new Color(0.11f, 0.12f, 0.17f, 1f);
        private static readonly Color RowColor = new Color(1f, 1f, 1f, 0.07f);
        private static readonly Color ViewportColor = new Color(0f, 0f, 0f, 0.25f);
        private static readonly Color MutedColor = new Color(0.62f, 0.65f, 0.72f, 1f);
        private static readonly Color WarnColor = new Color(1f, 0.72f, 0.30f, 1f);
        private static readonly Color ErrorColor = new Color(1f, 0.42f, 0.42f, 1f);
        private static readonly Color InsertColor = new Color(0.20f, 0.55f, 0.40f, 1f);
        private static readonly Color RemoveColor = new Color(0.55f, 0.35f, 0.30f, 1f);

        private sealed class SlotRowUi
        {
            public string materialId;
            public Image background;
            public Text name;
            public Text monster;
            public Text owned;
            public Text count;
            public Button minus;
            public Button plus;
        }

        private readonly Font font;
        private readonly Sprite buttonSprite;
        private readonly Sprite rowSprite;
        private readonly Action<string, int> onChange;
        private readonly float innerWidth;

        private readonly GameObject root;
        private readonly Text titleText;
        private readonly Text subtitleText;
        private readonly RectTransform listContent;
        private readonly ScrollRect listScroll;
        private readonly Text drawsText;
        private readonly RectTransform poolContent;
        private readonly ScrollRect poolScroll;
        private readonly Text poolNames;
        private readonly Text poolPercents;
        private readonly Text resultText;
        private readonly Text messageText;
        private readonly Button useButton;
        private readonly Text useLabel;
        private readonly Button repeatButton;
        private readonly Text repeatLabel;

        private readonly List<SlotRowUi> slotRows = new List<SlotRowUi>();
        private string builtSlotKey = string.Empty;

        public MaterialPanel(RectTransform panel, Font font, Sprite buttonSprite, Sprite rowSprite,
            Action<string, int> onChange, Action onUse, Action onRepeat, Action onBack)
        {
            this.font = font != null ? font : UiBuilder.DefaultFont();
            this.buttonSprite = buttonSprite;
            this.rowSprite = rowSprite;
            this.onChange = onChange;
            innerWidth = panel.sizeDelta.x - 2f * Pad;

            Image overlay = UiBuilder.CreateImage("MaterialyNakladka", panel, OverlayColor, null, true);
            UiBuilder.Stretch(overlay.rectTransform, 0f, 0f, 0f, 0f);
            root = overlay.gameObject;
            Transform parent = overlay.transform;

            titleText = UiBuilder.CreateText("Tytul", parent, string.Empty, 36, Color.white, TextAnchor.MiddleCenter, this.font);
            titleText.fontStyle = FontStyle.Bold;
            UiBuilder.PlaceTopLeft(titleText.rectTransform, Pad, 20f, innerWidth, 44f);

            subtitleText = UiBuilder.CreateText("Podtytul", parent, string.Empty, 20, MutedColor, TextAnchor.MiddleCenter, this.font);
            UiBuilder.PlaceTopLeft(subtitleText.rectTransform, Pad, 64f, innerWidth, 26f);

            listScroll = CreateScroll("ListaMaterialow", parent, Pad, ListY, innerWidth, ListHeight, out listContent);

            Text poolLabel = UiBuilder.CreateText("PulaEtykieta", parent, "Pula z włożonych materiałów", 22, Color.white,
                TextAnchor.MiddleLeft, this.font);
            poolLabel.fontStyle = FontStyle.Bold;
            UiBuilder.PlaceTopLeft(poolLabel.rectTransform, Pad, PoolLabelY, innerWidth - 220f, 26f);

            drawsText = UiBuilder.CreateText("Losowania", parent, string.Empty, 22, new Color(1f, 0.90f, 0.55f),
                TextAnchor.MiddleRight, this.font);
            UiBuilder.PlaceTopLeft(drawsText.rectTransform, Pad + innerWidth - 220f, PoolLabelY, 220f, 26f);

            poolScroll = CreateScroll("PulaMaterialow", parent, Pad, PoolViewY, innerWidth, PoolViewHeight, out poolContent);
            poolNames = UiBuilder.CreateText("Nazwy", poolContent, string.Empty, 20, Color.white, TextAnchor.UpperLeft, this.font);
            poolNames.horizontalOverflow = HorizontalWrapMode.Overflow;
            poolNames.verticalOverflow = VerticalWrapMode.Overflow;
            UiBuilder.PlaceTopLeft(poolNames.rectTransform, 12f, 6f, innerWidth - 24f, 10f);
            poolPercents = UiBuilder.CreateText("Procenty", poolContent, string.Empty, 20, Color.white, TextAnchor.UpperRight, this.font);
            poolPercents.horizontalOverflow = HorizontalWrapMode.Overflow;
            poolPercents.verticalOverflow = VerticalWrapMode.Overflow;
            UiBuilder.PlaceTopLeft(poolPercents.rectTransform, 12f, 6f, innerWidth - 24f, 10f);

            Text resultLabel = UiBuilder.CreateText("WynikEtykieta", parent, "Ostatni wynik", 20, MutedColor,
                TextAnchor.MiddleLeft, this.font);
            UiBuilder.PlaceTopLeft(resultLabel.rectTransform, Pad, ResultLabelY, innerWidth, 22f);

            resultText = UiBuilder.CreateText("Wynik", parent, string.Empty, 20, Color.white, TextAnchor.UpperLeft, this.font);
            UiBuilder.PlaceTopLeft(resultText.rectTransform, Pad, ResultY, innerWidth, ResultHeight);

            messageText = UiBuilder.CreateText("Komunikat", parent, string.Empty, 18, ErrorColor, TextAnchor.UpperLeft, this.font);
            UiBuilder.PlaceTopLeft(messageText.rectTransform, Pad, MessageY, innerWidth, MessageHeight);

            const float gap = 12f;
            const float backWidth = 140f;
            float mainWidth = (innerWidth - backWidth - 2f * gap) / 2f;
            useButton = UiBuilder.CreateButton("PrzyciskUzyj", parent, "Użyj materiałów", 22, new Color(0.20f, 0.52f, 0.85f),
                buttonSprite, this.font, () => { if (onUse != null) onUse(); }, out useLabel);
            UiBuilder.PlaceTopLeft((RectTransform)useButton.transform, Pad, ButtonsY, mainWidth, ButtonHeight);

            repeatButton = UiBuilder.CreateButton("PrzyciskPowtorz", parent, "Powtórz z tymi samymi", 18,
                new Color(0.50f, 0.36f, 0.74f), buttonSprite, this.font, () => { if (onRepeat != null) onRepeat(); },
                out repeatLabel);
            UiBuilder.PlaceTopLeft((RectTransform)repeatButton.transform, Pad + mainWidth + gap, ButtonsY, mainWidth, ButtonHeight);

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

        public void Show(string statueName)
        {
            titleText.text = Texts.F("Materiały: {0}", statueName);
            builtSlotKey = string.Empty;
            root.SetActive(true);
            listScroll.verticalNormalizedPosition = 1f;
            poolScroll.verticalNormalizedPosition = 1f;
        }

        public void Hide()
        {
            root.SetActive(false);
        }

        // resultText: gotowy tekst z formatowaniem (patrz FormatResult) albo podpowiedź; errorText: komunikat o błędzie albo pusty.
        // repeatView: widok ostatnio użytego zestawu (do przycisku „Powtórz z tymi samymi”) albo null, gdy nic jeszcze nie użyto.
        public void Refresh(MaterialView view, MaterialView repeatView, string result, string errorText)
        {
            subtitleText.text = Texts.F("Sztuk: {0}/{1}  •  rodzajów: {2}/{3}  •  losowanie jest darmowe", view.TotalPieces,
                view.MaxPieces, view.SelectedCount, view.MaxMaterials);

            RefreshSlots(view);
            RefreshPool(view);

            resultText.text = result ?? string.Empty;

            if (!string.IsNullOrEmpty(errorText))
            {
                messageText.text = errorText;
                messageText.color = ErrorColor;
            }
            else if (view.PoolValid && !view.CanUse)
            {
                messageText.text = view.UseBlockedReason;
                messageText.color = WarnColor;
            }
            else
            {
                messageText.text = string.Empty;
            }

            useButton.interactable = view.CanUse;
            useLabel.text = view.Draws > 0
                ? Texts.T("Użyj materiałów") + "  (" + view.Draws + " " + PolishText.Plural(view.Draws, "losowanie", "losowania", "losowań") + ")"
                : Texts.T("Użyj materiałów");

            repeatButton.interactable = repeatView != null && repeatView.CanUse;
            repeatLabel.text = repeatView == null || string.IsNullOrEmpty(repeatView.SelectionText)
                ? Texts.T("Powtórz z tymi samymi")
                : Texts.T("Powtórz z tymi samymi") + "\n" + repeatView.SelectionText;
        }

        // Tekst wyniku użycia materiałów: nagrody zsumowane i w kolorze rzadkości, w jednej linii (zawija się).
        public static string FormatResult(IReadOnlyList<PullOutcome> outcomes)
        {
            var text = new StringBuilder();
            foreach (RewardTally tally in OutcomeSummary.Group(outcomes))
            {
                if (text.Length > 0)
                    text.Append("   •   ");

                text.Append("<color=").Append(RarityColors.Hex(tally.Rarity)).Append('>')
                    .Append(tally.RewardName).Append("</color> +").Append(tally.TotalAmount);

                if (tally.Count > 1)
                {
                    text.Append(" (").Append(tally.Count).Append(' ')
                        .Append(PolishText.Plural(tally.Count, "raz", "razy", "razy")).Append(')');
                }
            }
            return text.ToString();
        }

        // ---------------------------------------------------------------- lista materiałów

        private void RefreshSlots(MaterialView view)
        {
            string key = BuildKey(view);
            if (key != builtSlotKey)
            {
                RebuildSlotRows(view);
                builtSlotKey = key;
            }

            for (int i = 0; i < slotRows.Count && i < view.Slots.Count; i++)
            {
                MaterialSlotView slot = view.Slots[i];
                SlotRowUi row = slotRows[i];

                row.name.text = slot.Name;
                row.owned.text = Texts.F("masz ×{0}", slot.Owned);
                row.owned.color = slot.Owned > 0 ? Color.white : WarnColor;
                row.background.color = slot.Selected ? new Color(0.30f, 0.55f, 0.85f, 0.25f) : RowColor;

                row.count.text = "×" + slot.Count;
                row.count.color = slot.Count > 0 ? Color.white : MutedColor;
                row.minus.interactable = slot.CanDecrease;
                row.plus.interactable = slot.CanIncrease;
            }
        }

        // Wiersze budujemy od nowa tylko wtedy, gdy zmienił się zestaw materiałów, a nie przy każdym kliknięciu.
        private static string BuildKey(MaterialView view)
        {
            var key = new StringBuilder();
            foreach (MaterialSlotView slot in view.Slots)
                key.Append(slot.MaterialId).Append('|').Append(slot.MonsterName).Append('\n');
            return key.ToString();
        }

        private void RebuildSlotRows(MaterialView view)
        {
            for (int i = listContent.childCount - 1; i >= 0; i--)
            {
                GameObject old = listContent.GetChild(i).gameObject;
                old.SetActive(false);
                UnityEngine.Object.Destroy(old);
            }
            slotRows.Clear();

            const float stepWidth = 56f;
            const float countWidth = 60f;
            const float stepGap = 4f;
            float controlsX = innerWidth - 8f - (2f * stepWidth + countWidth + 2f * stepGap);
            for (int i = 0; i < view.Slots.Count; i++)
            {
                MaterialSlotView slot = view.Slots[i];

                Image background = UiBuilder.CreateImage("Material " + (i + 1), listContent, RowColor, rowSprite, false);
                UiBuilder.PlaceTopLeft(background.rectTransform, 0f, i * (RowHeight + RowGap), innerWidth, RowHeight);

                Text name = UiBuilder.CreateText("Nazwa", background.transform, slot.Name, 22, Color.white,
                    TextAnchor.MiddleLeft, font);
                UiBuilder.PlaceTopLeft(name.rectTransform, 14f, 2f, 360f, 28f);

                Text monster = UiBuilder.CreateText("Potwor", background.transform,
                    string.IsNullOrEmpty(slot.MonsterName) ? string.Empty : Texts.F("Potwór: {0}", slot.MonsterName), 15, MutedColor,
                    TextAnchor.MiddleLeft, font);
                UiBuilder.PlaceTopLeft(monster.rectTransform, 14f, 28f, 360f, 20f);

                Text owned = UiBuilder.CreateText("Ilosc", background.transform, string.Empty, 20, Color.white,
                    TextAnchor.MiddleCenter, font);
                UiBuilder.PlaceTopLeft(owned.rectTransform, controlsX - 150f, 0f, 140f, RowHeight);

                string id = slot.MaterialId;
                Text minusLabel;
                Button minus = UiBuilder.CreateButton("Mniej", background.transform, "-", 28, RemoveColor,
                    buttonSprite, font, () => { if (onChange != null) onChange(id, -1); }, out minusLabel);
                UiBuilder.PlaceTopLeft((RectTransform)minus.transform, controlsX, 6f, stepWidth, RowHeight - 12f);

                Text count = UiBuilder.CreateText("Sztuk", background.transform, "×0", 24, Color.white,
                    TextAnchor.MiddleCenter, font);
                UiBuilder.PlaceTopLeft(count.rectTransform, controlsX + stepWidth + stepGap, 0f, countWidth, RowHeight);

                Text plusLabel;
                Button plus = UiBuilder.CreateButton("Wiecej", background.transform, "+", 28, InsertColor,
                    buttonSprite, font, () => { if (onChange != null) onChange(id, 1); }, out plusLabel);
                UiBuilder.PlaceTopLeft((RectTransform)plus.transform, controlsX + stepWidth + stepGap + countWidth + stepGap, 6f,
                    stepWidth, RowHeight - 12f);

                slotRows.Add(new SlotRowUi
                {
                    materialId = id,
                    background = background,
                    name = name,
                    monster = monster,
                    owned = owned,
                    count = count,
                    minus = minus,
                    plus = plus
                });
            }

            float contentHeight = Mathf.Max(RowHeight, view.Slots.Count * (RowHeight + RowGap) - RowGap);
            UiBuilder.PlaceTopLeft(listContent, 0f, 0f, innerWidth, contentHeight);
            listScroll.verticalNormalizedPosition = 1f;
        }

        // ---------------------------------------------------------------- pula

        private void RefreshPool(MaterialView view)
        {
            drawsText.text = view.PoolValid ? Texts.F("Losowań: {0}", view.Draws) : string.Empty;

            var names = new StringBuilder();
            var percents = new StringBuilder();
            if (!view.PoolValid)
            {
                names.Append("<color=#9AA0AA>").Append(view.PoolMessage).Append("</color>");
            }
            else
            {
                if (view.IsManualPool)
                    names.Append("<color=#9AA0AA>" + Texts.T("pula ustawiona ręcznie dla tej kombinacji") + "</color>\n");
                if (view.IsManualPool)
                    percents.Append('\n');

                for (int i = 0; i < view.PoolRows.Count; i++)
                {
                    MaterialPoolRowView row = view.PoolRows[i];
                    if (i > 0)
                    {
                        names.Append('\n');
                        percents.Append('\n');
                    }

                    names.Append("<color=").Append(RarityColors.Hex(row.Rarity)).Append('>').Append(row.RewardName)
                        .Append("</color>  ×").Append(row.Amount);
                    if (row.IsMixBonus)
                        names.Append("  <color=#9AA0AA>" + Texts.T("(z mieszanki)") + "</color>");
                    percents.Append(row.PercentText);
                }
            }

            poolNames.text = names.ToString();
            poolPercents.text = percents.ToString();

            float height = Mathf.Max(PoolViewHeight, poolNames.preferredHeight + 12f);
            UiBuilder.PlaceTopLeft(poolContent, 0f, 0f, innerWidth, height);
            UiBuilder.PlaceTopLeft(poolNames.rectTransform, 12f, 6f, innerWidth - 24f, height - 6f);
            UiBuilder.PlaceTopLeft(poolPercents.rectTransform, 12f, 6f, innerWidth - 24f, height - 6f);
        }

        // ---------------------------------------------------------------- pomocnik przewijanej listy

        private static ScrollRect CreateScroll(string name, Transform parent, float x, float y, float width, float height,
            out RectTransform content)
        {
            Image background = UiBuilder.CreateImage(name, parent, ViewportColor, null, true);
            UiBuilder.PlaceTopLeft(background.rectTransform, x, y, width, height);

            RectTransform viewport = UiBuilder.CreateRect("Okno", background.rectTransform);
            UiBuilder.Stretch(viewport, 0f, 0f, 0f, 0f);
            viewport.gameObject.AddComponent<RectMask2D>();

            content = UiBuilder.CreateRect("Zawartosc", viewport);
            UiBuilder.PlaceTopLeft(content, 0f, 0f, width, 10f);

            var scroll = background.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;
            return scroll;
        }
    }
}
