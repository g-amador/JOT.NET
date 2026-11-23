namespace JOT.Infrastructure.Silk.Input;

/// <summary>
/// Represents a keyboard input device. The contract separates
/// continuous input from one-shot input.
/// </summary>
public interface IKeyboard
{
    /// <summary>
    /// Determines whether the specified key is currently held down.
    /// </summary>
    /// <remarks>
    /// Continuous input: this stays <c>true</c> on every frame from
    /// the moment the key goes down until it is released. Use it for
    /// movement, firing and other held actions.
    /// </remarks>
    bool IsKeyPressed(KeyCode key);

    /// <summary>
    /// Determines whether the specified key went down since the
    /// previous frame.
    /// </summary>
    /// <remarks>
    /// One-shot input: this is <c>true</c> on exactly one frame per
    /// physical press, even if the key is released again before the
    /// next frame runs. Auto-repeat while the key is held never
    /// produces another edge, so a held key cannot flip a toggle
    /// several times. Use it for toggles and weapon selection.
    /// </remarks>
    bool WasKeyPressed(KeyCode key);
}
