using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace StatuaNagrod.Gameplay
{
    // Małe pomocniki do budowania uGUI w kodzie. Używa ich okno statuy i HUD z dema.
    // Teksty to klasyczny UnityEngine.UI.Text z wbudowaną czcionką Unity (ma polskie litery).
    // Nie używamy TextMeshPro, bo wymaga ręcznego zaimportowania zasobów, a jego domyślna czcionka nie ma polskich liter.
    // Własną czcionkę możesz podać w polu Font w Inspectorze okna statuy i HUD.
    public static class UiBuilder
    {
        private static Font cachedFont;

        public static Font DefaultFont()
        {
            if (cachedFont == null)
            {
                cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (cachedFont == null)
                    cachedFont = Font.CreateDynamicFontFromOSFont("Arial", 16);
            }
            return cachedFont;
        }

        public static Canvas CreateCanvas(string name, Transform parent, int sortingOrder)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            if (parent != null)
                go.transform.SetParent(parent, false);

            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;

            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        // Przyciski i klikanie w UI wymagają EventSystem z modułem wejścia pasującym do nowego Input System.
        // Dodany programowo InputSystemUIInputModule sam przypisuje domyślne akcje (klik, Enter, Esc).
        public static void EnsureEventSystem()
        {
            if (EventSystem.current != null)
                return;

            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }

        public static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        // Ustawia prostokąt względem LEWEGO GÓRNEGO rogu rodzica: x w prawo, y w dół.
        public static void PlaceTopLeft(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
        }

        // Rozciąga prostokąt na cały rodzic z podanymi marginesami.
        public static void Stretch(RectTransform rect, float left, float top, float right, float bottom)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }

        public static Image CreateImage(string name, Transform parent, Color color, Sprite sprite, bool raycastTarget)
        {
            RectTransform rect = CreateRect(name, parent);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            if (sprite != null)
            {
                image.sprite = sprite;
                image.type = Image.Type.Sliced;
            }
            image.raycastTarget = raycastTarget;
            return image;
        }

        // Ustawia sprite później niż przy tworzeniu obrazka. Sprite z ramką 9-slice rozciąga się, reszta zostaje w całości.
        public static void SetSprite(Image image, Sprite sprite)
        {
            if (image == null)
                return;

            image.sprite = sprite;
            image.type = sprite != null && sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
        }

        // Przetłumacz ponownie wszystkie napisy, które zostały utworzone ze stałego tekstu i od tamtej pory nie były zmieniane.
        public static void Retranslate(Transform root)
        {
            if (root == null)
                return;
            foreach (LocalizedLabel label in root.GetComponentsInChildren<LocalizedLabel>(true))
                label.Apply();
        }

        public static Text CreateText(string name, Transform parent, string content, int fontSize, Color color,
            TextAnchor alignment, Font font)
        {
            RectTransform rect = CreateRect(name, parent);
            var text = rect.gameObject.AddComponent<Text>();
            text.font = font != null ? font : DefaultFont();
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = alignment;
            text.text = Texts.T(content);
            if (!string.IsNullOrEmpty(content))
            {
                var label = rect.gameObject.AddComponent<LocalizedLabel>();
                label.Init(text, content);
            }
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.supportRichText = true;
            text.raycastTarget = false;
            return text;
        }

        // Przycisk bez nawigacji klawiaturą: Enter obsługuje okno statuy samo, więc zaznaczony przycisk
        // nie może losować drugi raz.
        public static Button CreateButton(string name, Transform parent, string label, int fontSize, Color color,
            Sprite sprite, Font font, UnityAction onClick, out Text labelText)
        {
            Image image = CreateImage(name, parent, color, sprite, true);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.navigation = new Navigation { mode = Navigation.Mode.None };

            labelText = CreateText("Etykieta", image.transform, label, fontSize, Color.white,
                TextAnchor.MiddleCenter, font);
            Stretch(labelText.rectTransform, 8f, 4f, 8f, 4f);

            if (onClick != null)
                button.onClick.AddListener(onClick);
            return button;
        }
    }
}
