public class AttackRollResult
{
    public TerritoryData source;
    public TerritoryData target;
    public int[] attackDice;
    public int[] defenseDice;
    public int sourceLosses;
    public int targetLosses;
    public bool territoryWillBeConquered;
    public bool attackerCanNoLongerAttack;
}