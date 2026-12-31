using System;

namespace IronConquest.Core
{
    public static class TurnOrderRules
    {
        // Start after the last player and wrap at the end; -1 means no eligible player.
        public static int FindNext(int playerCount, int currentIndex, Func<int, bool> isEligible)
        {
            if (playerCount <= 0)
                return -1;
            if (isEligible == null)
                throw new ArgumentNullException(nameof(isEligible));
            if (currentIndex < -1 || currentIndex >= playerCount)
                currentIndex = -1;
            for (int checkedPlayers = 0; checkedPlayers < playerCount; checkedPlayers++)
            {
                currentIndex = (currentIndex + 1) % playerCount;
                if (isEligible(currentIndex))
                    return currentIndex;
            }
            return -1;
        }
    }
}
