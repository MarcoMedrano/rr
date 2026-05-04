namespace Rr.Tui;

/// <summary>
/// Abstraction over blocking key input. Production wires to <see cref="ConsoleInputSource"/>;
/// tests substitute a scripted queue.
/// </summary>
public interface IInputSource
{
    ConsoleKeyInfo ReadKey();
}
