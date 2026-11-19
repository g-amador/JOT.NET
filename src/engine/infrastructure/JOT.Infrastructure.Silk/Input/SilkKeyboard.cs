using JotKeyCode = JOT.Infrastructure.Silk.Input.KeyCode;
using SilkKey = Silk.NET.Input.Key;
using SilkKeyboardDevice = Silk.NET.Input.IKeyboard;

namespace JOT.Infrastructure.Silk.Input;

/// <summary>
/// Adapts a Silk.NET keyboard to the JOT keyboard interface.
/// </summary>
internal sealed class SilkKeyboard : IKeyboard
{
    private readonly SilkKeyboardDevice _keyboard;

    private readonly HashSet<SilkKey> _keysDownLastFrame = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="SilkKeyboard"/> class.
    /// </summary>
    /// <param name="keyboard">The underlying Silk.NET keyboard.</param>
    public SilkKeyboard(SilkKeyboardDevice keyboard)
    {
        ArgumentNullException.ThrowIfNull(keyboard);
        _keyboard = keyboard;
    }

    /// <inheritdoc />
    public bool IsKeyPressed(JotKeyCode key)
    {
        return _keyboard.IsKeyPressed(Resolve(key));
    }

    /// <inheritdoc />
    public bool WasKeyPressed(JotKeyCode key)
    {
        return IsKeyPressed(key)
            && !_keysDownLastFrame.Contains(Resolve(key));
    }

    /// <summary>
    /// Captures the held state at the end of a frame so the next frame
    /// can report key-down transitions.
    /// </summary>
    internal void CaptureFrameState()
    {
        _keysDownLastFrame.Clear();

        // Only the mapped JOT keys are probed: Silk's full Key enum
        // contains values GLFW cannot query, and asking for one of
        // those aborts the input backend.

        foreach (var key in Enum.GetValues<JotKeyCode>())
        {
            var silkKey = Resolve(key);

            if (_keyboard.IsKeyPressed(silkKey))
            {
                _keysDownLastFrame.Add(silkKey);
            }
        }
    }

    private static SilkKey Resolve(JotKeyCode key)
    {
        if (!Enum.TryParse<SilkKey>(key.ToString(), out var silkKey))
        {
            throw new ArgumentOutOfRangeException(
                nameof(key),
                key,
                "This key is not supported by Silk.NET.");
        }

        return silkKey;
    }
}
