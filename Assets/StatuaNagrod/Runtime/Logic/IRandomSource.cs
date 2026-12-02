namespace StatuaNagrod
{
    // Źródło liczb losowych. W grze i w symulatorze używamy SplitMix64Random,
    // a w testach podstawiamy własne, "zaprogramowane" źródło.
    public interface IRandomSource
    {
        // Zwraca liczbę całkowitą z przedziału od 0 do exclusiveMax - 1. exclusiveMax musi być większe od 0.
        long NextBelow(long exclusiveMax);
    }
}
