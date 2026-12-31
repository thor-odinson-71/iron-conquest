using System;
using System.Collections.Generic;
using System.Linq;
using IronConquest.Core;
using IronConquest.Core.Simulation;
using NUnit.Framework;

namespace IronConquest.Tests
{
    public class SimulationMatchTests
    {
        private static SimulationTerritoryDefinition T(string id, string continent, params string[] neighbors)
            => new SimulationTerritoryDefinition(id, continent, SimulationCardType.Infantry, neighbors);

        private static SimulationScenario Scenario(int seed = 41, int turns = 30, bool fixedPositions = true,
            SimulationMission firstMission = null, SimulationMission secondMission = null,
            SimulationMission thirdMission = null, bool directed = false)
        {
            return new SimulationScenario(
                new[] { new SimulationPlayerDefinition("a", "Napoleon", "strategist", firstMission),
                        new SimulationPlayerDefinition("b", "Hannibal", "tactician", secondMission),
                        new SimulationPlayerDefinition("c", "Caesar", "consolidator", thirdMission) },
                new[] { T("a1", "west", "a2", "b1"), T("a2", "west", "a1", "b2"),
                    T("b1", "center", directed ? new[] { "b2", "c1" } : new[] { "a1", "b2", "c1" }),
                    T("b2", "center", "a2", "b1", "c2"), T("c1", "east", "b1", "c2"), T("c2", "east", "b2", "c1") },
                new Dictionary<string, int> { ["west"] = 2, ["center"] = 3, ["east"] = 2 },
                seed, turns, fixedPositions ? new[] {
                    new SimulationPosition("a1", "a", 30), new SimulationPosition("a2", "a", 2),
                    new SimulationPosition("b1", "b", 1), new SimulationPosition("b2", "b", 1),
                    new SimulationPosition("c1", "c", 1), new SimulationPosition("c2", "c", 1) } : null);
        }

        private static void StartAttack(SimulationMatch game, string reinforce)
        {
            game.BeginPlacement();
            game.PlaceArmies(reinforce, game.ArmiesToPlace);
            game.BeginAttack();
        }

        private static void EndWithoutAttack(SimulationMatch game)
        {
            StartAttack(game, game.Territories.First(t => t.OwnerId == game.CurrentPlayer.Id).Id);
            game.BeginRegroup(); game.SkipRegroup(); game.EndTurn();
        }

        private static void Capture(SimulationMatch game, string from, string to, int move)
        {
            int rolls = 0;
            while (game.Phase == SimulationPhase.Attacking && game.GetTerritory(to).OwnerId != game.CurrentPlayer.Id)
            {
                Assert.That(++rolls, Is.LessThan(100));
                game.Attack(from, to);
            }
            Assert.That(game.Phase, Is.EqualTo(SimulationPhase.Occupying));
            game.Occupy(move);
        }

        [TestCase(2, 40)]
        [TestCase(3, 35)]
        [TestCase(4, 30)]
        [TestCase(5, 25)]
        [TestCase(6, 20)]
        public void SharedStartingArmies(int players, int expected)
            => Assert.That(MatchEconomyRules.StartingArmies(players), Is.EqualTo(expected));

        [Test]
        public void ExplicitScenarioHasStableNamedPlayersAndRealReinforcements()
        {
            var game = new SimulationMatch(Scenario());
            Assert.That(game.CurrentPlayer.Definition.Name, Is.EqualTo("Napoleon"));
            Assert.That(game.CurrentPlayer.Definition.StrategyId, Is.EqualTo("strategist"));
            Assert.That(game.ArmiesToPlace, Is.EqualTo(5));
            Assert.That(game.Phase, Is.EqualTo(SimulationPhase.Allocating));
        }

        [Test]
        public void RandomInitializationDistributesExactStartingArmies()
        {
            var game = new SimulationMatch(Scenario(fixedPositions: false));
            Assert.That(game.Phase, Is.EqualTo(SimulationPhase.InitialPlacement));
            int placements = 0;
            while (game.Phase == SimulationPhase.InitialPlacement)
            {
                game.PlaceInitialArmy(game.Territories.First(t => t.OwnerId == game.CurrentPlayer.Id).Id);
                Assert.That(++placements, Is.LessThanOrEqualTo(105));
            }
            foreach (var p in game.Players)
                Assert.That(game.Territories.Where(t => t.OwnerId == p.Id).Sum(t => t.Armies), Is.EqualTo(35));
            Assert.That(placements, Is.EqualTo(99));
            Assert.That(game.TurnsStarted, Is.EqualTo(1));
        }

        [Test]
        public void SameSeedReproducesSetupAndDice()
        {
            var a = new SimulationMatch(Scenario());
            var b = new SimulationMatch(Scenario());
            StartAttack(a, "a1"); StartAttack(b, "a1");
            var r1 = a.Attack("a1", "b1"); var r2 = b.Attack("a1", "b1");
            Assert.That(r1.AttackDice, Is.EqualTo(r2.AttackDice));
            Assert.That(r1.DefenseDice, Is.EqualTo(r2.DefenseDice));
            Assert.That(a.GetTerritory("a1").Armies, Is.EqualTo(b.GetTerritory("a1").Armies));
            var x = new SimulationMatch(Scenario(fixedPositions: false));
            var y = new SimulationMatch(Scenario(fixedPositions: false));
            Assert.That(x.Territories.Select(t => t.OwnerId), Is.EqualTo(y.Territories.Select(t => t.OwnerId)));
            Assert.That(x.Players.Select(p => p.Id), Is.EqualTo(y.Players.Select(p => p.Id)));
        }

        [Test]
        public void RejectedCommandsDoNotConsumeDiceOrChangeState()
        {
            var a = new SimulationMatch(Scenario());
            var b = new SimulationMatch(Scenario());
            Assert.Throws<InvalidOperationException>(() => a.Attack("a1", "b1"));
            a.BeginPlacement();
            Assert.Throws<InvalidOperationException>(() => a.PlaceArmies("b1"));
            Assert.Throws<InvalidOperationException>(() => a.PlaceArmies("a1", 6));
            Assert.Throws<InvalidOperationException>(a.BeginAttack);
            a.PlaceArmies("a1", 5); a.BeginAttack();
            Assert.Throws<InvalidOperationException>(() => a.Attack("a1", "c1"));
            Assert.Throws<InvalidOperationException>(() => a.Attack("a1", "a2"));
            StartAttack(b, "a1");
            Assert.That(a.Attack("a1", "b1").AttackDice, Is.EqualTo(b.Attack("a1", "b1").AttackDice));
        }

        [Test]
        public void CaptureRequiresOccupationAndOneCardPerTurn()
        {
            var game = new SimulationMatch(Scenario());
            StartAttack(game, "a1");
            // First conquest by a very large force, then second adjacent enemy.
            int rolls = 0;
            while (game.Phase == SimulationPhase.Attacking)
            { game.Attack("a1", "b1"); Assert.That(++rolls, Is.LessThan(35)); }
            Assert.That(game.GetTerritory("b1").Armies, Is.Zero);
            Assert.Throws<InvalidOperationException>(game.BeginRegroup);
            Assert.Throws<InvalidOperationException>(() => game.Occupy(0));
            Assert.Throws<InvalidOperationException>(() => game.Occupy(game.GetTerritory("a1").Armies));
            game.Occupy(game.PendingOccupationMaximum);
            Capture(game, "b1", "b2", 1);
            Assert.That(game.Players.Single(p => p.Id == "b").Defeated, Is.True);
            Assert.That(game.CurrentPlayer.Conquests, Is.EqualTo(2));
            Assert.That(game.CurrentPlayer.CardsEarned, Is.Zero);
            game.BeginRegroup(); game.SkipRegroup(); game.EndTurn();
            Assert.That(game.Players.Single(p => p.Id == "a").CardsEarned, Is.EqualTo(1));
            Assert.That(game.CurrentPlayer.Id, Is.EqualTo("c"));
        }

        [Test]
        public void RegroupIsSingleLegalAdjacentMoveAndConservesArmies()
        {
            var game = new SimulationMatch(Scenario());
            StartAttack(game, "a1"); game.BeginRegroup();
            Assert.Throws<InvalidOperationException>(() => game.Regroup("a1", "b1", 1));
            int total = game.Territories.Sum(t => t.Armies);
            game.Regroup("a1", "a2", 2);
            Assert.That(game.Phase, Is.EqualTo(SimulationPhase.FinishTurn));
            Assert.That(game.Territories.Sum(t => t.Armies), Is.EqualTo(total));
            Assert.Throws<InvalidOperationException>(() => game.Regroup("a1", "a2", 1));
            game.EndTurn();
            Assert.That(game.CurrentPlayer.Id, Is.EqualTo("b"));
        }

        [Test]
        public void TurnLimitIsDrawAndDoesNotStartExtraTurn()
        {
            var game = new SimulationMatch(Scenario(turns: 3));
            for (int i = 0; i < 3; i++) EndWithoutAttack(game);
            Assert.That(game.Phase, Is.EqualTo(SimulationPhase.Completed));
            Assert.That(game.EndReason, Is.EqualTo(SimulationEndReason.TurnLimit));
            Assert.That(game.WinnerId, Is.Null);
            Assert.That(game.TurnsStarted, Is.EqualTo(3));
            Assert.Throws<InvalidOperationException>(game.EndTurn);
        }

        [Test]
        public void EliminationMissionCompletesOnlyAfterOccupation()
        {
            var game = new SimulationMatch(Scenario(firstMission: SimulationMission.DestroyPlayer("b")));
            StartAttack(game, "a1");
            Capture(game, "a1", "b1", 20);
            Capture(game, "b1", "b2", 1);
            Assert.That(game.WinnerId, Is.EqualTo("a"));
            Assert.That(game.EndReason, Is.EqualTo(SimulationEndReason.MissionCompleted));
            Assert.That(game.Players.Single(p => p.Id == "a").CardsEarned, Is.Zero);
        }

        [Test]
        public void TerritoryMissionChecksMinimumArmiesAtEndOfTurn()
        {
            var game = new SimulationMatch(Scenario(firstMission: SimulationMission.ConquerTerritories(2, 3)));
            EndWithoutAttack(game);
            Assert.That(game.WinnerId, Is.Null);
            EndWithoutAttack(game); EndWithoutAttack(game);
            StartAttack(game, "a2");
            game.BeginRegroup(); game.SkipRegroup(); game.EndTurn();
            Assert.That(game.WinnerId, Is.EqualTo("a"));
        }

        [Test]
        public void RequiredAndAdditionalContinentMissionCanWin()
        {
            var game = new SimulationMatch(Scenario(firstMission: SimulationMission.ConquerContinents(new[] { "west" }, 1)));
            StartAttack(game, "a1");
            Capture(game, "a1", "b1", 20);
            Capture(game, "b1", "b2", 1);
            Assert.That(game.WinnerId, Is.EqualTo("a"));
        }

        [Test]
        public void DirectedEdgesAreNotSilentlySymmetrized()
        {
            var game = new SimulationMatch(Scenario(directed: true));
            EndWithoutAttack(game); StartAttack(game, "b1");
            Assert.Throws<InvalidOperationException>(() => game.Attack("b1", "a1"));
        }

        [Test]
        public void InvalidCardTradeIsAtomic()
        {
            var game = new SimulationMatch(Scenario());
            int deck = game.DeckCount, budget = game.ArmiesToPlace;
            Assert.That(game.CanTrade(new[] { "missing", "missing", "missing" }), Is.False);
            Assert.Throws<InvalidOperationException>(() => game.Trade(new[] { "missing", "missing", "missing" }));
            Assert.That(game.DeckCount, Is.EqualTo(deck));
            Assert.That(game.ArmiesToPlace, Is.EqualTo(budget));
            Assert.That(game.NextTradeBonus, Is.EqualTo(4));
        }

        [Test]
        public void WorldDominationTerminatesImmediatelyAfterOccupation()
        {
            var game = new SimulationMatch(Scenario());
            StartAttack(game, "a1");
            Capture(game, "a1", "b1", 25);
            Capture(game, "b1", "b2", 1);
            Capture(game, "b1", "c1", 18);
            Capture(game, "c1", "c2", 1);
            Assert.That(game.WinnerId, Is.EqualTo("a"));
            Assert.That(game.EndReason, Is.EqualTo(SimulationEndReason.WorldDomination));
            Assert.That(game.Players.Where(x => x.Id != "a").All(x => x.Defeated), Is.True);
        }

        [Test]
        public void ThreeCardsCanBeTradedWithRealEconomyAndNoCardDuplication()
        {
            var original = Scenario();
            var positions = original.Positions.Select(p =>
                p.TerritoryId == "a1" || p.TerritoryId == "b2"
                    ? new SimulationPosition(p.TerritoryId, p.OwnerId, 100) : p);
            var game = new SimulationMatch(new SimulationScenario(original.Players, original.Territories,
                original.ContinentBonuses.ToDictionary(kv => kv.Key, kv => kv.Value), 41, 30, positions));
            for (int i = 0; i < 3; i++)
            {
                StartAttack(game, "a1"); Capture(game, "a1", "b1", 1);
                game.BeginRegroup(); game.SkipRegroup(); game.EndTurn();
                StartAttack(game, "b2"); Capture(game, "b2", "b1", 1);
                game.BeginRegroup(); game.SkipRegroup(); game.EndTurn();
                EndWithoutAttack(game);
            }
            Assert.That(game.CurrentPlayer.Id, Is.EqualTo("a"));
            var cards = game.CurrentPlayer.Hand.ToArray();
            Assert.That(cards.Length, Is.EqualTo(3));
            int ownedCards = cards.Count(c => c.TerritoryId != null && game.GetTerritory(c.TerritoryId).OwnerId == "a");
            int armies = game.Territories.Sum(t => t.Armies), budget = game.ArmiesToPlace;
            var ids = cards.Select(c => c.Id).ToArray();
            Assert.That(game.CanTrade(ids), Is.True);
            Assert.That(game.CanTrade(new[] { ids[0], ids[0], ids[1] }), Is.False);
            game.Trade(ids);
            Assert.That(game.ArmiesToPlace, Is.EqualTo(budget + 4));
            Assert.That(game.NextTradeBonus, Is.EqualTo(6));
            Assert.That(game.CurrentPlayer.Hand, Is.Empty);
            Assert.That(game.DiscardCount, Is.EqualTo(3));
            Assert.That(game.Territories.Sum(t => t.Armies), Is.EqualTo(armies + 2 * ownedCards));
            Assert.That(game.DeckCount + game.DiscardCount + game.Players.Sum(p => p.Hand.Count), Is.EqualTo(8));
        }

        [Test]
        public void SeedGeneratorHasStableSequenceAndLegalBounds()
        {
            var a = new SeededRandom(42);
            var b = new SeededRandom(42);
            Assert.That(a.NextUInt(), Is.EqualTo(3184996902u));
            Assert.That(b.NextUInt(), Is.EqualTo(3184996902u));
            for (int i = 0; i < 1000; i++)
            {
                int value = a.Next(6);
                Assert.That(value, Is.InRange(0, 5));
                Assert.That(value, Is.EqualTo(b.Next(6)));
            }
        }
    }
}
