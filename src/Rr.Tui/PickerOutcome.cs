namespace Rr.Tui;

/// <summary>
/// Result of a picker session. Returned by <see cref="PickerState.Apply"/> when
/// the picker should exit; <c>null</c> while the picker remains open.
/// </summary>
public abstract record PickerOutcome
{
    private PickerOutcome() { }

    /// <summary>The user chose to execute <paramref name="Command"/>.</summary>
    public sealed record Exec(string Command) : PickerOutcome;

    /// <summary>The user chose to copy <paramref name="Command"/> to the system clipboard without executing.</summary>
    public sealed record Copy(string Command) : PickerOutcome;

    /// <summary>The user cancelled the picker (Esc / Ctrl+C / Enter on empty list).</summary>
    public sealed record Cancelled : PickerOutcome;
}
