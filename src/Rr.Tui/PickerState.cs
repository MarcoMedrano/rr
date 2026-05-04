using Rr.Core;
using Rr.Matching;

namespace Rr.Tui;

/// <summary>
/// Pure (Spectre-free) view-model for the interactive picker. Mutable by design
/// — callers feed <see cref="PickerAction"/>s through <see cref="Apply"/> and
/// the state evolves in place. Returns a non-null <see cref="PickerOutcome"/>
/// when the picker should exit.
/// </summary>
public sealed class PickerState
{
    private const int PageSize = 10;

    private readonly List<Command> _filtered = new();
    private readonly List<MatchScore> _scores = new();
    private string _filter = string.Empty;
    private string _editBuffer = string.Empty;
    private int _editCursor;

    public PickerState(IReadOnlyList<Command> commands)
    {
        ArgumentNullException.ThrowIfNull(commands);

        AllCommands = commands;
        Mode = PickerMode.Filter;
        SelectedIndex = 0;
        RecomputeFilter();
    }

    public IReadOnlyList<Command> AllCommands { get; }
    public string Filter => _filter;
    public string EditBuffer => _editBuffer;
    /// <summary>Caret index into <see cref="EditBuffer"/>; range [0, EditBuffer.Length].</summary>
    public int EditCursor => _editCursor;
    public PickerMode Mode { get; private set; }
    public int SelectedIndex { get; private set; }
    public IReadOnlyList<Command> FilteredCommands => _filtered;
    public IReadOnlyList<MatchScore> FilteredScores => _scores;

    public PickerOutcome? Apply(PickerAction action, char? payload)
    {
        if (action == PickerAction.AppendChar && payload is null)
        {
            throw new ArgumentException("payload required for AppendChar", nameof(payload));
        }

        return Mode == PickerMode.Filter
            ? ApplyInFilterMode(action, payload)
            : ApplyInEditMode(action, payload);
    }

    /// <summary>
    /// Allows <c>Picker</c> (Task 5) to set source-panel modes directly
    /// without <see cref="PickerState"/> owning source-panel logic.
    /// </summary>
    internal void SetMode(PickerMode mode) => Mode = mode;

    private PickerOutcome? ApplyInFilterMode(PickerAction action, char? payload)
    {
        switch (action)
        {
            case PickerAction.AppendChar:
                _filter += payload!.Value;
                RecomputeFilter();
                return null;

            case PickerAction.Backspace:
                if (_filter.Length > 0)
                {
                    _filter = _filter[..^1];
                    RecomputeFilter();
                }
                return null;

            case PickerAction.MoveUp:
                SelectedIndex = Math.Max(0, SelectedIndex - 1);
                return null;

            case PickerAction.MoveDown:
                SelectedIndex = Math.Min(Math.Max(0, _filtered.Count - 1), SelectedIndex + 1);
                return null;

            case PickerAction.PageUp:
                SelectedIndex = Math.Max(0, SelectedIndex - PageSize);
                return null;

            case PickerAction.PageDown:
                SelectedIndex = Math.Min(Math.Max(0, _filtered.Count - 1), SelectedIndex + PageSize);
                return null;

            case PickerAction.Submit:
                return _filtered.Count == 0
                    ? new PickerOutcome.Cancelled()
                    : new PickerOutcome.Exec(_filtered[SelectedIndex].Run);

            case PickerAction.CopyToClipboard:
                return _filtered.Count == 0
                    ? new PickerOutcome.Cancelled()
                    : new PickerOutcome.Copy(_filtered[SelectedIndex].Run);

            case PickerAction.EnterEditMode:
                if (_filtered.Count == 0)
                {
                    return null;
                }
                _editBuffer = _filtered[SelectedIndex].Run;
                _editCursor = _editBuffer.Length;
                Mode = PickerMode.EditBeforeRun;
                return null;

            case PickerAction.Cancel:
                return new PickerOutcome.Cancelled();

            default:
                return null;
        }
    }

    private PickerOutcome? ApplyInEditMode(PickerAction action, char? payload)
    {
        switch (action)
        {
            case PickerAction.AppendChar:
                _editBuffer = _editBuffer.Insert(_editCursor, payload!.Value.ToString());
                _editCursor++;
                return null;

            case PickerAction.Backspace:
                if (_editCursor > 0)
                {
                    _editBuffer = _editBuffer.Remove(_editCursor - 1, 1);
                    _editCursor--;
                }
                return null;

            case PickerAction.EditDelete:
                if (_editCursor < _editBuffer.Length)
                {
                    _editBuffer = _editBuffer.Remove(_editCursor, 1);
                }
                return null;

            case PickerAction.EditCaretLeft:
                if (_editCursor > 0) _editCursor--;
                return null;

            case PickerAction.EditCaretRight:
                if (_editCursor < _editBuffer.Length) _editCursor++;
                return null;

            case PickerAction.EditCaretHome:
                _editCursor = 0;
                return null;

            case PickerAction.EditCaretEnd:
                _editCursor = _editBuffer.Length;
                return null;

            case PickerAction.LeaveEditMode:
                _editBuffer = string.Empty;
                _editCursor = 0;
                Mode = PickerMode.Filter;
                return null;

            case PickerAction.SubmitEdited:
                return new PickerOutcome.Exec(_editBuffer);

            case PickerAction.Cancel:
                return new PickerOutcome.Cancelled();

            default:
                return null;
        }
    }

    private void RecomputeFilter()
    {
        _filtered.Clear();
        _scores.Clear();

        var query = _filter;
        // Document order is the contract: results are emitted in AllCommands
        // order regardless of fuzzy score. Source is included in the match
        // target so typing a source token (e.g. "readme") narrows the list
        // to commands from that source.
        for (var i = 0; i < AllCommands.Count; i++)
        {
            var cmd = AllCommands[i];
            var score = FuzzyMatcher.Score(query, $"{cmd.Tag} {cmd.Source} {cmd.Run}");
            if (score.IsMatch)
            {
                _filtered.Add(cmd);
                _scores.Add(score);
            }
        }

        SelectedIndex = 0;
    }
}
