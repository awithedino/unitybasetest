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

        public RunPhase Phase { get; private set; }
        public float ElapsedSeconds { get; private set; }
        public int DeathCount { get; private set; }
        public bool StepsExtended { get; private set; }
        public bool EnteredRoom2 { get; private set; }
        public EscapeObjective CurrentObjective { get; private set; }

        public EscapeRunState(int initialDeathCount = 0)
        {
            DeathCount = initialDeathCount >= 0 ? initialDeathCount : 0;
            Reset(keepDeathCount: true);
        }

        public bool IsDoorOpen(string doorId)
        {
            return !string.IsNullOrEmpty(doorId) && _openDoors.Contains(doorId);
        }

        public void Tick(float dt)
        {
            if (Phase != RunPhase.Playing || dt <= 0f)
            {
                return;
            }

            ElapsedSeconds += dt;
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
            return true;
        }

        public bool TryPressStepsButton()
        {
            if (Phase != RunPhase.Playing || StepsExtended)
            {
                return false;
            }

            StepsExtended = true;
            _pendingEvents.Add(new EscapeEvent(EscapeEventType.ButtonPressed, targetId: "room2_button"));
            _pendingEvents.Add(new EscapeEvent(EscapeEventType.StepsExtended));
            SetObjective(EscapeObjective.CrossRoom2ToExit);
            return true;
        }

        public void NotifyEnteredRoom2()
        {
            if (Phase != RunPhase.Playing || EnteredRoom2)
            {
                return;
            }

            EnteredRoom2 = true;
            if (!StepsExtended)
            {
                SetObjective(EscapeObjective.ActivateRoom2Steps);
            }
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
            SetObjective(EscapeObjective.Escaped);
            _pendingEvents.Add(new EscapeEvent(EscapeEventType.PlayerEscaped));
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
            ElapsedSeconds = 0f;
            if (!keepDeathCount)
            {
                DeathCount = 0;
            }
            StepsExtended = false;
            EnteredRoom2 = false;
            _openDoors.Clear();
            _pendingEvents.Clear();
            CurrentObjective = EscapeObjective.ClimbToRoom1Vent;
            _pendingEvents.Add(new EscapeEvent(EscapeEventType.RunStarted, objective: CurrentObjective));
        }

        private void SetObjective(EscapeObjective next)
        {
            if (CurrentObjective == next)
            {
                return;
            }

            CurrentObjective = next;
            _pendingEvents.Add(new EscapeEvent(EscapeEventType.ObjectiveChanged, objective: next));
        }
    }
}
