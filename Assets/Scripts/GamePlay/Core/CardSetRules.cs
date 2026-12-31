using System;
using System.Collections.Generic;

namespace IronConquest.Core
{
    public static class CardSetRules
    {
        public static bool IsValid<T>(IReadOnlyList<T> types, T wildcard)
        {
            if (types == null || types.Count != 3)
                return false;
            var comparer = EqualityComparer<T>.Default;
            if (comparer.Equals(types[0], wildcard) || comparer.Equals(types[1], wildcard) ||
                comparer.Equals(types[2], wildcard))
                return true;
            bool firstSecond = comparer.Equals(types[0], types[1]);
            bool firstThird = comparer.Equals(types[0], types[2]);
            bool secondThird = comparer.Equals(types[1], types[2]);
            return (firstSecond && firstThird) || (!firstSecond && !firstThird && !secondThird);
        }

        // Real card instances, not merely matching types; no one card can count twice.
        public static bool HasDistinctOwnedCards<T>(IReadOnlyList<T> hand, IReadOnlyList<T> selected) where T : class
        {
            if (hand == null || selected == null || selected.Count != 3)
                return false;
            for (int i = 0; i < selected.Count; i++)
            {
                if (selected[i] == null)
                    return false;
                for (int j = 0; j < i; j++)
                    if (object.ReferenceEquals(selected[i], selected[j]))
                        return false;
                bool owned = false;
                foreach (T card in hand)
                    if (object.ReferenceEquals(selected[i], card))
                    {
                        owned = true;
                        break;
                    }
                if (!owned)
                    return false;
            }
            return true;
        }
    }
}
