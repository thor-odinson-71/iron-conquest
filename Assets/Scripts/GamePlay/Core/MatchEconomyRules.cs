using System;

namespace IronConquest.Core
{
    // One source of truth for the live game and headless simulation.
    public static class MatchEconomyRules
    {
        public const int MaxBonusCards = 5;
        public const int InitialTradeBonus = 4;
        public const int TradeBonusIncrement = 2;
        public const int OwnedCardTerritoryBonus = 2;
        public const int WildcardCount = 2;

        public static int StartingArmies(int players)
            => players >= 2 && players <= 6 ? 50 - 5 * players : 0;

        public static int TerritoryReinforcements(int owned)
            => Math.Max(3, owned / 3);
    }
}
