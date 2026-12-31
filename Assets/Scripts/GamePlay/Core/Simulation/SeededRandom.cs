using System;
using System.Collections.Generic;

namespace IronConquest.Core.Simulation
{
    // Explicit algorithm, independent of Unity and System.Random implementations.
    public sealed class SeededRandom
    {
        private ulong state;

        public SeededRandom(int seed) => state = unchecked((uint)seed);

        public uint NextUInt()
        {
            // SplitMix64: every 32-bit seed maps to a distinct initial state.
            unchecked
            {
                ulong x = state += 0x9E3779B97F4A7C15UL;
                x = (x ^ (x >> 30)) * 0xBF58476D1CE4E5B9UL;
                x = (x ^ (x >> 27)) * 0x94D049BB133111EBUL;
                return (uint)((x ^ (x >> 31)) >> 32);
            }
        }

        public int Next(int exclusiveMaximum)
        {
            if (exclusiveMaximum <= 0) throw new ArgumentOutOfRangeException(nameof(exclusiveMaximum));
            uint bound = (uint)exclusiveMaximum;
            uint threshold = unchecked(0u - bound) % bound;
            uint value;
            do { value = NextUInt(); } while (value < threshold);
            return (int)(value % bound);
        }

        public void Shuffle<T>(IList<T> items)
        {
            for (int i = items.Count - 1; i > 0; i--)
            {
                int j = Next(i + 1);
                T tmp = items[i]; items[i] = items[j]; items[j] = tmp;
            }
        }
    }
}
