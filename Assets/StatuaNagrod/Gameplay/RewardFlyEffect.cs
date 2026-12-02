using UnityEngine;

namespace StatuaNagrod.Gameplay
{
    // Efekt „nagroda wylatuje ze statuy”: mała ikona w świecie gry unosi się nad statuą, rośnie, a potem blaknie.
    // Nagrody rzadkie (i z gwarancji) są większe, mają poświatę i lecą dłużej. Seria ×10 rozkłada się w bok jak wachlarz.
    //
    // Nie musisz niczego ustawiać: okno statuy samo tworzy ten efekt w kodzie (kółko w kolorze rzadkości albo ikona nagrody).
    // Własny wygląd zrobisz tak: menu Tools → Statua Nagród → Utwórz prefab efektu nagrody, podmień sprite'y w prefabie
    // (albo dodaj do niego cząsteczki) i przypisz go w polu „Fly Effect Prefab” komponentu StatueInteractable.
    // Ikona i poświata to osobne obiekty potomne, bo skalujemy je osobno.
    [DisallowMultipleComponent]
    public sealed class RewardFlyEffect : MonoBehaviour
    {
        private const float GlowFactor = 1.9f;
        private const int GlowSortingOrder = 100;
        private const int IconSortingOrder = 101;

        [Header("Wygląd (puste sprite'y = kółko w kolorze rzadkości)")]
        [Tooltip("Ikona nagrody. Gdy nagroda ma własną ikonę, podmieniamy ją na nią.")]
        [SerializeField] private SpriteRenderer iconRenderer;

        [Tooltip("Poświata za nagrodami rzadkimi i z gwarancji. Puste = bez poświaty.")]
        [SerializeField] private SpriteRenderer glowRenderer;

        [Header("Ruch")]
        [Tooltip("Ile sekund trwa efekt zwykłej nagrody.")]
        [SerializeField, Min(0.1f)] private float duration = 1.0f;

        [Tooltip("Ile razy dłużej trwa efekt nagrody rzadkiej lub z gwarancji.")]
        [SerializeField, Min(1f)] private float highlightDurationMultiplier = 1.6f;

        [Tooltip("Wysokość nad punktem statuy, z której nagroda startuje (w jednostkach świata).")]
        [SerializeField] private float startHeight = 1.0f;

        [Tooltip("O ile unosi się w górę.")]
        [SerializeField] private float riseHeight = 1.6f;

        [Tooltip("Odstęp w bok między kolejnymi nagrodami z jednej serii.")]
        [SerializeField, Min(0f)] private float spread = 0.7f;

        [Header("Rozmiar")]
        [Tooltip("Szerokość ikony w jednostkach świata.")]
        [SerializeField, Min(0.05f)] private float size = 0.5f;

        [Tooltip("Ile razy większa jest nagroda rzadka lub z gwarancji.")]
        [SerializeField, Min(1f)] private float highlightScale = 1.6f;

        private static Sprite defaultSprite;

        private float age;
        private float life = 1f;
        private float iconFit = 1f;
        private bool highlight;
        private Vector3 start;
        private Vector3 end;
        private Camera viewCamera;
        private Color iconColor = Color.white;
        private Color glowColor = Color.white;
        private SpriteRenderer frameRenderer;
        private Color frameColor = Color.white;
        private float frameFit = 1f;
        private bool playing;

        // Tworzy efekt w kodzie (to samo robi menu tworzące prefab). Sprite'y zostają puste i dostają kółko dopiero przy odtwarzaniu.
        public static RewardFlyEffect CreateDefault()
        {
            var root = new GameObject("RewardFlyEffect");
            var effect = root.AddComponent<RewardFlyEffect>();

            effect.glowRenderer = CreateRenderer("Glow", root.transform, GlowSortingOrder);
            effect.iconRenderer = CreateRenderer("Icon", root.transform, IconSortingOrder);
            return effect;
        }

        private static SpriteRenderer CreateRenderer(string objectName, Transform parent, int sortingOrder)
        {
            var go = new GameObject(objectName);
            go.transform.SetParent(parent, false);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sortingOrder = sortingOrder;
            return renderer;
        }

        // Tworzy efekt z prefabu (albo domyślny, gdy prefab jest pusty) i od razu go odtwarza.
        // origin: obiekt statuy (nagroda startuje nad nim). Bez niego efekt pojawia się przed kamerą.
        public static RewardFlyEffect Spawn(RewardFlyEffect prefab, Transform origin, RewardRevealedInfo info,
            Sprite icon, Color color)
        {
            return Spawn(prefab, origin, info, icon, color, null, false);
        }

        // frame: własna ramka rzadkości rysowana na ikonie (null = bez ramki). tintFrame: barwi ramkę kolorem rzadkości.
        public static RewardFlyEffect Spawn(RewardFlyEffect prefab, Transform origin, RewardRevealedInfo info,
            Sprite icon, Color color, Sprite frame, bool tintFrame)
        {
            RewardFlyEffect effect = prefab != null ? Instantiate(prefab) : CreateDefault();
            effect.Play(origin, info, icon, color, frame, tintFrame);
            return effect;
        }

        public void Play(Transform origin, RewardRevealedInfo info, Sprite icon, Color color)
        {
            Play(origin, info, icon, color, null, false);
        }

        public void Play(Transform origin, RewardRevealedInfo info, Sprite icon, Color color, Sprite frame, bool tintFrame)
        {
            viewCamera = Camera.main;
            Vector3 right = viewCamera != null ? viewCamera.transform.right : Vector3.right;
            Vector3 basePosition;
            if (origin != null)
                basePosition = origin.position;
            else if (viewCamera != null)
                basePosition = viewCamera.transform.position + viewCamera.transform.forward * 3f;
            else
                basePosition = Vector3.zero;

            // Seria rozkłada się symetrycznie wokół statuy: nagroda środkowa leci prosto w górę.
            float offset = (info.Index - (info.Total - 1) * 0.5f) * spread;
            start = basePosition + Vector3.up * startHeight;
            end = start + Vector3.up * riseHeight + right * offset;

            highlight = info.IsHighlight;
            life = duration * (highlight ? highlightDurationMultiplier : 1f);
            age = 0f;

            if (iconRenderer != null)
            {
                Sprite shown = icon != null ? icon : (iconRenderer.sprite != null ? iconRenderer.sprite : DefaultSprite());
                iconRenderer.sprite = shown;
                iconColor = icon != null ? Color.white : color;
                Vector3 bounds = shown.bounds.size;
                iconFit = size / Mathf.Max(Mathf.Max(bounds.x, bounds.y), 0.0001f);
            }

            if (frame != null)
            {
                if (frameRenderer == null)
                    frameRenderer = CreateRenderer("Frame", transform, IconSortingOrder + 1);
                frameRenderer.enabled = true;
                frameRenderer.sprite = frame;
                frameColor = tintFrame ? color : Color.white;
                Vector3 frameBounds = frame.bounds.size;
                frameFit = size / Mathf.Max(Mathf.Max(frameBounds.x, frameBounds.y), 0.0001f);
            }
            else if (frameRenderer != null)
            {
                frameRenderer.enabled = false;
            }

            if (glowRenderer != null)
            {
                glowRenderer.enabled = highlight;
                if (glowRenderer.sprite == null)
                    glowRenderer.sprite = DefaultSprite();
                glowColor = new Color(color.r, color.g, color.b, 0.45f);
            }

            playing = true;
            transform.position = start;
            Apply(0f);
        }

        private void Update()
        {
            if (!playing)
                return;

            // Czas bez skali, żeby efekt działał także przy wstrzymanej grze (okno statuy często ją zatrzymuje).
            age += Time.unscaledDeltaTime;
            float t = age / life;
            if (t >= 1f)
            {
                Destroy(gameObject);
                playing = false;
                return;
            }
            Apply(t);
        }

        private void LateUpdate()
        {
            // Zawsze ustawiony przodem do kamery, nawet gdy kamera się rusza.
            if (viewCamera != null)
                transform.rotation = viewCamera.transform.rotation;
        }

        private void Apply(float t)
        {
            transform.position = Vector3.Lerp(start, end, EaseOutQuart(Mathf.Clamp01(t)));

            // Pierwsze 20 % czasu nagroda „wyskakuje”, ostatnie 30 % blaknie.
            float grow = t < 0.2f ? EaseOutBack(t / 0.2f) : 1f;
            float fade = t > 0.7f ? 1f - (t - 0.7f) / 0.3f : 1f;
            float scale = grow * (highlight ? highlightScale : 1f);

            if (iconRenderer != null)
            {
                iconRenderer.transform.localScale = Vector3.one * (iconFit * scale);
                SetAlpha(iconRenderer, iconColor, fade);
            }

            if (frameRenderer != null && frameRenderer.enabled)
            {
                frameRenderer.transform.localScale = Vector3.one * (frameFit * scale);
                SetAlpha(frameRenderer, frameColor, fade);
            }

            if (glowRenderer != null && glowRenderer.enabled)
            {
                float pulse = 1f + 0.12f * Mathf.Sin(age * 12f);
                glowRenderer.transform.localScale = Vector3.one * (size * GlowFactor * scale * pulse);
                SetAlpha(glowRenderer, glowColor, fade);
            }
        }

        private static void SetAlpha(SpriteRenderer renderer, Color baseColor, float alpha)
        {
            Color color = baseColor;
            color.a = baseColor.a * Mathf.Clamp01(alpha);
            renderer.color = color;
        }

        private static float EaseOutQuart(float t)
        {
            float inverse = 1f - t;
            return 1f - inverse * inverse * inverse * inverse;
        }

        private static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float shifted = t - 1f;
            return 1f + c3 * shifted * shifted * shifted + c1 * shifted * shifted;
        }

        // Miękkie białe kółko 64 × 64 px (1 jednostka świata). Kolor nadaje mu rzadkość nagrody.
        private static Sprite DefaultSprite()
        {
            if (defaultSprite != null)
                return defaultSprite;

            const int pixelSize = 64;
            var texture = new Texture2D(pixelSize, pixelSize, TextureFormat.RGBA32, false);
            texture.name = "RewardFlyCircle";
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.hideFlags = HideFlags.HideAndDontSave;

            var pixels = new Color32[pixelSize * pixelSize];
            float center = (pixelSize - 1) * 0.5f;
            for (int y = 0; y < pixelSize; y++)
            {
                for (int x = 0; x < pixelSize; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float distance = Mathf.Sqrt(dx * dx + dy * dy) / center;
                    float alpha = Mathf.Clamp01((1f - distance) * 6f);
                    pixels[y * pixelSize + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply();

            defaultSprite = Sprite.Create(texture, new Rect(0f, 0f, pixelSize, pixelSize), new Vector2(0.5f, 0.5f), pixelSize);
            defaultSprite.name = "RewardFlyCircle";
            defaultSprite.hideFlags = HideFlags.HideAndDontSave;
            return defaultSprite;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            defaultSprite = null;
        }
    }
}
