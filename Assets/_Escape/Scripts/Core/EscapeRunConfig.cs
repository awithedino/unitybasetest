namespace Escape.Core
{
    /// <summary>
    /// Immutable plain-C# rules tuning copied from config assets on run start.
    /// </summary>
    public sealed class EscapeRunConfig
    {
        public float CoyoteTime { get; }
        public float JumpBufferTime { get; }
        public float InteractDuration { get; }
        public float TrapCyclePeriod { get; }
        public float TrapWarningDuration { get; }
        public float TrapActiveDuration { get; }
        public float StepsHoldDuration { get; }

        public EscapeRunConfig(
            float coyoteTime,
            float jumpBufferTime,
            float interactDuration,
            float trapCyclePeriod,
            float trapWarningDuration,
            float trapActiveDuration,
            float stepsHoldDuration = 5f)
        {
            CoyoteTime = coyoteTime;
            JumpBufferTime = jumpBufferTime;
            InteractDuration = interactDuration;
            TrapCyclePeriod = trapCyclePeriod;
            TrapWarningDuration = trapWarningDuration;
            TrapActiveDuration = trapActiveDuration;
            StepsHoldDuration = stepsHoldDuration;
        }
    }
}
