using UnityEngine;
using System.Collections.Generic;
using IronConquest.Core;

// Coordinates AI phases. Decisions are delegated to independent planners.
public class AIPlayerController
{
    private GameManager gameManager;
    private AICombatPlanner combatPlanner;
    private AIArmyPlanner armyPlanner;
    private AIStrategicPlanner strategy;
    private readonly AttackMemory attackMemory = new();

    public bool IsAIActionPending { get; set; }

    public void Initialize(GameManager gameManager, Map map)
    {
        this.gameManager = gameManager;
        var evaluation = new AIPositionEvaluator(map);
        strategy = new AIStrategicPlanner(gameManager, map);
        combatPlanner = new AICombatPlanner(gameManager, map, evaluation, attackMemory, strategy);
        armyPlanner = new AIArmyPlanner(map, evaluation, strategy);
    }

    public void ResetTurnMemory() { attackMemory.Clear(); strategy?.ResetTurn(); }

    public void RecordAttackRoll(Player player, AttackRollResult result)
    {
        if (player == null || result == null || result.source == null || result.target == null)
            return;
        attackMemory.RecordRoll(player.id, result.source.id, result.target.id,
            result.sourceLosses, result.targetLosses);
        strategy?.RecordAttack(player, result);
    }

    public int DecideArmyMove(TerritoryData source, TerritoryData target, int min, int max)
        => armyPlanner.DecideArmyMove(source, target, min, max);

    public void HandleAIPhase(Player player, GameState state)
    {
        if (player == null || player.controlType != PlayerControlType.AI)
            return;

        if (state.HasFlag(GameState.InitialPlacement))
        {
            strategy.ResetGoals();
            HandleInitialPlacement(player);
        }
        else if (state.HasFlag(GameState.AllocatingArmies))
            HandleAllocating(player);

        else if (state.HasFlag(GameState.PlacingArmies))
            HandlePlacing(player);

        else if (state.HasFlag(GameState.Attacking))
            HandleAttacking(player);

        else if (state.HasFlag(GameState.Regrouping))
            HandleRegrouping(player);

        else if (state.HasFlag(GameState.FinishRound))
            HandleFinishRound(player);
    }

    private void HandleInitialPlacement(Player player)
    {
        TerritoryData bestTerritory = armyPlanner.FindBestInitialPlacementTerritory(player);

        if (bestTerritory == null)
        {
            Debug.LogWarning($"KI {player.displayName}: Kein gültiges Territorium für Startplatzierung gefunden.");
            return;
        }

        gameManager.TryPlaceInitialArmyForAI(bestTerritory);
    }

    private void HandleAllocating(Player player)
    {
        Debug.Log($"AI Allocating: {player.displayName}, Karten: {player.bonusCards.Count}");

        List<BonusCard> set = player.aiDifficulty == AIDifficulty.Easy
            ? FindValidCardSet(player) : strategy.FindTrade(player);

        if (set == null)
        {
            Debug.Log("AI hat kein gültiges Kartenset.");
        }
        else
        {
            Debug.Log($"AI gültiges Set gefunden: {set[0].type}, {set[1].type}, {set[2].type}");
        }

        if (set != null && player.bonusCards.Count >= 5)
        {
            gameManager.TryTradeCardsForCurrentPlayer(set);
        }
        else if (set != null && player.aiDifficulty != AIDifficulty.Easy)
        {
            gameManager.TryTradeCardsForCurrentPlayer(set);
        }

        gameManager.SetGameState(GameState.PlacingArmies);
    }

    private void HandlePlacing(Player player)
    {
        TerritoryData best = armyPlanner.FindBestArmyPlacementTerritory(player);

        if (best == null)
        {
            gameManager.SetGameState(GameState.Attacking);
            return;
        }

        bool placed = gameManager.TryPlaceArmyOnTerritory(best);

        if (!placed)
        {
            gameManager.SetGameState(GameState.Attacking);
            return;
        }

        if (gameManager.ArmiesToPlace > 0)
        {
            gameManager.SetAIActionPending();
        }
    }

    private void HandleAttacking(Player player)
    {
        AttackOption bestAttack = combatPlanner.FindBestAttack(player, player.aiDifficulty);

        if (bestAttack == null || (player.aiDifficulty == AIDifficulty.Easy &&
            bestAttack.score < combatPlanner.GetAttackThreshold(player.aiDifficulty)))
        {
            gameManager.FinishAttackPhaseForAI();
            return;
        }

        if (!gameManager.ExecuteAttack(bestAttack.source, bestAttack.target))
            gameManager.FinishAttackPhaseForAI();
    }

    private void HandleRegrouping(Player player)
    {
        RegroupOption best = armyPlanner.FindBestRegroup(player);

        if (best == null || best.moveArmies <= 0)
        {
            gameManager.SetGameState(GameState.FinishRound);
            return;
        }

        if (!gameManager.ExecuteRegroup(best.source, best.target, best.moveArmies))
            gameManager.SetGameState(GameState.FinishRound);
    }

    private void HandleFinishRound(Player player)
    {
        gameManager.EndRoundForAI();
    }

    private List<BonusCard> FindValidCardSet(Player player)
    {
        if (player == null || player.bonusCards == null || player.bonusCards.Count < 3)
            return null;

        List<BonusCard> cards = player.bonusCards;

        for (int a = 0; a < cards.Count - 2; a++)
        {
            for (int b = a + 1; b < cards.Count - 1; b++)
            {
                for (int c = b + 1; c < cards.Count; c++)
                {
                    List<BonusCard> candidate = new()
                {
                    cards[a],
                    cards[b],
                    cards[c]
                };

                    if (gameManager.IsValidCardSetPublic(candidate))
                        return candidate;
                }
            }
        }

        return null;
    }
}
