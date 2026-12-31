using System.Collections.Generic;

namespace IronConquest.Core.Strategy
{
    public sealed class StrategyMove
    {
        public string SourceId { get; }
        public string TargetId { get; }
        public int Armies { get; }
        public int Score { get; }
        public StrategyMove(string source, string target, int armies, int score)
        { SourceId = source; TargetId = target; Armies = armies; Score = score; }
    }

    public interface IAIStrategy
    {
        void ResetMatch();
        void ResetTurn();
        void RecordAttack(string playerId, string sourceId, string targetId, int attackerLosses, int defenderLosses);
        string SelectPlacement(StrategyView view, bool initial);
        StrategyMove SelectAttack(StrategyView view);
        StrategyMove SelectRegroup(StrategyView view);
        int SelectOccupation(StrategyView view, string source, string target, int min, int max);
        IReadOnlyList<int> SelectTrade(StrategyView view);
    }
}
