namespace Escape.Core
{
    /// <summary>
    /// High-level phase of an escape run.
    /// </summary>
    public enum RunPhase
    {
        Playing = 0,
        Dead = 1,
        Escaped = 2,
        Paused = 3
    }
}
