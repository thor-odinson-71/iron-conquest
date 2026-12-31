using System;
using System.Collections.Generic;
using System.Linq;
using IronConquest.Core.Simulation;

namespace IronConquest.Core.Strategy
{
    public sealed class StrategySeat
    {
        public IAIStrategy Strategy { get; }
        public bool IsHard { get; }
        public StrategySeat(IAIStrategy strategy, bool hard)
        { Strategy = strategy ?? throw new ArgumentNullException(nameof(strategy)); IsHard = hard; }
    }

    // Only the driver sees the trusted match. Each player gets its own strategy instance.
    public static class StrategySimulationRunner
    {
        public static void Run(SimulationMatch game, IReadOnlyDictionary<string, StrategySeat> seats,
            Action<SimulationMatch, SimulationPhase, string> afterCommand = null)
        {
            if (game.Players.Any(p => !seats.ContainsKey(p.Id)) ||
                seats.Values.Select(s => s.Strategy).Distinct().Count() != seats.Count)
                throw new ArgumentException("Each player requires a separate strategy instance.");
            foreach (var seat in seats.Values) seat.Strategy.ResetMatch();
            while (game.Phase != SimulationPhase.Completed)
            {
                var phase = game.Phase;
                var actor = game.CurrentPlayer;
                var seat = seats[actor.Id];
                var policy = seat.Strategy;
                var view = game.CreateStrategyView(seat.IsHard);
                switch (phase)
                {
                    case SimulationPhase.InitialPlacement:
                        game.PlaceInitialArmy(policy.SelectPlacement(view, true));
                        break;
                    case SimulationPhase.Allocating:
                        policy.ResetTurn();
                        var trade = policy.SelectTrade(view);
                        if (trade.Count > 0) game.Trade(trade.Select(i => actor.Hand[i].Id).ToArray());
                        game.BeginPlacement();
                        break;
                    case SimulationPhase.Placing:
                        if (game.ArmiesToPlace > 0) game.PlaceArmies(policy.SelectPlacement(view, false));
                        else game.BeginAttack();
                        break;
                    case SimulationPhase.Attacking:
                        var attack = policy.SelectAttack(view);
                        if (attack == null) game.BeginRegroup();
                        else
                        {
                            var outcome = game.Attack(attack.SourceId, attack.TargetId);
                            policy.RecordAttack(actor.Id, attack.SourceId, attack.TargetId,
                                outcome.AttackerLosses, outcome.DefenderLosses);
                        }
                        break;
                    case SimulationPhase.Occupying:
                        game.Occupy(policy.SelectOccupation(view, game.PendingOccupationSource,
                            game.PendingOccupationTarget, 1, game.PendingOccupationMaximum));
                        break;
                    case SimulationPhase.Regrouping:
                        var regroup = policy.SelectRegroup(view);
                        if (regroup == null) game.SkipRegroup();
                        else game.Regroup(regroup.SourceId, regroup.TargetId, regroup.Armies);
                        break;
                    case SimulationPhase.FinishTurn:
                        game.EndTurn();
                        break;
                    default: throw new InvalidOperationException("Unhandled phase");
                }
                afterCommand?.Invoke(game, phase, actor.Id);
            }
        }
    }
}
