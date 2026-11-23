using System.Numerics;

namespace JOT.Infrastructure.Silk.Input;

/// <summary>
/// Represents a mouse input device. Like the keyboard contract, it
/// separates continuous state from one-shot events.
/// </summary>
public interface IMouse
{
    /// <summary>
    /// Gets the cursor position in window coordinates, in pixels, with
    /// the origin at the top-left corner of the client area.
    /// </summary>
    Vector2 Position { get; }

    /// <summary>
    /// Gets the wheel movement accumulated since the previous frame.
    /// Positive Y scrolls up (away from the user); positive X scrolls
    /// right. The value resets at the end of every frame.
    /// </summary>
    Vector2 WheelDelta { get; }

    /// <summary>
    /// Gets or sets whether the cursor is captured by the window:
    /// captured hides the cursor and reports unbounded relative motion,
    /// which first-person controls use for mouse look; released restores
    /// the normal visible cursor.
    /// </summary>
    bool IsCursorCaptured { get; set; }

    /// <summary>
    /// Determines whether the specified button is currently held down.
    /// </summary>
    /// <param name="button">Button to test.</param>
    /// <returns>
    /// <c>true</c> while the button is held; otherwise <c>false</c>.
    /// </returns>
    bool IsButtonPressed(MouseButton button);

    /// <summary>
    /// Determines whether the specified button was pressed during the
    /// current frame. A press is latched from the backend's button-down
    /// event, so one physical press reports exactly one edge even when
    /// it is released before the next frame runs.
    /// </summary>
    /// <param name="button">Button to test.</param>
    /// <returns>
    /// <c>true</c> on the frame the button went down; otherwise
    /// <c>false</c>.
    /// </returns>
    bool WasButtonPressed(MouseButton button);
}
