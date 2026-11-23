using SilkNetInputContext = Silk.NET.Input.IInputContext;

namespace JOT.Infrastructure.Silk.Input;

/// <summary>
/// Adapts Silk.NET input devices to the JOT input interfaces.
/// </summary>
public sealed class SilkInputContext : IInputContext
{
    /// <summary>
    /// Gets the primary keyboard device.
    /// </summary>
    public IKeyboard Keyboard { get; }

    /// <summary>
    /// Gets the primary mouse device.
    /// </summary>
    public IMouse Mouse { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="SilkInputContext"/> class.
    /// </summary>
    /// <param name="inputContext">The underlying Silk.NET input context.</param>
    public SilkInputContext(SilkNetInputContext inputContext)
    {
        ArgumentNullException.ThrowIfNull(inputContext);

        var keyboard = inputContext.Keyboards.FirstOrDefault()
            ?? throw new InvalidOperationException(
                "No keyboard device is available.");

        var mouse = inputContext.Mice.FirstOrDefault()
            ?? throw new InvalidOperationException(
                "No mouse device is available.");

        Keyboard = new SilkKeyboard(keyboard);

        Mouse = new SilkMouse(mouse);
    }

    /// <summary>
    /// Clears the keyboard's latched key-down edges and the mouse's
    /// frame state at the end of a frame so the next frame starts from
    /// a clean slate.
    /// </summary>
    internal void EndFrame()
    {
        ((SilkKeyboard)Keyboard).EndFrame();
        ((SilkMouse)Mouse).EndFrame();
    }
}
