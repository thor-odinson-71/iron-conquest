using IronConquest.Core;
using NUnit.Framework;

namespace IronConquest.Tests
{
    public class OffensiveTempoTests
    {
        [TestCase(1, 1, 0.416667)]
        [TestCase(2, 1, 0.754244)]
        [TestCase(3, 1, 0.916375)]
        [TestCase(3, 2, 0.656002)]
        public void StandardDiceOddsMatchKnownPositions(int attackers, int defenders, double expected)
        {
            Assert.That(CombatOdds.ConquestChance(attackers, defenders), Is.EqualTo(expected).Within(0.001));
        }

        [Test]
        public void OddsBoundariesAreSafe()
        {
            Assert.That(CombatOdds.ConquestChance(0, 1), Is.Zero);
            Assert.That(CombatOdds.ConquestChance(1, 0), Is.EqualTo(1));
            Assert.That(CombatOdds.ConquestChance(200, 150), Is.InRange(0.0, 1.0));
            Assert.That(CombatOdds.ConquestChance(200, 1), Is.GreaterThan(0.99));
        }

        [Test]
        public void AddingArmiesImprovesChance()
        {
            for (int d = 1; d <= 12; d++)
            for (int a = 1; a < 12; a++)
                Assert.That(CombatOdds.ConquestChance(a + 1, d),
                    Is.GreaterThanOrEqualTo(CombatOdds.ConquestChance(a, d)));
        }

        [Test]
        public void OrdinaryBorderCanReleaseTroopsForCard()
        {
            int reserve = StrategicPolicy.OperationalReserve(8, 1, false, true);
            Assert.That(reserve, Is.EqualTo(1));
            Assert.That(StrategicPolicy.CanAttack(4, 1, reserve, false, true, true), Is.True);
        }

        [Test]
        public void ContinentBonusRetainsCoverAndMissionMinimum()
        {
            Assert.That(StrategicPolicy.OperationalReserve(8, 1, true, true), Is.EqualTo(4));
            Assert.That(StrategicPolicy.OperationalReserve(8, 1, true, false), Is.EqualTo(6));
            Assert.That(StrategicPolicy.OperationalReserve(2, 2, false, true), Is.EqualTo(2));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void FirstCardUnlocksReasonableThreeAgainstTwo(bool hard)
        {
            Assert.That(StrategicPolicy.CanAttack(4, 2, 1, false, hard, true), Is.True);
            Assert.That(StrategicPolicy.CanAttack(4, 2, 1, false, hard, false), Is.False);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void CardIsNotAnExcuseForDesperateAttack(bool hard)
        {
            Assert.That(StrategicPolicy.CanAttack(2, 1, 1, true, hard, true), Is.False);
            Assert.That(StrategicPolicy.CanAttack(3, 8, 1, true, hard, true), Is.False);
        }

        [Test]
        public void CardPreparationStopsWhenReliableAttackExists()
        {
            Assert.That(StrategicPolicy.CardPreparationNeeded(2, 1, 1), Is.EqualTo(2));
            Assert.That(StrategicPolicy.CardPreparationNeeded(3, 1, 1), Is.EqualTo(1));
            Assert.That(StrategicPolicy.CardPreparationNeeded(4, 1, 1), Is.Zero);
        }

        [Test]
        public void CheapNearReadyOpportunityBeatsExpensiveStrategicTarget()
        {
            int easy = StrategicPolicy.CardPreparationRank(1, 1, 0);
            int distant = StrategicPolicy.CardPreparationRank(5, 4, 400);
            Assert.That(easy, Is.GreaterThan(distant));
        }

        [Test]
        public void UnaffordableCardPreparationDoesNotBecomeAForcedPlacement()
        {
            int needed = StrategicPolicy.CardPreparationNeeded(2, 30, 1);
            Assert.That(needed, Is.EqualTo(int.MaxValue));
            Assert.That(StrategicPolicy.CardPreparationRank(needed, 30, 1000), Is.EqualTo(int.MinValue));
        }

        [Test]
        public void CheapCardAttackBeatsRiskyStrategicAttack()
        {
            int cheap = StrategicPolicy.AttackScore(4, 1, 1, false, true, 0, true, 0);
            int costly = StrategicPolicy.AttackScore(6, 4, 1, true, true, 250, true, 0);
            Assert.That(cheap, Is.GreaterThan(costly));
        }

        [Test]
        public void AfterCardStrategicProgressBeatsEasySideConquest()
        {
            int cheap = StrategicPolicy.AttackScore(4, 1, 1, false, true, 0, false, 0);
            int objective = StrategicPolicy.AttackScore(6, 4, 1, true, true, 150, false, 0);
            Assert.That(objective, Is.GreaterThan(cheap));
        }

        [Test]
        public void FailurePenaltyRemainsActiveDuringCardHunt()
        {
            int first = StrategicPolicy.AttackScore(4, 1, 1, false, true, 0, true, 0);
            int retry = StrategicPolicy.AttackScore(4, 1, 1, false, true, 0, true, 40);
            Assert.That(retry, Is.EqualTo(first - 40));
        }
    }
}
