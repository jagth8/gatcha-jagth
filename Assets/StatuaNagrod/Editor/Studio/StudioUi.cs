using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using StatuaNagrod.Gameplay;

namespace StatuaNagrod.EditorTools
{
    internal enum CalloutKind
    {
        Info = 0,
        Ok = 1,
        Warning = 2,
        Error = 3
    }

    // Małe fabryki elementów okna Studio, żeby zakładki nie powtarzały tego samego kodu.
    // Wygląd siedzi w StatuaNagrodStudio.uss, tu tylko nadajemy klasy.
    internal static class StudioUi
    {
        public static VisualElement Div(params string[] classes)
        {
            var element = new VisualElement();
            AddClasses(element, classes);
            return element;
        }

        public static VisualElement Row(params string[] classes)
        {
            VisualElement element = Div("sn-row");
            AddClasses(element, classes);
            return element;
        }

        public static Label Text(string text, params string[] classes)
        {
            var label = new Label(text);
            AddClasses(label, classes);
            return label;
        }

        public static Label Wrapped(string text, params string[] classes)
        {
            Label label = Text(text, "sn-wrap");
            AddClasses(label, classes);
            return label;
        }

        public static VisualElement Card(string title, out VisualElement body)
        {
            VisualElement card = Div("sn-card");
            if (!string.IsNullOrEmpty(title))
                card.Add(Text(title, "sn-card-title"));

            body = Div();
            card.Add(body);
            return card;
        }

        public static VisualElement Callout(CalloutKind kind, string text)
        {
            VisualElement box = Div("sn-callout", "sn-callout-" + kind.ToString().ToLowerInvariant());
            box.Add(Text(text, "sn-callout-text"));
            return box;
        }

        // Komunikat z przyciskiem „Pokaż w Project” po prawej, gdy znamy asset z problemem.
        public static VisualElement CalloutWithPing(CalloutKind kind, string text, UnityEngine.Object target)
        {
            VisualElement box = Callout(kind, text);
            if (target != null)
                box.Add(Btn(Loc.T("Pokaż w Project"), () => Ping(target), null, false, true));
            return box;
        }

        public static Button Btn(string text, Action onClick, string tooltip = null, bool primary = false, bool small = false)
        {
            var button = new Button(onClick) { text = text };
            button.AddToClassList("sn-button");
            if (primary)
                button.AddToClassList("sn-button-primary");
            if (small)
                button.AddToClassList("sn-button-small");
            if (!string.IsNullOrEmpty(tooltip))
                button.tooltip = tooltip;
            return button;
        }

        public static void SetRarityClass(VisualElement element, Rarity rarity)
        {
            for (int i = 0; i <= 3; i++)
                element.RemoveFromClassList("sn-r" + i);
            element.AddToClassList("sn-r" + (int)rarity);
        }

        public static VisualElement Chip(Rarity rarity, out Label label)
        {
            label = Text(EditorText.RarityCapitalized(rarity), "sn-chip");
            SetRarityClass(label, rarity);
            return label;
        }

        // Karta z jedną liczbą (np. „Średnio prób do trafienia”).
        public static VisualElement Stat(string value, string label, string tooltip = null)
        {
            VisualElement stat = Div("sn-stat");
            stat.Add(Text(value, "sn-stat-value"));
            stat.Add(Text(label, "sn-stat-label"));
            if (!string.IsNullOrEmpty(tooltip))
                stat.tooltip = tooltip;
            return stat;
        }

        // Pasek procentowy z napisem na środku (kolumna „Szansa”).
        public static VisualElement PercentBar(out VisualElement fill, out Label label)
        {
            VisualElement bar = Div("sn-bar");
            fill = Div("sn-bar-fill");
            bar.Add(fill);
            label = Text(string.Empty, "sn-bar-label");
            label.pickingMode = PickingMode.Ignore;
            bar.Add(label);
            return bar;
        }

        public static void SetFill(VisualElement fill, double percent)
        {
            double clamped = Math.Max(0.0, Math.Min(100.0, percent));
            fill.style.width = Length.Percent((float)clamped);
        }

        public static void Ping(UnityEngine.Object target)
        {
            if (target == null)
                return;

            Selection.activeObject = target;
            EditorGUIUtility.PingObject(target);
        }

        public static string Percent(double percent)
        {
            return PoolChances.FormatPercent(percent);
        }

        // Liczba z przecinkiem dziesiętnym (polski zapis) i wybraną liczbą miejsc po przecinku.
        public static string Number(double value, int decimals)
        {
            string format = decimals <= 0 ? "0" : "0." + new string('0', decimals);
            return value.ToString(format, System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',');
        }

        public static Color RarityColor(Rarity rarity)
        {
            return RarityColors.For(rarity);
        }

        private static void AddClasses(VisualElement element, string[] classes)
        {
            if (classes == null)
                return;

            foreach (string name in classes)
            {
                if (!string.IsNullOrEmpty(name))
                    element.AddToClassList(name);
            }
        }
    }
}
