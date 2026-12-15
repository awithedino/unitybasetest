using Escape.Core;
using NUnit.Framework;

namespace Escape.Tests
{
    public class JumpTimingAndTrapTests
    {
        [Test]
        public void CoyoteTime_AllowsJumpBrieflyAfterLeavingGround()
        {
            JumpTimingState jump = new JumpTimingState(0.1f, 0.1f);

            Assert.IsFalse(jump.Update(0.016f, isGrounded: true, jumpPressed: false));
            Assert.IsFalse(jump.Update(0.05f, isGrounded: false, jumpPressed: false));
            Assert.IsTrue(jump.Update(0.02f, isGrounded: false, jumpPressed: true));
            Assert.IsFalse(jump.Update(0.01f, isGrounded: false, jumpPressed: true));
        }

        [Test]
        public void JumpBuffer_FiresJumpWhenLandingWithinBufferWindow()
        {
            JumpTimingState jump = new JumpTimingState(0.1f, 0.1f);

            Assert.IsFalse(jump.Update(0.2f, isGrounded: false, jumpPressed: false));
            Assert.IsFalse(jump.Update(0.02f, isGrounded: false, jumpPressed: true));
            Assert.IsTrue(jump.Update(0.04f, isGrounded: true, jumpPressed: false));
        }

        [Test]
        public void TrapCycle_TransitionsRetractedWarningExtendedDeterministically()
        {
            TrapCycleState trap = new TrapCycleState(cyclePeriod: 3.0f, warningDuration: 0.6f, activeDuration: 1.0f);

            Assert.AreEqual(TrapPhase.Retracted, trap.Phase);
            Assert.IsFalse(trap.IsLethal);

            trap.Tick(1.5f);
            Assert.AreEqual(TrapPhase.Warning, trap.Phase);
            Assert.IsFalse(trap.IsLethal);

            trap.Tick(0.6f);
            Assert.AreEqual(TrapPhase.Extended, trap.Phase);
            Assert.IsTrue(trap.IsLethal);

            trap.Tick(1.0f);
            Assert.AreEqual(TrapPhase.Retracted, trap.Phase);
            Assert.IsFalse(trap.IsLethal);
        }

        [Test]
        public void SafeAreaMath_NormalizesNotchedScreenBounds()
        {
            float minX;
            float minY;
            float maxX;
            float maxY;

            SafeAreaMath.ComputeAnchors(40f, 60f, 1840f, 960f, 1920f, 1080f, out minX, out minY, out maxX, out maxY);

            Assert.AreEqual(40f / 1920f, minX, 0.0001f);
            Assert.AreEqual(60f / 1080f, minY, 0.0001f);
            Assert.AreEqual(1880f / 1920f, maxX, 0.0001f);
            Assert.AreEqual(1020f / 1080f, maxY, 0.0001f);
        }
    }
}
