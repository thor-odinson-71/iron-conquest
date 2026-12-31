using System;
using System.Collections.Generic;
using System.Linq;

namespace IronConquest.Core.Simulation
{
    // Headless authoritative state for a match. One command per decision. Strategies and
    // presentation are external; rejected commands never roll dice or change game state.
    public sealed class SimulationMatch
    {
        private readonly SimulationScenario scenario;
        private readonly SeededRandom random;
        private readonly List<SimulationPlayer> players;
        private readonly Dictionary<string, SimulationPlayer> playersById;
        private readonly Dictionary<string, SimulationTerritory> board;
        private readonly List<SimulationCard> deck = new();
        private readonly List<SimulationCard> discard = new();
        private int currentIndex = -1;
        private string occupationSource, occupationTarget, previousOwner;

        public IReadOnlyList<SimulationPlayer> Players { get; }
        public IReadOnlyList<SimulationTerritory> Territories { get; }
        public SimulationPhase Phase { get; private set; }
        public SimulationPlayer CurrentPlayer => currentIndex < 0 || Phase == SimulationPhase.Completed ? null : players[currentIndex];
        public int TurnsStarted { get; private set; }
        public int ArmiesToPlace { get; private set; }
        public bool EarnedCardThisTurn { get; private set; }
        public int NextTradeBonus { get; private set; } = MatchEconomyRules.InitialTradeBonus;
        public int DeckCount => deck.Count;
        public int DiscardCount => discard.Count;
        public string WinnerId { get; private set; }
        public SimulationEndReason EndReason { get; private set; }
        public int Seed => scenario.Seed;
        public string PendingOccupationSource => occupationSource;
        public string PendingOccupationTarget => occupationTarget;
        public int PendingOccupationMaximum => Phase == SimulationPhase.Occupying ? board[occupationSource].Armies - 1 : 0;

        public SimulationMatch(SimulationScenario scenario)
        {
            this.scenario = scenario ?? throw new ArgumentNullException(nameof(scenario));
            random = new SeededRandom(scenario.Seed);
            players = scenario.Players.Select(p => new SimulationPlayer(p)).ToList();
            playersById = players.ToDictionary(p => p.Id, StringComparer.Ordinal);
            var territories = scenario.Territories.Select(t => new SimulationTerritory(t)).ToList();
            board = territories.ToDictionary(t => t.Id, StringComparer.Ordinal);
            Players = players.AsReadOnly(); Territories = territories.AsReadOnly();
            foreach (var t in territories)
                deck.Add(new SimulationCard("territory:" + t.Id, t.Id, t.Definition.CardType));
            for (int i = 0; i < MatchEconomyRules.WildcardCount; i++)
                deck.Add(new SimulationCard("wildcard:" + i, null, SimulationCardType.Wildcard));
            random.Shuffle(deck);

            if (scenario.Positions.Count > 0)
            {
                foreach (var pos in scenario.Positions)
                { var t = board[pos.TerritoryId]; t.OwnerId = pos.OwnerId; t.Armies = pos.Armies; }
                StartTurn();
                return;
            }

            var shuffled = new List<SimulationTerritory>(territories);
            random.Shuffle(shuffled);
            for (int i = 0; i < shuffled.Count; i++)
            { shuffled[i].OwnerId = players[i % players.Count].Id; shuffled[i].Armies = 1; }
            foreach (var p in players)
                p.InitialArmiesRemaining = Math.Max(0, MatchEconomyRules.StartingArmies(players.Count) - OwnedCount(p.Id));
            random.Shuffle(players);
            NextInitialPlayer();
        }

        // A strategy receives no reference to this match, other hands, missions or RNG.
        public Strategy.StrategyView CreateStrategyView(bool hard)
        {
            var actor = CurrentPlayer ?? throw new InvalidOperationException("No active player.");
            var keys = Strategy.StrategyView.BuildContinentKeys(Territories.Select(t => t.Definition.Continent));
            return new Strategy.StrategyView(actor.Id, hard, EarnedCardThisTurn, actor.Definition.Mission,
                actor.Hand.Select(c => c.Type),
                Territories.Select(t => new Strategy.StrategyTerritory(t.Id, t.OwnerId,
                    keys[t.Definition.Continent], t.Armies, t.Definition.Neighbors)),
                keys, scenario.ContinentBonuses.ToDictionary(b => keys[b.Key], b => b.Value));
        }

        public SimulationTerritory GetTerritory(string id)
            => id != null && board.TryGetValue(id, out var territory) ? territory : throw new ArgumentException("Unknown territory: " + id);

        public int OwnedCount(string playerId) => Territories.Count(t => t.OwnerId == playerId);

        public bool ControlsContinent(string playerId, string continent)
        {
            bool found = false;
            foreach (var t in Territories)
            {
                if (t.Definition.Continent != continent) continue;
                if (t.OwnerId != playerId) return false;
                found = true;
            }
            return found;
        }

        private static void Require(bool valid, string message)
        { if (!valid) throw new InvalidOperationException(message); }

        private void RequirePhase(SimulationPhase expected) => Require(Phase == expected, "Expected phase " + expected + ", got " + Phase);
        private void RequireOwned(SimulationTerritory t) => Require(t.OwnerId == CurrentPlayer.Id, "Territory is not owned by current player.");
        private static bool Adjacent(SimulationTerritory from, SimulationTerritory to) => from.Definition.Neighbors.Contains(to.Id);

        private void NextInitialPlayer()
        {
            currentIndex = TurnOrderRules.FindNext(players.Count, currentIndex, i => players[i].InitialArmiesRemaining > 0);
            if (currentIndex < 0) StartTurn();
            else Phase = SimulationPhase.InitialPlacement;
        }

        public void PlaceInitialArmy(string territoryId)
        {
            RequirePhase(SimulationPhase.InitialPlacement);
            var t = GetTerritory(territoryId); RequireOwned(t);
            Require(CurrentPlayer.InitialArmiesRemaining > 0, "No starting armies remaining.");
            t.Armies++;
            CurrentPlayer.InitialArmiesRemaining--;
            NextInitialPlayer();
        }

        private void StartTurn()
        {
            currentIndex = TurnOrderRules.FindNext(players.Count, currentIndex, i => !players[i].Defeated);
            Require(currentIndex >= 0, "No active player.");
            Phase = SimulationPhase.Allocating;
            TurnsStarted++;
            CurrentPlayer.Turns++;
            EarnedCardThisTurn = false;
            ArmiesToPlace = MatchEconomyRules.TerritoryReinforcements(OwnedCount(CurrentPlayer.Id));
            foreach (var b in scenario.ContinentBonuses)
                if (ControlsContinent(CurrentPlayer.Id, b.Key)) ArmiesToPlace += b.Value;
        }

        public bool CanTrade(IReadOnlyList<string> cardIds)
        {
            if ((Phase != SimulationPhase.Allocating && Phase != SimulationPhase.Placing) || cardIds == null || cardIds.Count != 3)
                return false;
            var selected = cardIds.Select(id => CurrentPlayer.Hand.FirstOrDefault(c => c.Id == id)).ToList();
            return CardSetRules.HasDistinctOwnedCards(CurrentPlayer.Hand, selected)
                && CardSetRules.IsValid(selected.Select(c => c.Type).ToList(), SimulationCardType.Wildcard);
        }

        public void Trade(IReadOnlyList<string> cardIds)
        {
            Require(CanTrade(cardIds), "Invalid card set or phase.");
            var selected = cardIds.Select(id => CurrentPlayer.MutableHand.First(c => c.Id == id)).ToList();
            foreach (var card in selected)
            {
                CurrentPlayer.MutableHand.Remove(card); discard.Add(card);
                if (card.TerritoryId != null && board[card.TerritoryId].OwnerId == CurrentPlayer.Id)
                    board[card.TerritoryId].Armies += MatchEconomyRules.OwnedCardTerritoryBonus;
            }
            ArmiesToPlace += NextTradeBonus;
            NextTradeBonus += MatchEconomyRules.TradeBonusIncrement;
            CurrentPlayer.CardsTraded += selected.Count;
        }

        public void BeginPlacement() { RequirePhase(SimulationPhase.Allocating); Phase = SimulationPhase.Placing; }

        public void PlaceArmies(string territoryId, int count = 1)
        {
            RequirePhase(SimulationPhase.Placing);
            var t = GetTerritory(territoryId); RequireOwned(t);
            Require(count > 0 && count <= ArmiesToPlace, "Invalid reinforcement amount.");
            t.Armies += count; ArmiesToPlace -= count;
        }

        public void BeginAttack()
        {
            RequirePhase(SimulationPhase.Placing);
            Require(ArmiesToPlace == 0, "Place all reinforcements first.");
            Phase = SimulationPhase.Attacking;
        }

        public CombatOutcome Attack(string sourceId, string targetId)
        {
            RequirePhase(SimulationPhase.Attacking);
            var source = GetTerritory(sourceId); var target = GetTerritory(targetId);
            RequireOwned(source);
            Require(target.OwnerId != source.OwnerId && Adjacent(source, target) && source.Armies > 1 && target.Armies > 0,
                "Invalid attack.");
            var defender = playersById[target.OwnerId];
            var outcome = CombatRules.Resolve(Roll(CombatRules.AttackDiceCount(source.Armies, 3)),
                Roll(CombatRules.DefenseDiceCount(target.Armies, 2)));
            source.Armies -= outcome.AttackerLosses; target.Armies -= outcome.DefenderLosses;
            CurrentPlayer.AttackRolls++;
            CurrentPlayer.ArmiesLost += outcome.AttackerLosses;
            defender.ArmiesLost += outcome.DefenderLosses;
            CurrentPlayer.EnemyArmiesDestroyed += outcome.DefenderLosses;
            defender.EnemyArmiesDestroyed += outcome.AttackerLosses;
            if (target.Armies == 0)
            {
                previousOwner = target.OwnerId; occupationSource = sourceId; occupationTarget = targetId;
                target.OwnerId = CurrentPlayer.Id;
                CurrentPlayer.Conquests++;
                EarnedCardThisTurn = true;
                Phase = SimulationPhase.Occupying;
            }
            return outcome;
        }

        private int[] Roll(int count)
        {
            var dice = new int[count];
            for (int i = 0; i < count; i++) dice[i] = random.Next(6) + 1;
            return dice;
        }

        public void Occupy(int armies)
        {
            RequirePhase(SimulationPhase.Occupying);
            var source = board[occupationSource]; var target = board[occupationTarget];
            Require(armies >= 1 && armies < source.Armies, "Leave at least one army at the source.");
            source.Armies -= armies; target.Armies += armies;
            if (OwnedCount(previousOwner) == 0) playersById[previousOwner].Defeated = true;
            occupationSource = occupationTarget = previousOwner = null;
            Phase = SimulationPhase.Attacking;
            CheckVictory();
        }

        public void BeginRegroup() { RequirePhase(SimulationPhase.Attacking); Phase = SimulationPhase.Regrouping; }

        public void Regroup(string sourceId, string targetId, int armies)
        {
            RequirePhase(SimulationPhase.Regrouping);
            var source = GetTerritory(sourceId); var target = GetTerritory(targetId);
            RequireOwned(source); RequireOwned(target);
            Require(source != target && Adjacent(source, target) && armies >= 1 && armies < source.Armies, "Invalid regroup.");
            source.Armies -= armies; target.Armies += armies;
            Phase = SimulationPhase.FinishTurn;
        }

        public void SkipRegroup() { RequirePhase(SimulationPhase.Regrouping); Phase = SimulationPhase.FinishTurn; }

        public void EndTurn()
        {
            RequirePhase(SimulationPhase.FinishTurn);
            if (EarnedCardThisTurn && CurrentPlayer.Hand.Count < MatchEconomyRules.MaxBonusCards)
            {
                if (deck.Count == 0 && discard.Count > 0)
                { deck.AddRange(discard); discard.Clear(); random.Shuffle(deck); }
                if (deck.Count > 0)
                {
                    var card = deck[0]; deck.RemoveAt(0);
                    CurrentPlayer.MutableHand.Add(card); CurrentPlayer.CardsEarned++;
                }
            }
            EarnedCardThisTurn = false;
            if (CheckVictory()) return;
            if (TurnsStarted >= scenario.MaxTurns)
            { Phase = SimulationPhase.Completed; EndReason = SimulationEndReason.TurnLimit; return; }
            StartTurn();
        }

        private bool CheckVictory()
        {
            foreach (var p in players)
                if (!p.Defeated && p.Definition.Mission != null && MissionComplete(p))
                { Complete(p.Id, SimulationEndReason.MissionCompleted); return true; }
            string owner = Territories[0].OwnerId;
            if (Territories.All(t => t.OwnerId == owner))
            { Complete(owner, SimulationEndReason.WorldDomination); return true; }
            return false;
        }

        private bool MissionComplete(SimulationPlayer p)
        {
            var m = p.Definition.Mission;
            switch (m.Kind)
            {
                case SimulationMissionKind.Territories:
                    return Territories.Count(t => t.OwnerId == p.Id && t.Armies >= m.MinimumArmies) >= m.TerritoryCount;
                case SimulationMissionKind.DestroyPlayer:
                    return playersById[m.TargetPlayerId].Defeated;
                case SimulationMissionKind.Continents:
                    return m.Continents.All(c => ControlsContinent(p.Id, c)) &&
                        Territories.Select(t => t.Definition.Continent).Distinct()
                            .Count(c => !m.Continents.Contains(c) && ControlsContinent(p.Id, c)) >= m.AdditionalContinents;
                default: return false;
            }
        }

        private void Complete(string winner, SimulationEndReason reason)
        { WinnerId = winner; EndReason = reason; Phase = SimulationPhase.Completed; }
    }
}
