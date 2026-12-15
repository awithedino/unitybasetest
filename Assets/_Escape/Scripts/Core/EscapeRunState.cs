using System.Collections.Generic;

namespace Escape.Core
{
    /// <summary>
    /// Deterministic state machine for one escape level run.
    /// </summary>
    public sealed class EscapeRunState
    {
        private readonly HashSet<string> _openDoors = new HashSet<string>();
        private readonly List<EscapeEvent> _pendingEvents = new List<EscapeEvent>();
        private readonly float _stepsHoldDuration;
        private readonly bool _startInsideLocker;
        private float _stepsRetractAtSeconds;

        public RunPhase Phase { get; private set; }
        public bool IsPaused => Phase == RunPhase.Paused;
        public bool IsTimerRunning { get; private set; }
        public float ElapsedSeconds { get; private set; }
        public int DeathCount { get; private set; }
        public bool StepsExtended { get; private set; }
        public float StepsRemainingSeconds => StepsExtended && _stepsHoldDuration > 0f
            ? (_stepsRetractAtSeconds > ElapsedSeconds ? _stepsRetractAtSeconds - ElapsedSeconds : 0f)
            : 0f;
        public string ActiveCheckpointId { get; private set; }
        public int ActiveCheckpointOrder { get; private set; }
        public bool HasCheckpoint => !string.IsNullOrEmpty(ActiveCheckpointId);

        public EscapeRunState(int initialDeathCount = 0, float stepsHoldDuration = 5f, bool startInsideLocker = false)
        {
            DeathCount = initialDeathCount >= 0 ? initialDeathCount : 0;
            _stepsHoldDuration = stepsHoldDuration > 0f ? stepsHoldDuration : 0f;
            _startInsideLocker = startInsideLocker;
            Reset(keepDeathCount: true);
        }

        public bool IsDoorOpen(string doorId)
        {
            return !string.IsNullOrEmpty(doorId) && _openDoors.Contains(doorId);
        }

        public void Tick(float dt)
        {
            if (Phase != RunPhase.Playing || !IsTimerRunning || dt <= 0f)
            {
                return;
            }

            ElapsedSeconds += dt;

            if (StepsExtended && _stepsHoldDuration > 0f && ElapsedSeconds >= _stepsRetractAtSeconds)
            {
                StepsExtended = false;
                _stepsRetractAtSeconds = 0f;
                _pendingEvents.Add(new EscapeEvent(EscapeEventType.StepsRetracted));
            }
        }

        public bool TryPause()
        {
            if (Phase != RunPhase.Playing)
            {
                return false;
            }

            Phase = RunPhase.Paused;
            _pendingEvents.Add(new EscapeEvent(EscapeEventType.RunPaused));
            return true;
        }

        public bool TryResume()
        {
            if (Phase != RunPhase.Paused)
            {
                return false;
            }

            Phase = RunPhase.Playing;
            _pendingEvents.Add(new EscapeEvent(EscapeEventType.RunResumed));
            return true;
        }

        public bool TryOpenDoor(string doorId)
        {
            if (Phase != RunPhase.Playing || string.IsNullOrEmpty(doorId))
            {
                return false;
            }

            if (!_openDoors.Add(doorId))
            {
                return false;
            }

            _pendingEvents.Add(new EscapeEvent(EscapeEventType.DoorOpened, targetId: doorId));
            if (doorId == "start_locker")
            {
                IsTimerRunning = true;
            }
            return true;
        }

        public bool TryPressStepsButton()
        {
            if (Phase != RunPhase.Playing || StepsExtended)
            {
                return false;
            }

            StepsExtended = true;
            _stepsRetractAtSeconds = _stepsHoldDuration > 0f ? ElapsedSeconds + _stepsHoldDuration : 0f;
            _pendingEvents.Add(new EscapeEvent(EscapeEventType.ButtonPressed, targetId: "room2_button"));
            _pendingEvents.Add(new EscapeEvent(EscapeEventType.StepsExtended));
            return true;
        }

        public bool Kill(DeathCause cause)
        {
            if (Phase != RunPhase.Playing)
            {
                return false;
            }

            Phase = RunPhase.Dead;
            DeathCount++;
            _pendingEvents.Add(new EscapeEvent(EscapeEventType.PlayerDied, deathCause: cause));
            return true;
        }

        public bool ReachExit()
        {
            if (Phase != RunPhase.Playing)
            {
                return false;
            }

            Phase = RunPhase.Escaped;
            _pendingEvents.Add(new EscapeEvent(EscapeEventType.PlayerEscaped));
            return true;
        }

        public bool TryActivateCheckpoint(string checkpointId, int order)
        {
            if (Phase != RunPhase.Playing || string.IsNullOrEmpty(checkpointId) || order <= ActiveCheckpointOrder)
            {
                return false;
            }

            ActiveCheckpointId = checkpointId;
            ActiveCheckpointOrder = order;
            _pendingEvents.Add(new EscapeEvent(EscapeEventType.CheckpointReached, targetId: checkpointId));
            return true;
        }

        public bool TryRespawnAtCheckpoint()
        {
            if ((Phase != RunPhase.Dead && Phase != RunPhase.Paused) || !HasCheckpoint)
            {
                return false;
            }

            Phase = RunPhase.Playing;
            _pendingEvents.Add(new EscapeEvent(EscapeEventType.PlayerRespawned, targetId: ActiveCheckpointId));
            return true;
        }

        public void DrainEvents(List<EscapeEvent> buffer)
        {
            if (buffer == null)
            {
                return;
            }

            buffer.Clear();
            for (int i = 0; i < _pendingEvents.Count; i++)
            {
                buffer.Add(_pendingEvents[i]);
            }
            _pendingEvents.Clear();
        }

        public void Reset(bool keepDeathCount = true)
        {
            Phase = RunPhase.Playing;
            IsTimerRunning = !_startInsideLocker;
            ElapsedSeconds = 0f;
            if (!keepDeathCount)
            {
                DeathCount = 0;
            }
            StepsExtended = false;
            _stepsRetractAtSeconds = 0f;
            ActiveCheckpointId = string.Empty;
            ActiveCheckpointOrder = -1;
            _openDoors.Clear();
            _pendingEvents.Clear();
            _pendingEvents.Add(new EscapeEvent(EscapeEventType.RunStarted));
        }
    }
}
