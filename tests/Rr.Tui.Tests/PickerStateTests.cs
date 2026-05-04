using Rr.Core;
using Rr.Tui;
using Xunit;

namespace Rr.Tui.Tests;

public class PickerStateTests
{
    private static IReadOnlyList<Command> SampleCommands() => new List<Command>
    {
        new("npm run build", "npm", "package.json"),
        new("npm run test", "npm", "package.json"),
        new("dotnet build", "dotnet", "Rr.sln"),
        new("dotnet test", "dotnet", "Rr.sln"),
        new("docker compose up", "docker", "docker-compose.yml"),
    };

    [Fact]
    public void Construct_WithFiveCommands_InitialState()
    {
        var state = new PickerState(SampleCommands());

        Assert.Equal(5, state.FilteredCommands.Count);
        Assert.Equal(5, state.FilteredScores.Count);
        Assert.Equal(0, state.SelectedIndex);
        Assert.Equal("", state.Filter);
        Assert.Equal("", state.EditBuffer);
        Assert.Equal(PickerMode.Filter, state.Mode);
    }

    [Fact]
    public void AppendChar_TypesNp_FiltersAndResetsIndex()
    {
        var state = new PickerState(SampleCommands());
        state.Apply(PickerAction.MoveDown, null);
        Assert.Equal(1, state.SelectedIndex);

        var r1 = state.Apply(PickerAction.AppendChar, 'n');
        var r2 = state.Apply(PickerAction.AppendChar, 'p');

        Assert.Null(r1);
        Assert.Null(r2);
        Assert.Equal("np", state.Filter);
        Assert.Equal(0, state.SelectedIndex);
        Assert.NotEmpty(state.FilteredCommands);
        Assert.All(state.FilteredCommands, c =>
            Assert.Contains("np", $"{c.Tag} {c.Run}", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Backspace_FromEmptyFilter_IsNoOp()
    {
        var state = new PickerState(SampleCommands());

        var result = state.Apply(PickerAction.Backspace, null);

        Assert.Null(result);
        Assert.Equal("", state.Filter);
        Assert.Equal(5, state.FilteredCommands.Count);
    }

    [Fact]
    public void MoveDown_PastEnd_ClampsAtCountMinusOne()
    {
        var state = new PickerState(SampleCommands());

        for (var i = 0; i < 50; i++)
        {
            state.Apply(PickerAction.MoveDown, null);
        }

        Assert.Equal(state.FilteredCommands.Count - 1, state.SelectedIndex);
    }

    [Fact]
    public void MoveUp_FromZero_ClampsAtZero()
    {
        var state = new PickerState(SampleCommands());

        var result = state.Apply(PickerAction.MoveUp, null);

        Assert.Null(result);
        Assert.Equal(0, state.SelectedIndex);
    }

    [Fact]
    public void Submit_WithResults_ReturnsExecOfSelected()
    {
        var state = new PickerState(SampleCommands());
        state.Apply(PickerAction.MoveDown, null);
        var selected = state.FilteredCommands[state.SelectedIndex];

        var result = state.Apply(PickerAction.Submit, null);

        var exec = Assert.IsType<PickerOutcome.Exec>(result);
        Assert.Equal(selected.Run, exec.Command);
    }

    [Fact]
    public void Submit_WithEmptyResults_ReturnsCancelled()
    {
        var state = new PickerState(SampleCommands());
        foreach (var c in "zzzzzzzzz")
        {
            state.Apply(PickerAction.AppendChar, c);
        }
        Assert.Empty(state.FilteredCommands);

        var result = state.Apply(PickerAction.Submit, null);

        Assert.IsType<PickerOutcome.Cancelled>(result);
    }

    [Fact]
    public void CopyToClipboard_WithResults_ReturnsCopyOfSelected()
    {
        var state = new PickerState(SampleCommands());
        var selected = state.FilteredCommands[0];

        var result = state.Apply(PickerAction.CopyToClipboard, null);

        var copy = Assert.IsType<PickerOutcome.Copy>(result);
        Assert.Equal(selected.Run, copy.Command);
    }

    [Fact]
    public void EnterEditMode_PrefillsBufferAndChangesMode()
    {
        var state = new PickerState(SampleCommands());
        state.Apply(PickerAction.MoveDown, null);
        state.Apply(PickerAction.MoveDown, null);
        var selectedRun = state.FilteredCommands[state.SelectedIndex].Run;

        var result = state.Apply(PickerAction.EnterEditMode, null);

        Assert.Null(result);
        Assert.Equal(PickerMode.EditBeforeRun, state.Mode);
        Assert.Equal(selectedRun, state.EditBuffer);

        foreach (var c in " -c Release")
        {
            state.Apply(PickerAction.AppendChar, c);
        }

        Assert.Equal(selectedRun + " -c Release", state.EditBuffer);
        Assert.EndsWith(" -c Release", state.EditBuffer);
        Assert.Equal(PickerMode.EditBeforeRun, state.Mode);
    }

    [Fact]
    public void SubmitEdited_ReturnsExecOfEditBufferNeverCopy()
    {
        var state = new PickerState(SampleCommands());
        state.Apply(PickerAction.EnterEditMode, null);
        foreach (var c in " --extra")
        {
            state.Apply(PickerAction.AppendChar, c);
        }
        var expected = state.EditBuffer;

        var result = state.Apply(PickerAction.SubmitEdited, null);

        var exec = Assert.IsType<PickerOutcome.Exec>(result);
        Assert.IsNotType<PickerOutcome.Copy>(result);
        Assert.Equal(expected, exec.Command);
    }

    [Fact]
    public void LeaveEditMode_ResetsBufferAndMode_ReturnsNull()
    {
        var state = new PickerState(SampleCommands());
        state.Apply(PickerAction.EnterEditMode, null);
        state.Apply(PickerAction.AppendChar, 'x');

        var result = state.Apply(PickerAction.LeaveEditMode, null);

        Assert.Null(result);
        Assert.Equal("", state.EditBuffer);
        Assert.Equal(PickerMode.Filter, state.Mode);
    }

    [Fact]
    public void Cancel_InAnyMode_ReturnsCancelled()
    {
        var stateA = new PickerState(SampleCommands());
        var resultA = stateA.Apply(PickerAction.Cancel, null);
        Assert.IsType<PickerOutcome.Cancelled>(resultA);

        var stateB = new PickerState(SampleCommands());
        stateB.Apply(PickerAction.EnterEditMode, null);
        var resultB = stateB.Apply(PickerAction.Cancel, null);
        Assert.IsType<PickerOutcome.Cancelled>(resultB);
    }

    [Fact]
    public void PageDown_PastEnd_ClampsAtCountMinusOne()
    {
        var state = new PickerState(SampleCommands());

        state.Apply(PickerAction.PageDown, null);

        Assert.Equal(state.FilteredCommands.Count - 1, state.SelectedIndex);
    }

    [Fact]
    public void AppendChar_NullPayload_Throws()
    {
        var state = new PickerState(SampleCommands());

        Assert.Throws<ArgumentException>(() => state.Apply(PickerAction.AppendChar, null));
    }

    [Fact]
    public void Constructor_NullCommands_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new PickerState(null!));
    }

    [Fact]
    public void AppendChar_TypingSourceToken_FiltersToCommandsFromThatSource()
    {
        // The match target now includes Source, so typing a source-derived
        // token narrows the visible list to commands from that source.
        var commands = new[]
        {
            new Command("npm run build", "npm", "package.json:scripts.build"),
            new Command("docker compose up", "docker", "compose.yml"),
            new Command("npm install", "npm", "package.json"),
        };
        var state = new PickerState(commands);
        state.Apply(PickerAction.AppendChar, 'p');
        state.Apply(PickerAction.AppendChar, 'k');
        state.Apply(PickerAction.AppendChar, 'g');  // "pkg" -> fuzzy matches "package.json"

        Assert.All(state.FilteredCommands, c => Assert.Equal("npm", c.Tag));
        Assert.DoesNotContain(state.FilteredCommands, c => c.Tag == "docker");
    }

    [Fact]
    public void RecomputeFilter_PreservesAllCommandsOrder_RegardlessOfScore()
    {
        // Document order is the only sort key. A higher-scoring later command
        // must NOT bubble above an earlier weaker match.
        var commands = new[]
        {
            new Command("alpha-zzz", "tag", "src"),    // index 0, weak match for "a"
            new Command("aaaa", "tag", "src"),         // index 1, strong match for "a"
        };
        var state = new PickerState(commands);
        state.Apply(PickerAction.AppendChar, 'a');

        Assert.Equal(2, state.FilteredCommands.Count);
        Assert.Equal("alpha-zzz", state.FilteredCommands[0].Run);
        Assert.Equal("aaaa", state.FilteredCommands[1].Run);
    }

    [Fact]
    public void RecomputeFilter_TiedScores_PreservesOriginalOrder()
    {
        // Two commands identical except for Source — any non-empty filter that
        // matches will produce the same fuzzy score, leaving original index as tiebreak.
        var commands = new List<Command>
        {
            new("npm test", "npm", "package.json:scripts.test"), // index 0
            new("npm test", "npm", "package.json:scripts.spec"), // index 1
        };
        var state = new PickerState(commands);
        state.Apply(PickerAction.AppendChar, 'n');
        state.Apply(PickerAction.AppendChar, 'p');
        state.Apply(PickerAction.AppendChar, 'm');

        Assert.Equal(2, state.FilteredCommands.Count);
        // Original-index tiebreak: command #0 (test) comes before command #1 (spec).
        Assert.Equal("package.json:scripts.test", state.FilteredCommands[0].Source);
        Assert.Equal("package.json:scripts.spec", state.FilteredCommands[1].Source);
    }

    [Fact]
    public void Command_SourceLine_DefaultsToNull()
    {
        var cmd = new Command("npm run build", "npm", "package.json");

        Assert.Null(cmd.SourceLine);
    }

    [Fact]
    public void Command_SourceLine_ExplicitValue_RoundTrips()
    {
        var cmd = new Command("npm run build", "npm", "package.json", SourceLine: 42);

        Assert.Equal(42, cmd.SourceLine);
    }

    [Fact]
    public void Command_SourceLine_WithPriority_RoundTrips()
    {
        var cmd = new Command("dotnet build", "dotnet", "Rr.sln", Priority: 9, SourceLine: 7);

        Assert.Equal(9, cmd.Priority);
        Assert.Equal(7, cmd.SourceLine);
    }

    [Fact]
    public void PickerMode_HasSourceFocusAndSourceOverlay()
    {
        _ = PickerMode.SourceFocus;
        _ = PickerMode.SourceOverlay;
    }
}
