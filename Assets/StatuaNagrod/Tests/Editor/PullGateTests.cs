using NUnit.Framework;

namespace StatuaNagrod.Tests
{
    // Zabezpieczenie przed podwójnym kliknięciem. Czasy w testach to ułamki dwójkowe (0,5, 0,25),
    // żeby odejmowanie było dokładne i test nie zależał od zaokrągleń.
    public class PullGateTests
    {
        [Test]
        public void DefaultCooldown_IsPositive()
        {
            Assert.Greater(new PullGate().CooldownSeconds, 0.0);
        }

        [Test]
        public void FirstEntry_IsAlwaysAccepted()
        {
            var gate = new PullGate(0.5);
            Assert.IsTrue(gate.TryEnter(10.0));
        }

        [Test]
        public void SecondEntry_InsideCooldown_IsRejected()
        {
            var gate = new PullGate(0.5);
            gate.TryEnter(10.0);
            Assert.IsFalse(gate.TryEnter(10.25));
        }

        [Test]
        public void Entry_AfterCooldown_IsAccepted()
        {
            var gate = new PullGate(0.5);
            gate.TryEnter(10.0);
            Assert.IsTrue(gate.TryEnter(10.5));
        }

        [Test]
        public void RejectedEntry_DoesNotExtendCooldown()
        {
            var gate = new PullGate(0.5);
            gate.TryEnter(10.0);
            Assert.IsFalse(gate.TryEnter(10.25));
            Assert.IsTrue(gate.TryEnter(10.5), "cooldown liczy się od ostatniego przyjętego wejścia");
        }

        [Test]
        public void AcceptedEntry_StartsNewCooldown()
        {
            var gate = new PullGate(0.5);
            gate.TryEnter(10.0);
            gate.TryEnter(10.5);
            Assert.IsFalse(gate.TryEnter(10.75));
        }

        [Test]
        public void Reset_AllowsImmediateEntry()
        {
            var gate = new PullGate(0.5);
            gate.TryEnter(10.0);
            gate.Reset();
            Assert.IsTrue(gate.TryEnter(10.0));
        }

        [Test]
        public void ClockGoingBackwards_IsAccepted()
        {
            var gate = new PullGate(0.5);
            gate.TryEnter(10.0);
            Assert.IsTrue(gate.TryEnter(5.0));
        }

        [Test]
        public void ZeroCooldown_AlwaysAccepts()
        {
            var gate = new PullGate(0);
            Assert.IsTrue(gate.TryEnter(10.0));
            Assert.IsTrue(gate.TryEnter(10.0));
        }

        [Test]
        public void NegativeCooldown_IsTreatedAsZero()
        {
            var gate = new PullGate(-1);
            Assert.AreEqual(0.0, gate.CooldownSeconds);
            Assert.IsTrue(gate.TryEnter(10.0));
            Assert.IsTrue(gate.TryEnter(10.0));
        }
    }
}
