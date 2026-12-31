using System;
using System.Collections.Generic;
using System.Linq;
using IronConquest.Core.Simulation;
using IronConquest.Core.Strategy;
using NUnit.Framework;

namespace IronConquest.Tests
{
    public class SharedStrategyTests
    {
        private static SimulationMatch Match(SimulationMission opponentMission = null)
        {
            var scenario = new SimulationScenario(
                new[] { new SimulationPlayerDefinition("a", "Normal A", "normal"),
                        new SimulationPlayerDefinition("b", "Schwer B", "hard", opponentMission) },
                new[] {
                    new SimulationTerritoryDefinition("a1", "west", SimulationCardType.Infantry, new[] { "a2", "b1" }),
                    new SimulationTerritoryDefinition("a2", "west", SimulationCardType.Artillery, new[] { "a1", "b2" }),
                    new SimulationTerritoryDefinition("b1", "east", SimulationCardType.Cavalry, new[] { "a1", "b2" }),
                    new SimulationTerritoryDefinition("b2", "east", SimulationCardType.Artillery, new[] { "a2", "b1" })
                }, new Dictionary<string, int> { ["west"] = 2, ["east"] = 2 }, 42, 30,
                new[] { new SimulationPosition("a1", "a", 16), new SimulationPosition("a2", "a", 1),
                        new SimulationPosition("b1", "b", 1), new SimulationPosition("b2", "b", 3) });
            return new SimulationMatch(scenario);
        }

        [Test]
        public void SnapshotIsDetachedAndOpponentMissionDoesNotAffectDecision()
        {
            var a = Match(SimulationMission.DestroyPlayer("a"));
            var b = Match(SimulationMission.ConquerContinents(new[] { "east" }));
            var first = a.CreateStrategyView(true);
            var second = b.CreateStrategyView(true);
            Assert.That(first.OwnMission, Is.Null);
            Assert.That(second.OwnMission, Is.Null);
            var engine = new StrategicDecisionEngine();
            var other = new StrategicDecisionEngine();
            Assert.That(engine.SelectPlacement(first, false), Is.EqualTo(other.SelectPlacement(second, false)));
            var attack = engine.SelectAttack(first);
            Assert.That(attack, Is.Not.Null);
            var equivalent = other.SelectAttack(second);
            Assert.That(attack.SourceId, Is.EqualTo(equivalent.SourceId));
            Assert.That(attack.TargetId, Is.EqualTo(equivalent.TargetId));
            a.BeginPlacement(); a.PlaceArmies("a1");
            Assert.That(first.GetTerritory("a1").armyCount, Is.EqualTo(16));
            Assert.That(a.CreateStrategyView(true).GetTerritory("a1").armyCount, Is.EqualTo(17));
        }

        [Test]
        public void TradeReturnsFirstValidDistinctIndices()
        {
            var view = new StrategyView("a", true, false, null,
                new[] { SimulationCardType.Infantry, SimulationCardType.Infantry,
                        SimulationCardType.Artillery, SimulationCardType.Cavalry },
                Array.Empty<StrategyTerritory>(), new Dictionary<string, int>(), new Dictionary<int, int>());
            Assert.That(new StrategicDecisionEngine().SelectTrade(view), Is.EqualTo(new[] { 0, 2, 3 }));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SharedEngineSelectsLegalConquestAndOccupation(bool hard)
        {
            var game = Match();
            var strategy = new StrategicDecisionEngine();
            game.BeginPlacement();
            while (game.ArmiesToPlace > 0) game.PlaceArmies(strategy.SelectPlacement(game.CreateStrategyView(hard), false));
            game.BeginAttack();
            var attack = strategy.SelectAttack(game.CreateStrategyView(hard));
            Assert.That(attack, Is.Not.Null);
            Assert.That(game.GetTerritory(attack.SourceId).OwnerId, Is.EqualTo("a"));
            Assert.That(game.GetTerritory(attack.TargetId).OwnerId, Is.EqualTo("b"));
            Assert.That(game.GetTerritory(attack.SourceId).Definition.Neighbors, Does.Contain(attack.TargetId));
            // Force repeated legal rolls on this favorable edge to exercise occupation.
            int rolls = 0;
            while (game.Phase == SimulationPhase.Attacking && game.GetTerritory(attack.SourceId).Armies > 1)
            {
                var outcome = game.Attack(attack.SourceId, attack.TargetId);
                strategy.RecordAttack("a", attack.SourceId, attack.TargetId, outcome.AttackerLosses, outcome.DefenderLosses);
                Assert.That(++rolls, Is.LessThan(40));
            }
            Assert.That(game.Phase, Is.EqualTo(SimulationPhase.Occupying));
            int max = game.PendingOccupationMaximum;
            int move = strategy.SelectOccupation(game.CreateStrategyView(hard), attack.SourceId, attack.TargetId, 1, max);
            Assert.That(move, Is.InRange(1, max));
            game.Occupy(move);
            Assert.That(game.GetTerritory(attack.SourceId).Armies, Is.GreaterThanOrEqualTo(1));
        }

        [Test]
        public void FullRunIsDeterministicAndTerminates()
        {
            var a = Match(); var b = Match();
            foreach (var game in new[] { a, b })
                StrategySimulationRunner.Run(game, new Dictionary<string, StrategySeat>
                {
                    ["a"] = new StrategySeat(new StrategicDecisionEngine(), false),
                    ["b"] = new StrategySeat(new StrategicDecisionEngine(), true)
                });
            Assert.That(a.Phase, Is.EqualTo(SimulationPhase.Completed));
            Assert.That(a.TurnsStarted, Is.LessThanOrEqualTo(30));
            Assert.That(a.EndReason, Is.EqualTo(b.EndReason));
            Assert.That(a.WinnerId, Is.EqualTo(b.WinnerId));
            Assert.That(a.TurnsStarted, Is.EqualTo(b.TurnsStarted));
            Assert.That(a.Territories.Select(t => (t.OwnerId, t.Armies)), Is.EqualTo(b.Territories.Select(t => (t.OwnerId, t.Armies))));
            Assert.That(a.Players.Select(p => p.Conquests), Is.EqualTo(b.Players.Select(p => p.Conquests)));
        }
    }
}
