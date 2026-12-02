using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace StatuaNagrod.EditorTools
{
    // Prosty wykres rysowany Painter2D: krzywa (np. szansa narastająca) albo słupki (np. rozkład).
    // Dane ustawiasz przez SetData, resztę (osie, siatkę, pionowe znaczniki) rysuje sam.
    internal sealed class SeriesChart : VisualElement
    {
        public enum ChartKind
        {
            Line = 0,
            Bars = 1
        }

        private static readonly Color LineColor = new Color(0.30f, 0.64f, 1.00f, 1f);
        private static readonly Color AreaColor = new Color(0.30f, 0.64f, 1.00f, 0.18f);
        private static readonly Color BarColor = new Color(0.30f, 0.64f, 1.00f, 0.85f);
        private static readonly Color GridColor = new Color(1f, 1f, 1f, 0.10f);

        private readonly ChartKind kind;
        private readonly Label topLabel;
        private readonly Label startLabel;
        private readonly Label endLabel;
        private readonly List<KeyValuePair<float, Color>> markers = new List<KeyValuePair<float, Color>>();
        private float[] values = new float[0];
        private float yMax = 1f;

        public SeriesChart(ChartKind kind)
        {
            this.kind = kind;
            AddToClassList("sn-chart");

            topLabel = new Label();
            topLabel.AddToClassList("sn-chart-label");
            topLabel.AddToClassList("sn-chart-label-top");
            topLabel.pickingMode = PickingMode.Ignore;
            Add(topLabel);

            startLabel = new Label();
            startLabel.AddToClassList("sn-chart-label");
            startLabel.AddToClassList("sn-chart-label-start");
            startLabel.pickingMode = PickingMode.Ignore;
            Add(startLabel);

            endLabel = new Label();
            endLabel.AddToClassList("sn-chart-label");
            endLabel.AddToClassList("sn-chart-label-end");
            endLabel.pickingMode = PickingMode.Ignore;
            Add(endLabel);

            generateVisualContent += Draw;
            RegisterCallback<GeometryChangedEvent>(evt => MarkDirtyRepaint());
        }

        // marker: położenie pionowej linii jako ułamek szerokości (0-1) i jej kolor.
        public void SetData(float[] data, float maxValue, string top, string start, string end,
            IEnumerable<KeyValuePair<float, Color>> verticalMarkers = null)
        {
            values = data ?? new float[0];
            yMax = maxValue > 0f ? maxValue : 1f;
            topLabel.text = top ?? string.Empty;
            startLabel.text = start ?? string.Empty;
            endLabel.text = end ?? string.Empty;

            markers.Clear();
            if (verticalMarkers != null)
                markers.AddRange(verticalMarkers);

            MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext context)
        {
            float width = contentRect.width;
            float height = contentRect.height;
            if (width < 8f || height < 8f)
                return;

            const float topPad = 16f;
            const float bottomPad = 16f;
            float plotHeight = height - topPad - bottomPad;
            if (plotHeight < 4f)
                return;

            Painter2D painter = context.painter2D;
            float bottom = topPad + plotHeight;

            // Siatka: 0, 50 i 100 % wysokości.
            painter.lineWidth = 1f;
            painter.strokeColor = GridColor;
            for (int step = 0; step <= 2; step++)
            {
                float y = bottom - plotHeight * step / 2f;
                painter.BeginPath();
                painter.MoveTo(new Vector2(0f, y));
                painter.LineTo(new Vector2(width, y));
                painter.Stroke();
            }

            int count = values.Length;
            if (count > 0)
            {
                if (kind == ChartKind.Line)
                    DrawLine(painter, width, bottom, plotHeight, count);
                else
                    DrawBars(painter, width, bottom, plotHeight, count);
            }

            foreach (KeyValuePair<float, Color> marker in markers)
            {
                float x = Mathf.Clamp01(marker.Key) * width;
                painter.lineWidth = 1.5f;
                painter.strokeColor = marker.Value;
                painter.BeginPath();
                painter.MoveTo(new Vector2(x, topPad));
                painter.LineTo(new Vector2(x, bottom));
                painter.Stroke();
            }
        }

        private void DrawLine(Painter2D painter, float width, float bottom, float plotHeight, int count)
        {
            float step = count > 1 ? width / (count - 1) : 0f;

            painter.BeginPath();
            painter.MoveTo(new Vector2(0f, bottom));
            for (int i = 0; i < count; i++)
            {
                float x = count > 1 ? i * step : width * 0.5f;
                painter.LineTo(new Vector2(x, PointY(values[i], bottom, plotHeight)));
            }
            painter.LineTo(new Vector2(count > 1 ? width : width * 0.5f, bottom));
            painter.ClosePath();
            painter.fillColor = AreaColor;
            painter.Fill();

            painter.lineWidth = 2f;
            painter.strokeColor = LineColor;
            painter.lineJoin = LineJoin.Round;
            painter.BeginPath();
            for (int i = 0; i < count; i++)
            {
                float x = count > 1 ? i * step : width * 0.5f;
                var point = new Vector2(x, PointY(values[i], bottom, plotHeight));
                if (i == 0)
                    painter.MoveTo(point);
                else
                    painter.LineTo(point);
            }
            painter.Stroke();
        }

        private void DrawBars(Painter2D painter, float width, float bottom, float plotHeight, int count)
        {
            float slot = width / count;
            float gap = slot > 4f ? 1f : 0f;
            painter.fillColor = BarColor;

            for (int i = 0; i < count; i++)
            {
                float barHeight = Mathf.Clamp01(values[i] / yMax) * plotHeight;
                if (barHeight < 0.5f)
                    continue;

                float left = i * slot;
                float right = left + slot - gap;
                float top = bottom - barHeight;

                painter.BeginPath();
                painter.MoveTo(new Vector2(left, bottom));
                painter.LineTo(new Vector2(left, top));
                painter.LineTo(new Vector2(right, top));
                painter.LineTo(new Vector2(right, bottom));
                painter.ClosePath();
                painter.Fill();
            }
        }

        private float PointY(float value, float bottom, float plotHeight)
        {
            return bottom - Mathf.Clamp01(value / yMax) * plotHeight;
        }
    }
}
