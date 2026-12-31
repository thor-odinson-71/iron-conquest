using NUnit.Framework;
using IronConquest.Core;

namespace IronConquest.Tests
{
    public class CoreRegressionTests
    {
        [TestCase(20, 1, 20, 20)]
        [TestCase(10, 1, 20, 10)]
        [TestCase(1, 1, 20, 1)]
        [TestCase(99, 1, 20, 20)]
        [TestCase(-2, 1, 20, 1)]
        [TestCase(4, 1, 1, 1)]
        [TestCase(3, -1, 5, 3)]
        [TestCase(3, 5, 2, 5)]
        public void ArmyMoveRespectsRequestedValueAndBounds(int requested, int min, int max, int expected)
        {
            Assert.That(ArmyMoveRules.ClampRequested(requested, min, max), Is.EqualTo(expected));
        }

        [TestCase(1, 3, 0)]
        [TestCase(2, 3, 1)]
        [TestCase(3, 3, 2)]
        [TestCase(10, 3, 3)]
        [TestCase(10, 2, 2)]
        public void AttackDiceLeaveOneArmy(int armies, int maxDice, int expected)
        {
            Assert.That(CombatRules.AttackDiceCount(armies, maxDice), Is.EqualTo(expected));
        }

        [TestCase(0, 2, 0)]
        [TestCase(1, 2, 1)]
        [TestCase(10, 2, 2)]
        public void DefenseDiceAreLimitedByArmiesAndConfiguration(int armies, int maxDice, int expected)
        {
            Assert.That(CombatRules.DefenseDiceCount(armies, maxDice), Is.EqualTo(expected));
        }

        [Test]
        public void RollsAreSortedAndInputsRemainUnchanged()
        {
            var attack = new[] { 1, 6, 4 };
            var defense = new[] { 3, 5 };
            var result = CombatRules.Resolve(attack, defense);
            Assert.That(result.AttackDice, Is.EqualTo(new[] { 6, 4, 1 }));
            Assert.That(result.DefenseDice, Is.EqualTo(new[] { 5, 3 }));
            Assert.That(result.AttackerLosses, Is.Zero);
            Assert.That(result.DefenderLosses, Is.EqualTo(2));
            Assert.That(attack, Is.EqualTo(new[] { 1, 6, 4 }));
            Assert.That(defense, Is.EqualTo(new[] { 3, 5 }));
        }

        [Test]
        public void EqualDiceFavorDefender()
        {
            var result = CombatRules.Resolve(new[] { 6, 2 }, new[] { 6, 2 });
            Assert.That(result.AttackerLosses, Is.EqualTo(2));
            Assert.That(result.DefenderLosses, Is.Zero);
        }

        [Test]
        public void MixedRollHasLossesOnBothSides()
        {
            var result = CombatRules.Resolve(new[] { 6, 1, 2 }, new[] { 5, 3 });
            Assert.That(result.AttackerLosses, Is.EqualTo(1));
            Assert.That(result.DefenderLosses, Is.EqualTo(1));
        }

        [Test]
        public void OneDefendingArmyCanLoseOnlyOnce()
        {
            var result = CombatRules.Resolve(new[] { 6, 5, 4 }, new[] { 1 });
            Assert.That(result.AttackerLosses, Is.Zero);
            Assert.That(result.DefenderLosses, Is.EqualTo(1));
        }

        [Test]
        public void FailedRollsAccumulateOnlyForMatchingPlayerAndDirection()
        {
            var memory = new AttackMemory();
            memory.RecordRoll("ai1", "a", "b", 2, 0);
            memory.RecordRoll("ai1", "a", "b", 1, 0);
            Assert.That(memory.GetPenalty("ai1", "a", "b"), Is.EqualTo(80));
            Assert.That(memory.GetPenalty("ai2", "a", "b"), Is.Zero);
            Assert.That(memory.GetPenalty("ai1", "b", "a"), Is.Zero);
        }

        [TestCase(0, 2)]
        [TestCase(1, 1)]
        public void DefenderLossesClearPriorPenalty(int attackerLosses, int defenderLosses)
        {
            var memory = new AttackMemory();
            memory.RecordRoll("ai1", "a", "b", 2, 0);
            memory.RecordRoll("ai1", "a", "b", attackerLosses, defenderLosses);
            Assert.That(memory.GetPenalty("ai1", "a", "b"), Is.Zero);
        }

        [Test]
        public void TurnResetClearsAllPriorFailures()
        {
            var memory = new AttackMemory();
            memory.RecordRoll("ai1", "a", "b", 1, 0);
            memory.RecordRoll("ai2", "a", "c", 1, 0);
            memory.Clear();
            Assert.That(memory.GetPenalty("ai1", "a", "b"), Is.Zero);
            Assert.That(memory.GetPenalty("ai2", "a", "c"), Is.Zero);
        }

        [Test]
        public void NeutralRollDoesNotInventFailure()
        {
            var memory = new AttackMemory();
            memory.RecordRoll("ai1", "a", "b", 0, 0);
            Assert.That(memory.GetPenalty("ai1", "a", "b"), Is.Zero);
        }

        [Test]
        public void InvalidIdentityIsNotRecorded()
        {
            var memory = new AttackMemory();
            memory.RecordRoll(null, "a", "b", 1, 0);
            Assert.That(memory.GetPenalty(null, "a", "b"), Is.Zero);
        }
    }
}
