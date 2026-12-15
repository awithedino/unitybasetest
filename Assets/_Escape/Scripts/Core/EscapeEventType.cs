namespace Escape.Core
{
    /// <summary>
    /// Event kinds emitted by <see cref="EscapeRunState"/> for presentation handlers.
    /// </summary>
    public enum EscapeEventType
    {
        RunStarted = 0,
        DoorOpened = 1,
        ButtonPressed = 2,
        StepsExtended = 3,
        ObjectiveChanged = 4,
        PlayerDied = 5,
        PlayerEscaped = 6,
        CheckpointReached = 7,
        PlayerRespawned = 8,
        StepsRetracted = 9,
        RunPaused = 10,
        RunResumed = 11
    }
}
