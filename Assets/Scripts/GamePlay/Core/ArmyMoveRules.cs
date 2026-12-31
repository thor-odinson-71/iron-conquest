using System;

namespace IronConquest.Core
{
    public static class ArmyMoveRules
    {
        // Dialog bounds are normalized before applying either a human or AI choice.
        public static int ClampRequested(int requested, int minimum, int maximum)
        {
            minimum = Math.Max(0, minimum);
            maximum = Math.Max(minimum, maximum);
            return Math.Min(maximum, Math.Max(minimum, requested));
        }
    }
}
