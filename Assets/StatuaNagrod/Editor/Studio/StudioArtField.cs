using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace StatuaNagrod.EditorTools
{
    // Jedno pole na własny obrazek: podpis, pole sprite’a i mały podgląd. Używa go zakładka Grafiki
    // oraz karty „Wygląd i waluta” (Statua) i kreator banerów, więc wszędzie wygląda tak samo.
    internal static class StudioArtField
    {
        // Pole zapisuje zmianę do właściwości slot.Property obiektu slot.Owner (z Ctrl+Z).
        // SerializedObject trafia do listy sink, żeby właściciel zakładki mógł go zwolnić przy przebudowie.
        public static VisualElement Build(ArtSlot slot, List<SerializedObject> sink, Action onChanged)
        {
            var so = new SerializedObject(slot.Owner);
            if (sink != null)
                sink.Add(so);
            SerializedProperty property = so.FindProperty(slot.Property);

            VisualElement row = StudioUi.Row("sn-art-row");
            if (!string.IsNullOrEmpty(slot.Tooltip))
                row.tooltip = slot.Tooltip;

            row.Add(StudioUi.Text(slot.Label, "sn-art-label"));

            var field = new ObjectField { objectType = typeof(Sprite), allowSceneObjects = false };
            field.AddToClassList("sn-art-field");
            field.SetValueWithoutNotify(property != null ? property.objectReferenceValue : null);
            row.Add(field);

            var preview = new Image { scaleMode = ScaleMode.ScaleToFit };
            preview.AddToClassList("sn-art-preview");
            preview.sprite = property != null ? property.objectReferenceValue as Sprite : null;
            row.Add(preview);

            string propertyName = slot.Property;
            field.RegisterValueChangedCallback(evt =>
            {
                so.Update();
                SerializedProperty target = so.FindProperty(propertyName);
                if (target == null)
                    return;

                target.objectReferenceValue = evt.newValue;
                so.ApplyModifiedProperties();
                preview.sprite = evt.newValue as Sprite;
                if (onChanged != null)
                    onChanged();
            });

            return row;
        }

        // Pole sprite’a bez zapisu do assetu: tylko oddaje wybór przez wywołanie zwrotne (kreator, formularze „nowa …”).
        public static VisualElement BuildLoose(string label, string tooltip, Action<Sprite> onPicked)
        {
            VisualElement row = StudioUi.Row("sn-art-row");
            if (!string.IsNullOrEmpty(tooltip))
                row.tooltip = tooltip;

            row.Add(StudioUi.Text(label, "sn-art-label"));

            var field = new ObjectField { objectType = typeof(Sprite), allowSceneObjects = false };
            field.AddToClassList("sn-art-field");
            row.Add(field);

            var preview = new Image { scaleMode = ScaleMode.ScaleToFit };
            preview.AddToClassList("sn-art-preview");
            row.Add(preview);

            field.RegisterValueChangedCallback(evt =>
            {
                var sprite = evt.newValue as Sprite;
                preview.sprite = sprite;
                if (onPicked != null)
                    onPicked(sprite);
            });
            return row;
        }
    }
}
