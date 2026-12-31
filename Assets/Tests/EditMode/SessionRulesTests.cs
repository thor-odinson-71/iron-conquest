using System.Linq;
using IronConquest.Core;
using NUnit.Framework;

namespace IronConquest.Tests
{
    public class SessionRulesTests
    {
        private enum CardType { Infantry, Cavalry, Artillery, Wildcard }

        [Test]
        public void AllSixtyFourThreeCardCombinationsMatchExistingRule()
        {
            var types = (CardType[])System.Enum.GetValues(typeof(CardType));
            foreach (var a in types)
            foreach (var b in types)
            foreach (var c in types)
            {
                var set = new[] { a, b, c };
                var normal = set.Where(x => x != CardType.Wildcard).ToArray();
                bool expected = normal.Length < 3 || normal.Distinct().Count() == 1 || normal.Distinct().Count() == 3;
                Assert.That(CardSetRules.IsValid(set, CardType.Wildcard), Is.EqualTo(expected), $"{a}, {b}, {c}");
            }
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(4)]
        public void WrongCardCountCannotTrade(int count)
        {
            Assert.That(CardSetRules.IsValid(new CardType[count], CardType.Wildcard), Is.False);
        }

        [Test]
        public void NullSetCannotTrade()
        {
            Assert.That(CardSetRules.IsValid<CardType>(null, CardType.Wildcard), Is.False);
        }

        [Test]
        public void ThreeOwnedDistinctInstancesCanTrade()
        {
            var a = new object(); var b = new object(); var c = new object();
            Assert.That(CardSetRules.HasDistinctOwnedCards(new[] { a, b, c }, new[] { a, b, c }), Is.True);
        }

        [Test]
        public void SameCardCannotBeTradedSeveralTimes()
        {
            var a = new object(); var b = new object(); var c = new object();
            Assert.That(CardSetRules.HasDistinctOwnedCards(new[] { a, b, c }, new[] { a, a, b }), Is.False);
        }

        [Test]
        public void UnownedCardCannotTrade()
        {
            var a = new object(); var b = new object(); var c = new object();
            Assert.That(CardSetRules.HasDistinctOwnedCards(new[] { a, b, c }, new[] { a, b, new object() }), Is.False);
        }

        [Test]
        public void NullCardCannotTrade()
        {
            var a = new object(); var b = new object();
            Assert.That(CardSetRules.HasDistinctOwnedCards(new[] { a, b, null }, new[] { a, b, null }), Is.False);
        }

        [TestCase(4, -1, 0)]
        [TestCase(4, 0, 1)]
        [TestCase(4, 3, 0)]
        [TestCase(0, -1, -1)]
        public void RoundRobinOrder(int count, int current, int expected)
        {
            Assert.That(TurnOrderRules.FindNext(count, current, _ => true), Is.EqualTo(expected));
        }

        [Test]
        public void DefeatedOrIneligiblePlayersAreSkipped()
        {
            Assert.That(TurnOrderRules.FindNext(4, 0, i => i == 3), Is.EqualTo(3));
        }

        [Test]
        public void OrderWrapsAndMaySelectOnlyEligiblePlayer()
        {
            Assert.That(TurnOrderRules.FindNext(4, 2, i => i == 2), Is.EqualTo(2));
        }

        [Test]
        public void NoEligiblePlayerTerminatesWithoutLoop()
        {
            Assert.That(TurnOrderRules.FindNext(6, 2, _ => false), Is.EqualTo(-1));
        }

        [Test]
        public void SynchronouslyCompletedRoundCanStartNextRound()
        {
            var gate = new RoundCompletionGate();
            Assert.That(gate.TryEnter(), Is.True);
            gate.Exit();
            Assert.That(gate.TryEnter(), Is.True);
            gate.Exit();
        }

        [Test]
        public void ConcurrentEndRoundIsBlockedUntilCompletion()
        {
            var gate = new RoundCompletionGate();
            Assert.That(gate.TryEnter(), Is.True);
            Assert.That(gate.TryEnter(), Is.False);
            gate.Exit();
            Assert.That(gate.TryEnter(), Is.True);
        }
    }
}
