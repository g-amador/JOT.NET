namespace JOT.Infrastructure.Silk.Input;

/// <summary>
/// Represents a keyboard input device.
/// </summary>
public interface IKeyboard
{
    /// <summary>
    /// Determines whether the specified key is currently pressed.
    /// </summary>
    /// <remarks>
    /// This is the held state: it stays <c>true</c> for as long as the
    /// key is down. Use it for continuous input such as movement.
    /// </remarks>
    bool IsKeyPressed(KeyCode key);

    /// <summary>
    /// Determines whether the specified key went down since the
    /// previous frame.
    /// </summary>
    /// <remarks>
    /// This is the edge state: it is <c>true</c> only on the first
    /// frame of a press, so hold-to-repeat hardware behavior cannot
    /// flip a toggle several times. Use it for one-shot actions such
    /// as toggles and weapon selection.
    /// </remarks>
    bool WasKeyPressed(KeyCode key);
}