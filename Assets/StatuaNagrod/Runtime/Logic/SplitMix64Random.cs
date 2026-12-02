using System;

namespace StatuaNagrod
{
    // Własny generator liczb losowych (SplitMix64). Przy tym samym ziarnie daje zawsze ten sam ciąg liczb,
    // na każdej platformie i w każdej wersji Unity. Dzięki temu testy i symulator są powtarzalne.
    public sealed class SplitMix64Random : IRandomSource
    {
        private ulong state;

        public SplitMix64Random(ulong seed)
        {
            state = seed;
        }

        public SplitMix64Random(int seed)
        {
            state = unchecked((ulong)(long)seed);
        }

        // Aktualny stan generatora. Zapisany i wczytany ponownie daje dalszy ciąg tych samych liczb.
        public ulong State
        {
            get { return state; }
        }

        // Generator z losowym ziarnem, do użycia w prawdziwej rozgrywce.
        public static SplitMix64Random CreateWithRandomSeed()
        {
            return new SplitMix64Random(BitConverter.ToUInt64(Guid.NewGuid().ToByteArray(), 0));
        }

        public ulong NextUInt64()
        {
            unchecked
            {
                state += 0x9E3779B97F4A7C15UL;
                ulong z = state;
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                return z ^ (z >> 31);
            }
        }

        public long NextBelow(long exclusiveMax)
        {
            if (exclusiveMax <= 0)
                throw new ArgumentOutOfRangeException("exclusiveMax", "Górna granica musi być większa od 0.");

            ulong bound = (ulong)exclusiveMax;

            // Odrzucamy skrajne wartości, żeby żaden wynik nie był trafiany częściej od pozostałych.
            ulong threshold = unchecked(0UL - bound) % bound;
            ulong value;
            do
            {
                value = NextUInt64();
            }
            while (value < threshold);

            return (long)(value % bound);
        }
    }
}
