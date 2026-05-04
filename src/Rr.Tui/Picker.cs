using Rr.Core;
using Spectre.Console;

namespace Rr.Tui;

/// <summary>
/// Orchestrates the interactive picker: drives the read-key → map → apply →
/// re-render loop until <see cref="PickerState.Apply"/> returns a non-null
/// <see cref="PickerOutcome"/>.
/// </summary>
public sealed class Picker
{
    private const int NarrowThreshold = 120;

    private readonly IAnsiConsole _console;
    private readonly IInputSource _input;
    private readonly Renderer _renderer;
    private readonly Func<IReadOnlyList<Command>> _commandsLoader;
    private readonly Func<string, string[]> _fileReader;

    public Picker(
        IAnsiConsole console,
        IInputSource input,
        Renderer renderer,
        Func<IReadOnlyList<Command>> commandsLoader,
        Func<string, string[]>? fileReader = null)
    {
        ArgumentNullException.ThrowIfNull(console);
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(renderer);
        ArgumentNullException.ThrowIfNull(commandsLoader);

        _console = console;
        _input = input;
        _renderer = renderer;
        _commandsLoader = commandsLoader;
        _fileReader = fileReader ?? (path => File.ReadAllLines(path));
    }

    internal SourcePanelState? LastSourceState { get; private set; }

    public PickerOutcome Run(PickerState initialState, string cwd)
    {
        ArgumentNullException.ThrowIfNull(initialState);
        ArgumentException.ThrowIfNullOrWhiteSpace(cwd);

        var state = initialState;
        var source = new SourcePanelState();
        LastSourceState = source;
        PickerOutcome? outcome = null;

        ReloadSource(source, state);

        var viewportHeight = ViewportHeight();
        var initial = _renderer.Render(state, source, cwd, _console.Profile.Width, viewportHeight);
        // Inline rendering (no AlternateScreen) — the picker draws below the user's
        // prompt and scrolls earlier content up if needed. AutoClear(true) wipes the
        // rendered region on exit so the final frame doesn't land in scrollback;
        // the wrapper's command echo + output then start on a clean prompt.
        // Tradeoff vs alternate-screen: terminal history stays visible above the
        // picker; downside is a tall picker on a small terminal will scroll existing
        // output off the top while it's open.
        _console.Live(initial).AutoClear(true).Start(ctx =>
        {
            ctx.Refresh();
            while (outcome is null)
            {
                var key = _input.ReadKey();
                var (action, payload) = KeyMap.Map(key, state.Mode);

                outcome = DispatchAction(action, payload, ref state, source);

                if (outcome is null)
                {
                    // Recompute each frame so terminal resizes are picked up.
                    viewportHeight = ViewportHeight();
                    ctx.UpdateTarget(_renderer.Render(state, source, cwd, _console.Profile.Width, viewportHeight));
                    ctx.Refresh();
                }
            }
        });

        return outcome!;
    }

    /// <summary>
    /// Body rows for the picker. Floors at <see cref="SourceColumnRenderer.VisibleRows"/>
    /// (so small terminals always show a usable list); on taller terminals grows so the
    /// picker occupies roughly half the screen — body = (height/2) − chrome.
    /// Falls back to <see cref="SourceColumnRenderer.VisibleRows"/> when the console
    /// reports an unbounded or implausible height (piped / non-TTY contexts).
    /// </summary>
    private int ViewportHeight()
    {
        var rawHeight = _console.Profile.Height;
        const int chromeRows = 4;
        if (rawHeight <= 0 || rawHeight >= 1000) return SourceColumnRenderer.VisibleRows;
        var halfBody = (rawHeight / 2) - chromeRows;
        return Math.Max(SourceColumnRenderer.VisibleRows, halfBody);
    }

    private PickerOutcome? DispatchAction(
        PickerAction action,
        char? payload,
        ref PickerState state,
        SourcePanelState source)
    {
        switch (action)
        {
            case PickerAction.FocusSource:
                state.SetMode(_console.Profile.Width >= NarrowThreshold
                    ? PickerMode.SourceFocus
                    : PickerMode.SourceOverlay);
                return null;

            case PickerAction.FocusFilter when payload.HasValue:
                // Printable char typed while source focused: snap to Filter + append char
                state.SetMode(PickerMode.Filter);
                state.Apply(PickerAction.AppendChar, payload.Value);
                ReloadSource(source, state);
                return null;

            case PickerAction.FocusFilter:
                state.SetMode(PickerMode.Filter);
                source.SyncToHighlight(ViewportHeight());
                return null;

            case PickerAction.ScrollSourceUp:
                source.ScrollV(-1);
                return null;

            case PickerAction.ScrollSourceDown:
                source.ScrollV(1);
                return null;

            case PickerAction.ScrollSourceLeft:
                source.ScrollH(-1);
                return null;

            case PickerAction.ScrollSourceRight:
                source.ScrollH(1);
                return null;

            case PickerAction.ScrollSourcePageUp:
                source.ScrollV(-ViewportHeight());
                return null;

            case PickerAction.ScrollSourcePageDown:
                source.ScrollV(ViewportHeight());
                return null;

            case PickerAction.Refresh:
                state = RefreshState(state);
                ReloadSource(source, state);
                return null;

            case PickerAction.None:
                return null;

            default:
            {
                var prevIndex = state.SelectedIndex;
                var result = state.Apply(action, payload);
                if (result is not null)
                    return result;

                var isFilterChange = action is PickerAction.AppendChar or PickerAction.Backspace;
                if (state.SelectedIndex != prevIndex || isFilterChange)
                    ReloadSource(source, state);

                return null;
            }
        }
    }

    private void ReloadSource(SourcePanelState source, PickerState state)
    {
        if (state.FilteredCommands.Count > 0)
        {
            source.LoadCommand(state.FilteredCommands[state.SelectedIndex], _fileReader);
            source.SyncToHighlight(ViewportHeight());
        }
    }

    private PickerState RefreshState(PickerState old)
    {
        var fresh = new PickerState(_commandsLoader());
        foreach (var ch in old.Filter)
        {
            fresh.Apply(PickerAction.AppendChar, ch);
        }
        return fresh;
    }
}
