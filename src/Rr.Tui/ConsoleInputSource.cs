namespace Rr.Tui;

/// <summary>
/// Default <see cref="IInputSource"/> backed by <see cref="Console.ReadKey(bool)"/>.
/// Reads with <c>intercept: true</c> so keystrokes don't echo.
/// </summary>
public sealed class ConsoleInputSource : IInputSource
{
    public ConsoleKeyInfo ReadKey() => Console.ReadKey(intercept: true);
}
