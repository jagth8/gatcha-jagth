namespace StatuaNagrod
{
    // Zabezpieczenie przed podwójnym kliknięciem (i przed trzymaniem klawisza).
    // Przyjmuje jedno wejście, a kolejne odrzuca, dopóki nie minie czas odczekania (cooldown).
    // Czas podajemy z zewnątrz (w grze: Time.realtimeSinceStartupAsDouble), więc klasa działa bez Unity i da się ją testować.
    public sealed class PullGate
    {
        public const double DefaultCooldownSeconds = 0.35;

        private bool hasEntered;
        private double lastEntrySeconds;

        public PullGate(double cooldownSeconds = DefaultCooldownSeconds)
        {
            CooldownSeconds = cooldownSeconds < 0 ? 0 : cooldownSeconds;
        }

        public double CooldownSeconds { get; }

        // true = wejście przyjęte (można losować). false = to jest powtórzenie w czasie odczekania.
        // Odrzucone wejście nie wydłuża odczekania. Zegar, który cofnął się do tyłu, nie blokuje na stałe.
        public bool TryEnter(double nowSeconds)
        {
            if (hasEntered && nowSeconds >= lastEntrySeconds && nowSeconds - lastEntrySeconds < CooldownSeconds)
                return false;

            hasEntered = true;
            lastEntrySeconds = nowSeconds;
            return true;
        }

        public void Reset()
        {
            hasEntered = false;
            lastEntrySeconds = 0;
        }
    }
}
