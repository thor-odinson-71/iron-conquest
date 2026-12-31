using System;

namespace IronConquest.Core.Strategy
{
    // Stateless variation: no shared RNG, no dependence on execution order or wall clock.
    // The same seed, board, actor and action candidate yield the same bounded tie-break.
    internal static class DecisionVariation
    {
        private static uint Add(uint hash, uint value)
        {
            unchecked { return (hash ^ value) * 16777619u; }
        }
        private static uint Add(uint hash, string value)
        {
            if (value != null)
                foreach (char c in value) hash = Add(hash, c);
            return Add(hash, 0xffffffffu);
        }

        public static uint Context(int seed, StrategyView view, string action)
        {
            uint hash = Add(2166136261u, unchecked((uint)seed));
            hash = Add(hash, action);
            hash = Add(hash, view.PlayerId);
            hash = Add(hash, view.EarnedCardThisTurn ? 1u : 0u);
            foreach (var t in view.Territories)
            {
                hash = Add(hash, t.id);
                hash = Add(hash, t.owner);
                hash = Add(hash, unchecked((uint)t.armyCount));
            }
            return hash;
        }

        public static long Rank(int score, uint context, int width, string source, string target = null)
        {
            if (width <= 0) return score;
            uint h = Add(Add(context, source), target);
            unchecked
            {
                h ^= h >> 16; h *= 0x7feb352du;
                h ^= h >> 15; h *= 0x846ca68bu;
                h ^= h >> 16;
            }
            // Only candidates within width points of the top base score can displace it.
            return (long)score + h % (uint)(width + 1);
        }
    }
}
