using System;

namespace IronConquest.Core
{
    // Pure dice comparison. The caller supplies the rolls; no Unity or scene state.
    public static class CombatRules
    {
        public static int AttackDiceCount(int armies, int maxDice)
            => Math.Max(0, Math.Min(maxDice, armies - 1));

        public static int DefenseDiceCount(int armies, int maxDice)
            => Math.Max(0, Math.Min(maxDice, armies));

        public static CombatOutcome Resolve(int[] attackDice, int[] defenseDice)
        {
            if (attackDice == null) throw new ArgumentNullException(nameof(attackDice));
            if (defenseDice == null) throw new ArgumentNullException(nameof(defenseDice));
            int[] attack = SortedDice(attackDice);
            int[] defense = SortedDice(defenseDice);
            int attackerLosses = 0;
            int defenderLosses = 0;
            for (int i = 0; i < Math.Min(attack.Length, defense.Length); i++)
            {
                if (attack[i] > defense[i])
                    defenderLosses++;
                else
                    attackerLosses++;
            }
            return new CombatOutcome(attack, defense, attackerLosses, defenderLosses);
        }

        private static int[] SortedDice(int[] dice)
        {
            int[] copy = (int[])dice.Clone();
            Array.Sort(copy);
            Array.Reverse(copy);
            return copy;
        }
    }

    public sealed class CombatOutcome
    {
        public int[] AttackDice { get; }
        public int[] DefenseDice { get; }
        public int AttackerLosses { get; }
        public int DefenderLosses { get; }

        public CombatOutcome(int[] attackDice, int[] defenseDice, int attackerLosses, int defenderLosses)
        {
            AttackDice = attackDice;
            DefenseDice = defenseDice;
            AttackerLosses = attackerLosses;
            DefenderLosses = defenderLosses;
        }
    }
}
