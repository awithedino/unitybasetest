using System.Collections.Generic;
using Escape.Core;
using NUnit.Framework;

namespace Escape.Tests
{
    public class EscapeRunStateTests
    {
        [Test]
        public void FullRouteReplay_AdvancesObjectivesAndReachesEscapedDeterministically()
        {
            EscapeRunState runA = ReplayFullRoute();
            EscapeRunState runB = ReplayFullRoute();

            Assert.AreEqual(RunPhase.Escaped, runA.Phase);
            Assert.AreEqual(EscapeObjective.Escaped, runA.CurrentObjective);
            Assert.IsTrue(runA.StepsExtended);
            Assert.IsTrue(runA.IsDoorOpen("vent1_in"));
            Assert.IsTrue(runA.IsDoorOpen("vent1_out"));
            Assert.IsTrue(runA.IsDoorOpen("vent2_in"));
            Assert.IsTrue(runA.IsDoorOpen("vent2_out"));
            Assert.AreEqual(runA.ElapsedSeconds, runB.ElapsedSeconds, 0.0001f);
            Assert.AreEqual(runA.Phase, runB.Phase);
        }

        [Test]
        public void Death_StopsInputAndPreventsSubsequentDoorsButtonOrExit()
        {
            EscapeRunState state = new EscapeRunState();
            List<EscapeEvent> events = new List<EscapeEvent>();

            state.Tick(2.5f);
            Assert.IsTrue(state.Kill(DeathCause.Trap));
            Assert.AreEqual(RunPhase.Dead, state.Phase);
            Assert.AreEqual(1, state.DeathCount);

            Assert.IsFalse(state.TryOpenDoor("vent1_in"));
            Assert.IsFalse(state.TryPressStepsButton());
            Assert.IsFalse(state.ReachExit());
            state.Tick(5f);
            Assert.AreEqual(2.5f, state.ElapsedSeconds, 0.0001f);

            state.DrainEvents(events);
            Assert.AreEqual(EscapeEventType.PlayerDied, events[events.Count - 1].Type);
            Assert.AreEqual(DeathCause.Trap, events[events.Count - 1].DeathCause);
        }

        [Test]
        public void Reset_ClosesDoorsRetractsStepsAndResetsObjective()
        {
            EscapeRunState state = ReplayFullRoute();
            state.Reset(keepDeathCount: true);

            Assert.AreEqual(RunPhase.Playing, state.Phase);
            Assert.AreEqual(EscapeObjective.ClimbToRoom1Vent, state.CurrentObjective);
            Assert.IsFalse(state.StepsExtended);
            Assert.IsFalse(state.IsDoorOpen("vent1_in"));
            Assert.AreEqual(0f, state.ElapsedSeconds, 0.0001f);
        }

        private static EscapeRunState ReplayFullRoute()
        {
            EscapeRunState state = new EscapeRunState();
            List<EscapeEvent> buffer = new List<EscapeEvent>();

            state.Tick(3.0f);
            Assert.IsTrue(state.TryOpenDoor("vent1_in"));
            Assert.IsFalse(state.TryOpenDoor("vent1_in"));
            state.Tick(1.5f);
            Assert.IsTrue(state.TryOpenDoor("vent1_out"));

            state.NotifyEnteredRoom2();
            Assert.AreEqual(EscapeObjective.ActivateRoom2Steps, state.CurrentObjective);

            Assert.IsTrue(state.TryPressStepsButton());
            Assert.AreEqual(EscapeObjective.CrossRoom2ToExit, state.CurrentObjective);
            Assert.IsFalse(state.TryPressStepsButton());

            state.Tick(4.0f);
            Assert.IsTrue(state.TryOpenDoor("vent2_in"));
            state.Tick(2.0f);
            Assert.IsTrue(state.TryOpenDoor("vent2_out"));
            Assert.IsTrue(state.ReachExit());

            state.DrainEvents(buffer);
            return state;
        }
    }
}
