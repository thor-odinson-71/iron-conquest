using UnityEngine;
using System.Collections.Generic;
using IronConquest.Core;

// Owns the current game's bonus deck, discard pile and exchange progression.
internal sealed class BonusCardService
{
    private List<BonusCard> bonusDeck = new();
    private List<BonusCard> bonusDiscardPile = new();
    private int nextCardSetBonus = MatchEconomyRules.InitialTradeBonus;

    public void StartNewGame(Map map)
    {
        bonusDeck.Clear();
        bonusDiscardPile.Clear();
        nextCardSetBonus = MatchEconomyRules.InitialTradeBonus;

        foreach (TerritoryData territory in map.GetAllTerritories())
        {
            bonusDeck.Add(new BonusCard
            {
                territoryId = territory.id,
                territoryName = territory.displayName,
                type = territory.cardTypeEnum
            });
        }
        for (int i = 1; i <= MatchEconomyRules.WildcardCount; i++)
            bonusDeck.Add(new BonusCard
            {
                territoryId = $"joker_{i}",
                territoryName = "Wildcard",
                type = BonusCardType.Wildcard
            });
        GameHelper.ShuffleDeck(bonusDeck);
    }

    public BonusCard GiveBonusCard(Player player)
    {
        if (player == null)
            return null;

        if (player.bonusCards.Count >= MatchEconomyRules.MaxBonusCards)
        {
            Debug.Log($"{player.displayName} hat bereits {MatchEconomyRules.MaxBonusCards} Karten und erhält keine weitere.");
            return null;
        }
        BonusCard card = DrawBonusCard();
        if (card == null)
            return null;
        player.bonusCards.Add(card);

        Debug.Log($"{player.displayName} erhält Bonuskarte: {card.type} / {card.territoryId}");
        return card;
    }

    private BonusCard DrawBonusCard()
    {
        if (bonusDeck.Count == 0)
        {
            bonusDeck.AddRange(bonusDiscardPile);
            bonusDiscardPile.Clear();
            GameHelper.ShuffleDeck(bonusDeck);
        }

        if (bonusDeck.Count == 0)
            return null;

        BonusCard card = bonusDeck[0];
        bonusDeck.RemoveAt(0);
        return card;
    }

    public bool IsValidCardSet(List<BonusCard> cards)
    {
        if (cards == null || cards.Count != 3)
            return false;
        var types = new List<BonusCardType>(3);
        foreach (BonusCard card in cards)
        {
            if (card == null || !System.Enum.IsDefined(typeof(BonusCardType), card.type))
                return false;
            types.Add(card.type);
        }
        return CardSetRules.IsValid(types, BonusCardType.Wildcard);
    }

    public bool CanTrade(Player player, List<BonusCard> cards)
        => player != null && IsValidCardSet(cards) && CardSetRules.HasDistinctOwnedCards(player.bonusCards, cards);

    public bool TryTrade(Player player, List<BonusCard> cards, Map map, out int reinforcementBonus,
        out List<TerritoryData> reinforcedTerritories)
    {
        reinforcementBonus = 0;
        reinforcedTerritories = new List<TerritoryData>();
        if (map == null || !CanTrade(player, cards))
            return false;

        foreach (BonusCard card in cards)
        {
            player.bonusCards.Remove(card);
            bonusDiscardPile.Add(card);
            if (card.type == BonusCardType.Wildcard)
                continue;
            TerritoryData territory = map.GetTerritoryById(card.territoryId);
            if (territory == null || territory.owner == null || territory.owner.id != player.id)
                continue;
            territory.armyCount += MatchEconomyRules.OwnedCardTerritoryBonus;
            reinforcedTerritories.Add(territory);
        }
        reinforcementBonus = nextCardSetBonus;
        nextCardSetBonus += MatchEconomyRules.TradeBonusIncrement;
        return true;
    }

    public void Capture(SaveGameData data)
    {
        data.nextCardSetBonus = nextCardSetBonus;
        data.bonusDeck = new List<BonusCard>(bonusDeck);
        data.bonusDiscardPile = new List<BonusCard>(bonusDiscardPile);
    }

    public void Restore(SaveGameData data)
    {
        nextCardSetBonus = data.nextCardSetBonus;
        bonusDeck = new List<BonusCard>(data.bonusDeck);
        bonusDiscardPile = new List<BonusCard>(data.bonusDiscardPile);
    }
}
