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
        PlayerEscaped = 6
    }
}
