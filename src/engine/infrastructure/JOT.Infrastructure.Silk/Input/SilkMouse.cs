using Silk.NET.Input;
using System.Numerics;
using JotMouseButton = JOT.Infrastructure.Silk.Input.MouseButton;
using SilkMouseButton = Silk.NET.Input.MouseButton;
using SilkMouseDevice = Silk.NET.Input.IMouse;

namespace JOT.Infrastructure.Silk.Input;

/// <summary>
/// Adapts a Silk.NET mouse to the JOT mouse interface.
/// </summary>
/// <remarks>
/// Position and held state come from the backend every frame, while
/// button-down edges and wheel movement are latched from backend
/// events and cleared at the end of the frame. Latching keeps a quick
/// click from disappearing between two frames and gives one edge per
/// physical press.
/// </remarks>
internal sealed class SilkMouse : IMouse
{
    private readonly SilkMouseDevice _mouse;

    private readonly HashSet<SilkMouseButton> _buttonsPressedThisFrame = [];

    private Vector2 _wheelDelta;

    /// <summary>
    /// Initializes a new instance of the <see cref="SilkMouse"/> class.
    /// </summary>
    /// <param name="mouse">The underlying Silk.NET mouse.</param>
    public SilkMouse(SilkMouseDevice mouse)
    {
        ArgumentNullException.ThrowIfNull(mouse);
        _mouse = mouse;

        _mouse.MouseDown += OnMouseDown;
        _mouse.Scroll += OnScroll;
    }

    /// <inheritdoc />
    public Vector2 Position => _mouse.Position;

    /// <inheritdoc />
    public Vector2 WheelDelta => _wheelDelta;

    /// <inheritdoc />
    public bool IsCursorCaptured
    {
        get => _mouse.Cursor.CursorMode == CursorMode.Disabled;
        set => _mouse.Cursor.CursorMode = value
            ? CursorMode.Disabled
            : CursorMode.Normal;
    }

    /// <inheritdoc />
    public bool IsButtonPressed(JotMouseButton button)
    {
        return _mouse.IsButtonPressed(Resolve(button));
    }

    /// <inheritdoc />
    public bool WasButtonPressed(JotMouseButton button)
    {
        return _buttonsPressedThisFrame.Contains(Resolve(button));
    }

    /// <summary>
    /// Clears the latched button edges and wheel movement at the end of
    /// a frame so the next frame starts from a clean slate.
    /// </summary>
    internal void EndFrame()
    {
        _buttonsPressedThisFrame.Clear();
        _wheelDelta = Vector2.Zero;
    }

    private void OnMouseDown(
        SilkMouseDevice mouse,
        SilkMouseButton button)
    {
        // The backend reports one event per physical press, so the
        // same press cannot latch twice while the button is held.

        _buttonsPressedThisFrame.Add(button);
    }

    private void OnScroll(
        SilkMouseDevice mouse,
        ScrollWheel wheel)
    {
        _wheelDelta += new Vector2(wheel.X, wheel.Y);
    }

    private static SilkMouseButton Resolve(JotMouseButton button)
    {
        if (!Enum.TryParse<SilkMouseButton>(button.ToString(), out var silkButton))
        {
            throw new ArgumentOutOfRangeException(
                nameof(button),
                button,
                "This mouse button is not supported by Silk.NET.");
        }

        return silkButton;
    }
}
