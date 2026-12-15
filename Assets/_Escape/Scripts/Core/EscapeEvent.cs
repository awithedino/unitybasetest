namespace Escape.Core
{
    /// <summary>
    /// Deterministic rule event drained by the scene controller.
    /// </summary>
    public readonly struct EscapeEvent
    {
        public EscapeEventType Type { get; }
        public string TargetId { get; }
        public DeathCause DeathCause { get; }

        public EscapeEvent(
            EscapeEventType type,
            string targetId = "",
            DeathCause deathCause = DeathCause.Abyss)
        {
            Type = type;
            TargetId = targetId ?? string.Empty;
            DeathCause = deathCause;
        }
    }
}
