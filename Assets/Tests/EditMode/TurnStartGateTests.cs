using IronConquest.Core;
using NUnit.Framework;

namespace IronConquest.Tests
{
    public class TurnStartGateTests
    {
        [Test]
        public void ConfirmationWithoutTurnIsRejected()
        {
            var gate = new TurnStartGate();
            Assert.That(gate.IsPending, Is.False);
            Assert.That(gate.TryConfirm(0), Is.False);
        }

        [Test]
        public void TurnConfirmationIsConsumedExactlyOnce()
        {
            var gate = new TurnStartGate();
            long ticket = gate.Begin();
            Assert.That(gate.IsPending, Is.True);
            Assert.That(gate.TryConfirm(ticket), Is.True);
            Assert.That(gate.IsPending, Is.False);
            Assert.That(gate.TryConfirm(ticket), Is.False);
        }

        [Test]
        public void OldConfirmationCannotStartNextTurn()
        {
            var gate = new TurnStartGate();
            long first = gate.Begin();
            Assert.That(gate.TryConfirm(first), Is.True);
            long next = gate.Begin();
            Assert.That(gate.TryConfirm(first), Is.False);
            Assert.That(gate.IsPending, Is.True);
            Assert.That(gate.TryConfirm(next), Is.True);
        }

        [Test]
        public void CancelledTurnCannotBeConfirmed()
        {
            var gate = new TurnStartGate();
            long ticket = gate.Begin();
            gate.Cancel();
            Assert.That(gate.IsPending, Is.False);
            Assert.That(gate.TryConfirm(ticket), Is.False);
        }

        [Test]
        public void StartingNewTurnInvalidatesUnconfirmedPreviousTurn()
        {
            var gate = new TurnStartGate();
            long first = gate.Begin();
            long next = gate.Begin();
            Assert.That(gate.TryConfirm(first), Is.False);
            Assert.That(gate.IsPending, Is.True);
            Assert.That(gate.TryConfirm(next), Is.True);
        }
    }
}
