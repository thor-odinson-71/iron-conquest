using IronConquest.Core;
using IronConquest.Core.Simulation;

namespace IronConquest.SimulationLab;

internal sealed class TurnSample
{
    public int Samples, ContinentSamples;
    public long ContinentTotal, LargestStackBasisPoints;
}

// Trusted driver only. Strategies never receive the auditor or live match.
internal sealed class MatchAudit
{
    private readonly string[] continents;
    private readonly int totalCards;
    private long armies, losses, conquests;
    private int remaining;
    private string[] owners;
    private Dictionary<string, SimulationCard[]> hands;
    public Dictionary<string, TurnSample> Samples { get; }
    public long CheckedCommands { get; private set; }

    public MatchAudit(SimulationMatch game)
    {
        continents = game.Territories.Select(t => t.Definition.Continent).Distinct().ToArray();
        totalCards = game.Territories.Count + MatchEconomyRules.WildcardCount;
        Samples = game.Players.ToDictionary(p => p.Id, _ => new TurnSample());
        Capture(game);
        ValidateState(game);
    }

    private void Capture(SimulationMatch game)
    {
        armies = game.Territories.Sum(t => (long)t.Armies);
        losses = game.Players.Sum(p => (long)p.ArmiesLost);
        conquests = game.Players.Sum(p => (long)p.Conquests);
        remaining = game.ArmiesToPlace;
        owners = game.Territories.Select(t => t.OwnerId).ToArray();
        hands = game.Players.ToDictionary(p => p.Id, p => p.Hand.ToArray());
    }
    private static void Require(bool ok, string detail)
    {
        if (!ok) throw new InvalidOperationException("Simulation invariant failed: " + detail);
    }
    private void ValidateState(SimulationMatch game)
    {
        var ids = game.Players.Select(p => p.Id).ToHashSet();
        Require(game.Territories.All(t => ids.Contains(t.OwnerId)), "unknown owner");
        Require(game.Territories.All(t => t.Armies >= 1 ||
            (game.Phase == SimulationPhase.Occupying && t.Id == game.PendingOccupationTarget && t.Armies == 0)), "invalid garrison");
        Require(game.Players.All(p => p.Hand.Count <= MatchEconomyRules.MaxBonusCards), "hand limit");
        var cards = game.Players.SelectMany(p => p.Hand).Select(c => c.Id).ToArray();
        Require(cards.Distinct().Count() == cards.Length, "duplicate card in hands");
        Require(game.DeckCount + game.DiscardCount + cards.Length == totalCards, "card conservation");
        Require(game.Players.Sum(p => (long)p.ArmiesLost) == game.Players.Sum(p => (long)p.EnemyArmiesDestroyed), "casualty accounting");
        Require(game.ArmiesToPlace >= 0, "negative reinforcement budget");
        if (game.Phase != SimulationPhase.Occupying)
            Require(game.Players.All(p => p.Defeated == (game.OwnedCount(p.Id) == 0)), "elimination state");
        if (game.Phase == SimulationPhase.Completed)
            Require(game.EndReason != SimulationEndReason.None &&
                (game.EndReason == SimulationEndReason.TurnLimit ? game.WinnerId == null : ids.Contains(game.WinnerId)), "end state");
    }

    public void After(SimulationMatch game, SimulationPhase before, string actor)
    {
        ValidateState(game);
        long lossDelta = game.Players.Sum(p => (long)p.ArmiesLost) - losses;
        long expectedDelta = 0;
        if (before == SimulationPhase.InitialPlacement || (before == SimulationPhase.Placing && remaining > 0))
            expectedDelta = 1;
        else if (before == SimulationPhase.Attacking)
            expectedDelta = -lossDelta;
        else if (before == SimulationPhase.Allocating)
        {
            var now = game.Players.Single(p => p.Id == actor).Hand.Select(c => c.Id).ToHashSet();
            expectedDelta = hands[actor].Where(c => !now.Contains(c.Id) && c.TerritoryId != null &&
                game.GetTerritory(c.TerritoryId).OwnerId == actor).LongCount() * MatchEconomyRules.OwnedCardTerritoryBonus;
        }
        Require(lossDelta >= 0 && (before == SimulationPhase.Attacking || lossDelta == 0), "unexpected losses");
        Require(game.Territories.Sum(t => (long)t.Armies) - armies == expectedDelta, "army conservation");
        int changed = game.Territories.Where((t, i) => t.OwnerId != owners[i]).Count();
        Require(changed <= 1 && (changed == 0 || before == SimulationPhase.Attacking), "unexpected ownership change");
        Require(game.Players.Sum(p => (long)p.Conquests) - conquests == changed, "conquest accounting");
        if (before == SimulationPhase.FinishTurn || (game.Phase == SimulationPhase.Completed && before == SimulationPhase.Occupying))
        {
            var sample = Samples[actor];
            var held = continents.Count(c => game.ControlsContinent(actor, c));
            var owned = game.Territories.Where(t => t.OwnerId == actor).ToArray();
            long total = owned.Sum(t => (long)t.Armies);
            sample.Samples++;
            if (held > 0) sample.ContinentSamples++;
            sample.ContinentTotal += held;
            sample.LargestStackBasisPoints += total == 0 ? 0 : owned.Max(t => (long)t.Armies) * 10000 / total;
        }
        CheckedCommands++;
        Capture(game);
    }
}
