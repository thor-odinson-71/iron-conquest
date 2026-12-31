using IronConquest.Core;
using NUnit.Framework;

namespace IronConquest.Tests
{
    public class MenuRequestGateTests
    {
        [Test]
        public void RequestAtSafeBoundaryIsConsumedExactlyOnce()
        {
            var gate = new MenuRequestGate();
            gate.Request();
            Assert.That(gate.TryConsume(true, true), Is.True);
            Assert.That(gate.TryConsume(true, true), Is.False);
        }

        [Test]
        public void PendingRollAndMandatoryMoveDoNotConsumeRequest()
        {
            var gate = new MenuRequestGate();
            gate.Request();
            Assert.That(gate.TryConsume(true, false), Is.False);
            gate.Request();
            Assert.That(gate.TryConsume(true, false), Is.False);
            Assert.That(gate.IsRequested, Is.True);
            Assert.That(gate.TryConsume(true, true), Is.True);
        }

        [Test]
        public void EndingGameCancelsQueuedRequest()
        {
            var gate = new MenuRequestGate();
            gate.Request();
            Assert.That(gate.TryConsume(false, true), Is.False);
            Assert.That(gate.IsRequested, Is.False);
            Assert.That(gate.TryConsume(true, true), Is.False);
        }

        [Test]
        public void NewOrLoadedGameCancelsOldRequest()
        {
            var gate = new MenuRequestGate();
            gate.Request();
            gate.Cancel();
            Assert.That(gate.TryConsume(true, true), Is.False);
        }

        [Test]
        public void RoundCompletionGateExposesBusyState()
        {
            var round = new RoundCompletionGate();
            Assert.That(round.IsActive, Is.False);
            Assert.That(round.TryEnter(), Is.True);
            Assert.That(round.IsActive, Is.True);
            round.Exit();
            Assert.That(round.IsActive, Is.False);
        }
    }
}
