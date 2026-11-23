using JotKeyCode = JOT.Infrastructure.Silk.Input.KeyCode;
using SilkKey = Silk.NET.Input.Key;
using SilkKeyboardDevice = Silk.NET.Input.IKeyboard;

namespace JOT.Infrastructure.Silk.Input;

/// <summary>
/// Adapts a Silk.NET keyboard to the JOT keyboard interface.
/// </summary>
/// <remarks>
/// Held state is polled from the backend, while key-down edges are
/// latched from the backend's press events. Latching makes one
/// physical press report exactly one edge, no matter how many frames
/// it spans and even when the key is released again before the next
/// frame runs. GLFW raises its press event only for the initial
/// transition (never for auto-repeat), so holding a key cannot flip a
/// toggle several times.
/// </remarks>
internal sealed class SilkKeyboard : IKeyboard
{
    private readonly SilkKeyboardDevice _keyboard;

    private readonly HashSet<SilkKey> _keysPressedThisFrame = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="SilkKeyboard"/> class.
    /// </summary>
    /// <param name="keyboard">The underlying Silk.NET keyboard.</param>
    public SilkKeyboard(SilkKeyboardDevice keyboard)
    {
        ArgumentNullException.ThrowIfNull(keyboard);
        _keyboard = keyboard;

        _keyboard.KeyDown += OnKeyDown;
    }

    /// <inheritdoc />
    public bool IsKeyPressed(JotKeyCode key)
    {
        return _keyboard.IsKeyPressed(Resolve(key));
    }

    /// <inheritdoc />
    public bool WasKeyPressed(JotKeyCode key)
    {
        return _keysPressedThisFrame.Contains(Resolve(key));
    }

    /// <summary>
    /// Clears the latched key-down edges at the end of a frame so the
    /// next frame starts from a clean slate.
    /// </summary>
    internal void EndFrame()
    {
        _keysPressedThisFrame.Clear();
    }

    private void OnKeyDown(
        SilkKeyboardDevice keyboard,
        SilkKey key,
        int scancode)
    {
        // The backend reports one press per physical transition, so
        // the same press cannot latch twice while the key is held.

        _keysPressedThisFrame.Add(key);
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
