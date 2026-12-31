using IronConquest.Core;
using NUnit.Framework;

namespace IronConquest.Tests
{
    public class StrategicPolicyTests
    {
        private static ContinentOpportunity Candidate(int key, int owned = 3, int total = 4,
            int enemies = 2, int reachable = 1, int bonus = 2, int mission = 0)
            => new ContinentOpportunity
            {
                Key = key, Owned = owned, Total = total, EnemyArmies = enemies,
                ReachableTargets = reachable, Bonus = bonus, MissionPriority = mission,
                FrontArmies = 5, ExternalBorders = 2
            };

        [Test]
        public void CloseAffordableContinentBeatsDistantStrongOne()
        {
            var easy = Candidate(1);
            var expensive = Candidate(2, owned: 2, total: 7, enemies: 30, bonus: 5);
            Assert.That(StrategicPolicy.ChooseGoal(new[] { expensive, easy }, null, 20), Is.EqualTo(1));
        }

        [Test]
        public void MissionPriorityInfluencesGoal()
        {
            Assert.That(StrategicPolicy.ChooseGoal(new[] { Candidate(1), Candidate(2, mission: 125) }, null, 20), Is.EqualTo(2));
        }

        [Test]
        public void UnreachableOrCompletedGoalCannotBeSelected()
        {
            var unreachable = Candidate(1, reachable: 0, mission: 125);
            var completed = Candidate(2, owned: 4, mission: 125);
            Assert.That(StrategicPolicy.ChooseGoal(new[] { unreachable, completed }, 1, 100), Is.Null);
        }

        [Test]
        public void MinorChangesDoNotAbandonPreviousGoal()
        {
            Assert.That(StrategicPolicy.ChooseGoal(new[] { Candidate(1), Candidate(2, bonus: 3) }, 1, 20), Is.EqualTo(1));
        }

        [Test]
        public void MajorChangesReplacePreviousGoal()
        {
            Assert.That(StrategicPolicy.ChooseGoal(new[] { Candidate(1, enemies: 40), Candidate(2) }, 1, 20), Is.EqualTo(2));
        }

        [Test]
        public void CompletedPreviousGoalIsReplacedImmediately()
        {
            Assert.That(StrategicPolicy.ChooseGoal(new[] { Candidate(1, owned: 4), Candidate(2) }, 1, 100), Is.EqualTo(2));
        }

        [Test]
        public void TieIsDeterministic()
        {
            Assert.That(StrategicPolicy.ChooseGoal(new[] { Candidate(2), Candidate(1) }, null, 20), Is.EqualTo(1));
        }

        [Test]
        public void NoLeaderPressureForNearlyEqualPlayers()
        {
            Assert.That(StrategicPolicy.OpponentPressure(12, 35, 13, 40), Is.Zero);
        }

        [Test]
        public void PublicTerritoryOrArmyLeadCreatesPressure()
        {
            Assert.That(StrategicPolicy.OpponentPressure(12, 35, 16, 30), Is.Positive);
            Assert.That(StrategicPolicy.OpponentPressure(12, 35, 12, 50), Is.Positive);
        }

        [Test]
        public void ContinentBonusAndThreatIncreaseReserve()
        {
            int safe = StrategicPolicy.DesiredGarrison(0, true, 1, true);
            int border = StrategicPolicy.DesiredGarrison(9, false, 1, true);
            int protects = StrategicPolicy.DesiredGarrison(9, true, 1, true);
            Assert.That(safe, Is.EqualTo(1));
            Assert.That(border, Is.GreaterThan(safe));
            Assert.That(protects, Is.GreaterThan(border));
        }

        [Test]
        public void MinimumArmiesMissionIsRespected()
        {
            Assert.That(StrategicPolicy.DesiredGarrison(0, false, 2, false), Is.EqualTo(2));
        }

        [TestCase(2, 1, 1, false)]
        [TestCase(3, 1, 1, true)]
        [TestCase(8, 4, 3, false)]
        [TestCase(9, 4, 3, true)]
        public void AttackRequiresAdvantageAfterReserve(int armies, int defenders, int reserve, bool expected)
        {
            Assert.That(StrategicPolicy.CanAttack(armies, defenders, reserve, false, false), Is.EqualTo(expected));
        }

        [Test]
        public void HardAllowsCalculatedFocusedAttack()
        {
            Assert.That(StrategicPolicy.CanAttack(6, 4, 1, true, true), Is.True);
            Assert.That(StrategicPolicy.CanAttack(6, 4, 1, false, true), Is.False);
        }

        [Test]
        public void EvenValuableObjectiveAndCardCannotOverrideRiskGate()
        {
            Assert.That(StrategicPolicy.AttackScore(3, 8, 1, true, true, 1000, true, 0), Is.EqualTo(int.MinValue));
        }

        [Test]
        public void FailedAttackReducesScore()
        {
            int first = StrategicPolicy.AttackScore(10, 3, 1, true, true, 65, false, 0);
            int retry = StrategicPolicy.AttackScore(10, 3, 1, true, true, 65, false, 40);
            Assert.That(retry, Is.EqualTo(first - 40));
        }

        [Test]
        public void PlacementPrefersUnmetDemandOverOversizedStack()
        {
            Assert.That(StrategicPolicy.PlacementScore(2, 3, 5, 65),
                Is.GreaterThan(StrategicPolicy.PlacementScore(18, 3, 5, 65)));
        }

        [Test]
        public void PlacementCanConcentrateOffensiveForce()
        {
            Assert.That(StrategicPolicy.PlacementScore(4, 2, 8, 100),
                Is.GreaterThan(StrategicPolicy.PlacementScore(4, 2, 2, 0)));
        }

        [TestCase(true, 7)]
        [TestCase(false, 3)]
        public void ConquestRetainsRequiredGarrisons(bool preferTarget, int expected)
        {
            Assert.That(StrategicPolicy.ChooseConquestMove(10, 1, 9, 3, 3, preferTarget), Is.EqualTo(expected));
        }

        [TestCase(true, 7)]
        [TestCase(false, 5)]
        public void InsufficientArmiesGoToPriorityFront(bool preferTarget, int expected)
        {
            Assert.That(StrategicPolicy.ChooseConquestMove(10, 1, 9, 5, 7, preferTarget), Is.EqualTo(expected));
        }

        [Test]
        public void ConquestMoveIsClampedToLegalBounds()
        {
            Assert.That(StrategicPolicy.ChooseConquestMove(5, 2, 4, 1, 10, true), Is.EqualTo(4));
            Assert.That(StrategicPolicy.ChooseConquestMove(5, 2, 4, 10, 1, false), Is.EqualTo(2));
        }

        [Test]
        public void RegroupDoesNotStripRequiredGarrison()
        {
            int score = StrategicPolicy.RegroupScore(4, 4, 0, 1, 6, 4, 65, 1, 0, out int move);
            Assert.That(score, Is.Zero);
            Assert.That(move, Is.Zero);
        }

        [Test]
        public void InteriorTroopsAdvanceTowardFrontAcrossTurns()
        {
            int score = StrategicPolicy.RegroupScore(8, 1, 0, 1, 1, 0, 0, 3, 2, out int move);
            Assert.That(score, Is.Positive);
            Assert.That(move, Is.EqualTo(7));
        }

        [Test]
        public void RegroupFillsThreatenedBorderWithoutMovingAllTroops()
        {
            int score = StrategicPolicy.RegroupScore(10, 3, 0, 1, 4, 0, 0, 0, 0, out int move);
            Assert.That(score, Is.Positive);
            Assert.That(move, Is.EqualTo(3));
        }

        [Test]
        public void RegroupDoesNotDrainOffensiveStackForUnneededMove()
        {
            int score = StrategicPolicy.RegroupScore(8, 2, 6, 3, 2, 3, 65, 0, 0, out int move);
            Assert.That(score, Is.Zero);
            Assert.That(move, Is.Zero);
        }
    }
}
