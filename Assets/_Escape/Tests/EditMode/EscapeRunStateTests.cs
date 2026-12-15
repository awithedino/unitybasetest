using System.Collections.Generic;
using Escape.Core;
using NUnit.Framework;

namespace Escape.Tests
{
    public class EscapeRunStateTests
    {
        [Test]
        public void FullRouteReplay_ReachesEscapedDeterministically()
        {
            EscapeRunState runA = ReplayFullRoute();
            EscapeRunState runB = ReplayFullRoute();

            Assert.AreEqual(RunPhase.Escaped, runA.Phase);
            Assert.IsFalse(runA.StepsExtended);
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
        public void Reset_ClosesDoorsRetractsStepsAndResetsTimer()
        {
            EscapeRunState state = ReplayFullRoute();
            state.Reset(keepDeathCount: true);

            Assert.AreEqual(RunPhase.Playing, state.Phase);
            Assert.IsFalse(state.StepsExtended);
            Assert.IsFalse(state.IsDoorOpen("vent1_in"));
            Assert.AreEqual(0f, state.ElapsedSeconds, 0.0001f);
        }

        [Test]
        public void Checkpoint_ActivatesMonotonicallyAndIgnoresDuplicateOrEarlier()
        {
            EscapeRunState state = new EscapeRunState();
            List<EscapeEvent> events = new List<EscapeEvent>();

            Assert.IsFalse(state.HasCheckpoint);
            Assert.IsFalse(state.TryActivateCheckpoint("", 1));

            Assert.IsTrue(state.TryActivateCheckpoint("cp_before_steps", 1));
            Assert.IsTrue(state.HasCheckpoint);
            Assert.AreEqual("cp_before_steps", state.ActiveCheckpointId);
            Assert.AreEqual(1, state.ActiveCheckpointOrder);

            Assert.IsFalse(state.TryActivateCheckpoint("cp_before_steps", 1));
            Assert.IsTrue(state.TryActivateCheckpoint("cp_after_spikes", 2));
            Assert.AreEqual("cp_after_spikes", state.ActiveCheckpointId);
            Assert.AreEqual(2, state.ActiveCheckpointOrder);

            Assert.IsFalse(state.TryActivateCheckpoint("cp_before_steps", 1));
            Assert.AreEqual("cp_after_spikes", state.ActiveCheckpointId);

            state.DrainEvents(events);
            int cpEvents = 0;
            for (int i = 0; i < events.Count; i++)
            {
                if (events[i].Type == EscapeEventType.CheckpointReached)
                {
                    cpEvents++;
                }
            }
            Assert.AreEqual(2, cpEvents);
        }

        [Test]
        public void RespawnAtCheckpoint_RequiresDeadOrPausedAndCheckpointAndPreservesProgress()
        {
            EscapeRunState state = new EscapeRunState();
            List<EscapeEvent> events = new List<EscapeEvent>();

            Assert.IsFalse(state.TryRespawnAtCheckpoint());
            Assert.IsTrue(state.Kill(DeathCause.Abyss));
            Assert.IsFalse(state.TryRespawnAtCheckpoint());

            state = new EscapeRunState();
            state.Tick(5.0f);
            Assert.IsTrue(state.TryOpenDoor("vent1_in"));
            Assert.IsTrue(state.TryOpenDoor("vent1_out"));
            Assert.IsTrue(state.TryActivateCheckpoint("cp_before_steps", 1));
            Assert.IsTrue(state.TryPressStepsButton());
            Assert.IsTrue(state.Kill(DeathCause.Trap));

            Assert.IsTrue(state.TryRespawnAtCheckpoint());
            Assert.AreEqual(RunPhase.Playing, state.Phase);
            Assert.AreEqual(1, state.DeathCount);
            Assert.AreEqual(5.0f, state.ElapsedSeconds, 0.0001f);
            Assert.IsTrue(state.StepsExtended);
            Assert.IsTrue(state.IsDoorOpen("vent1_in"));
            Assert.AreEqual("cp_before_steps", state.ActiveCheckpointId);

            state.DrainEvents(events);
            Assert.AreEqual(EscapeEventType.PlayerRespawned, events[events.Count - 1].Type);
            Assert.AreEqual("cp_before_steps", events[events.Count - 1].TargetId);
        }

        [Test]
        public void Reset_ClearsActiveCheckpoint()
        {
            EscapeRunState state = new EscapeRunState();
            Assert.IsTrue(state.TryActivateCheckpoint("cp_after_spikes", 2));
            state.Reset(keepDeathCount: true);

            Assert.IsFalse(state.HasCheckpoint);
            Assert.AreEqual(string.Empty, state.ActiveCheckpointId);
            Assert.AreEqual(-1, state.ActiveCheckpointOrder);
        }

        [Test]
        public void StepsCountdown_RetractsAfterHoldDurationBasedOnMainTimer()
        {
            EscapeRunState state = new EscapeRunState(0, stepsHoldDuration: 5f);
            List<EscapeEvent> events = new List<EscapeEvent>();

            state.Tick(12.0f);
            Assert.IsTrue(state.TryPressStepsButton());
            Assert.AreEqual(5.0f, state.StepsRemainingSeconds, 0.0001f);

            state.Tick(4.9f);
            Assert.IsTrue(state.StepsExtended);
            Assert.AreEqual(0.1f, state.StepsRemainingSeconds, 0.001f);

            state.Tick(0.1f);
            Assert.IsFalse(state.StepsExtended);
            Assert.AreEqual(0f, state.StepsRemainingSeconds, 0.0001f);

            state.DrainEvents(events);
            bool sawRetracted = false;
            for (int i = 0; i < events.Count; i++)
            {
                if (events[i].Type == EscapeEventType.StepsRetracted)
                {
                    sawRetracted = true;
                }
            }
            Assert.IsTrue(sawRetracted);
        }

        [Test]
        public void StepsCountdown_CanRepressButtonAfterRetraction()
        {
            EscapeRunState state = new EscapeRunState(0, stepsHoldDuration: 5f);
            Assert.IsTrue(state.TryPressStepsButton());

            state.Tick(5.2f);
            Assert.IsFalse(state.StepsExtended);

            Assert.IsTrue(state.TryPressStepsButton());
            Assert.IsTrue(state.StepsExtended);
            Assert.AreEqual(5.0f, state.StepsRemainingSeconds, 0.0001f);
        }

        [Test]
        public void StepsCountdown_PausesWhileDead()
        {
            EscapeRunState state = new EscapeRunState(0, stepsHoldDuration: 5f);
            Assert.IsTrue(state.TryActivateCheckpoint("cp_before_steps", 1));
            Assert.IsTrue(state.TryPressStepsButton());

            state.Tick(2.0f);
            Assert.AreEqual(3.0f, state.StepsRemainingSeconds, 0.0001f);

            Assert.IsTrue(state.Kill(DeathCause.Abyss));
            state.Tick(10.0f);
            Assert.AreEqual(3.0f, state.StepsRemainingSeconds, 0.0001f);
            Assert.IsTrue(state.StepsExtended);

            Assert.IsTrue(state.TryRespawnAtCheckpoint());
            Assert.IsTrue(state.TryActivateCheckpoint("cp_after_spikes", 2));
            state.Tick(3.0f);
            Assert.IsFalse(state.StepsExtended);
        }

        [Test]
        public void StartInsideLocker_StartsTimerOnlyWhenLockerOpens()
        {
            EscapeRunState state = new EscapeRunState(0, stepsHoldDuration: 5f, startInsideLocker: true);
            Assert.IsFalse(state.IsTimerRunning);

            state.Tick(5.0f);
            Assert.AreEqual(0f, state.ElapsedSeconds, 0.0001f);

            Assert.IsTrue(state.TryOpenDoor("start_locker"));
            Assert.IsTrue(state.IsTimerRunning);

            state.Tick(2.5f);
            Assert.AreEqual(2.5f, state.ElapsedSeconds, 0.0001f);

            state.Reset(keepDeathCount: false);
            Assert.IsFalse(state.IsTimerRunning);
            Assert.AreEqual(0f, state.ElapsedSeconds, 0.0001f);
        }

        [Test]
        public void PauseAndResume_FreezesTimerAndBlocksWorldActionsUntilResumed()
        {
            EscapeRunState state = new EscapeRunState();
            List<EscapeEvent> events = new List<EscapeEvent>();

            state.Tick(3.0f);
            Assert.IsTrue(state.TryPause());
            Assert.AreEqual(RunPhase.Paused, state.Phase);
            Assert.IsTrue(state.IsPaused);
            Assert.IsFalse(state.TryPause());

            state.Tick(4.0f);
            Assert.AreEqual(3.0f, state.ElapsedSeconds, 0.0001f);
            Assert.IsFalse(state.TryOpenDoor("vent1_in"));
            Assert.IsFalse(state.TryPressStepsButton());
            Assert.IsFalse(state.TryActivateCheckpoint("cp_before_steps", 1));
            Assert.IsFalse(state.Kill(DeathCause.Trap));
            Assert.IsFalse(state.ReachExit());

            Assert.IsTrue(state.TryResume());
            Assert.AreEqual(RunPhase.Playing, state.Phase);
            Assert.IsFalse(state.IsPaused);
            Assert.IsFalse(state.TryResume());

            state.Tick(1.5f);
            Assert.AreEqual(4.5f, state.ElapsedSeconds, 0.0001f);

            state.DrainEvents(events);
            Assert.AreEqual(EscapeEventType.RunPaused, events[events.Count - 2].Type);
            Assert.AreEqual(EscapeEventType.RunResumed, events[events.Count - 1].Type);
        }

        [Test]
        public void Pause_IgnoredWhenDeadOrEscaped()
        {
            EscapeRunState deadState = new EscapeRunState();
            Assert.IsTrue(deadState.Kill(DeathCause.Abyss));
            Assert.IsFalse(deadState.TryPause());
            Assert.AreEqual(RunPhase.Dead, deadState.Phase);

            EscapeRunState escapedState = ReplayFullRoute();
            Assert.IsFalse(escapedState.TryPause());
            Assert.AreEqual(RunPhase.Escaped, escapedState.Phase);
        }

        [Test]
        public void RespawnAtCheckpoint_WorksFromPausedState()
        {
            EscapeRunState state = new EscapeRunState();
            List<EscapeEvent> events = new List<EscapeEvent>();

            state.Tick(4.0f);
            Assert.IsTrue(state.TryPause());
            Assert.IsFalse(state.TryRespawnAtCheckpoint());
            Assert.IsTrue(state.TryResume());

            Assert.IsTrue(state.TryActivateCheckpoint("cp_before_steps", 1));
            Assert.IsTrue(state.TryPause());
            Assert.IsTrue(state.TryRespawnAtCheckpoint());
            Assert.AreEqual(RunPhase.Playing, state.Phase);
            Assert.AreEqual(0, state.DeathCount);
            Assert.AreEqual(4.0f, state.ElapsedSeconds, 0.0001f);

            state.DrainEvents(events);
            Assert.AreEqual(EscapeEventType.PlayerRespawned, events[events.Count - 1].Type);
            Assert.AreEqual("cp_before_steps", events[events.Count - 1].TargetId);
        }

        [Test]
        public void BestTime_SetsInitialRecordAndUpdatesOnlyWhenFaster()
        {
            float best;
            Assert.IsTrue(BestTimeEvaluator.TryUpdateBestTime(0f, 32.5f, out best));
            Assert.AreEqual(32.5f, best, 0.0001f);

            Assert.IsFalse(BestTimeEvaluator.TryUpdateBestTime(best, 40.0f, out best));
            Assert.AreEqual(32.5f, best, 0.0001f);

            Assert.IsFalse(BestTimeEvaluator.TryUpdateBestTime(best, 32.5f, out best));
            Assert.AreEqual(32.5f, best, 0.0001f);

            Assert.IsTrue(BestTimeEvaluator.TryUpdateBestTime(best, 28.4f, out best));
            Assert.AreEqual(28.4f, best, 0.0001f);

            Assert.IsFalse(BestTimeEvaluator.TryUpdateBestTime(best, -1.0f, out best));
            Assert.AreEqual(28.4f, best, 0.0001f);

            Assert.IsFalse(BestTimeEvaluator.TryUpdateBestTime(best, float.NaN, out best));
            Assert.AreEqual(28.4f, best, 0.0001f);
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

            Assert.IsTrue(state.TryPressStepsButton());
            Assert.IsFalse(state.TryPressStepsButton());

            state.Tick(4.0f);
            Assert.IsTrue(state.StepsExtended);
            Assert.IsTrue(state.TryOpenDoor("vent2_in"));
            state.Tick(2.0f);
            Assert.IsFalse(state.StepsExtended);
            Assert.IsTrue(state.TryOpenDoor("vent2_out"));
            Assert.IsTrue(state.ReachExit());

            state.DrainEvents(buffer);
            return state;
        }
    }
}
