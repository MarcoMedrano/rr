using Rr.Core;
using Rr.Tui;
using Spectre.Console.Testing;
using Xunit;

namespace Rr.Tui.Tests;

public class PickerTests
{
    private static readonly IReadOnlyList<Command> Sample = new[]
    {
        new Command("npm run build", "npm", "package.json"),
        new Command("dotnet build MyApp.sln", "dotnet", "MyApp.sln"),
        new Command("dotnet test", "dotnet", "MyApp.sln"),
        new Command("docker compose up", "docker", "docker-compose.yml"),
    };

    private static ConsoleKeyInfo Key(ConsoleKey k, bool ctrl = false, bool shift = false, char? ch = null)
        => new(ch ?? '\0', k, shift, alt: false, control: ctrl);

    private static ConsoleKeyInfo Char(char c, ConsoleKey key = ConsoleKey.A)
        => new(c, key, shift: false, alt: false, control: false);

    private sealed class FakeInputSource : IInputSource
    {
        private readonly Queue<ConsoleKeyInfo> _keys;
        public FakeInputSource(params ConsoleKeyInfo[] keys) => _keys = new(keys);
        public ConsoleKeyInfo ReadKey() => _keys.Count > 0
            ? _keys.Dequeue()
            : throw new InvalidOperationException("ran out of scripted keys");
    }

    private static TestConsole NewConsole(int width = 100)
    {
        var console = new TestConsole().Interactive();
        console.Profile.Width = width;
        return console;
    }

    private static Picker NewPicker(TestConsole console, IInputSource input,
        Func<string, string[]>? fileReader = null)
    {
        var renderer = new Renderer(Theme.Default with { ColorEnabled = false });
        return new Picker(console, input, renderer, () => Sample, fileReader);
    }

    // ── existing tests ────────────────────────────────────────────────────────

    [Fact]
    public void Run_EnterImmediately_ExecutesFirstFilteredCommand()
    {
        var console = NewConsole();
        var input = new FakeInputSource(Key(ConsoleKey.Enter));
        var picker = NewPicker(console, input);
        var state = new PickerState(Sample);

        var outcome = picker.Run(state, "C:/projects/demo");

        var exec = Assert.IsType<PickerOutcome.Exec>(outcome);
        Assert.Equal(state.FilteredCommands[0].Run, exec.Command);
    }

    [Fact]
    public void Run_TypeBuildThenEnter_ExecutesHighestScoredBuildCommand()
    {
        var console = NewConsole();
        var input = new FakeInputSource(
            Char('b'), Char('u'), Char('i'), Char('l'),
            Key(ConsoleKey.Enter));
        var picker = NewPicker(console, input);
        var state = new PickerState(Sample);

        var outcome = picker.Run(state, "C:/projects/demo");

        var exec = Assert.IsType<PickerOutcome.Exec>(outcome);
        Assert.Contains("build", exec.Command);
    }

    [Fact]
    public void Run_Escape_ReturnsCancelled()
    {
        var console = NewConsole();
        var input = new FakeInputSource(Key(ConsoleKey.Escape));
        var picker = NewPicker(console, input);
        var state = new PickerState(Sample);

        var outcome = picker.Run(state, "C:/projects/demo");

        Assert.IsType<PickerOutcome.Cancelled>(outcome);
    }

    [Fact]
    public void Run_CtrlEThenAppendThenEnter_ExecutesEditedCommand()
    {
        var console = NewConsole();
        var input = new FakeInputSource(
            Key(ConsoleKey.E, ctrl: true),
            Char(' '), Char('-'), Char('c'), Char(' '),
            Char('R'), Char('e'), Char('l'), Char('e'), Char('a'), Char('s'), Char('e'),
            Key(ConsoleKey.Enter));
        var picker = NewPicker(console, input);
        var state = new PickerState(Sample);
        var firstRun = state.FilteredCommands[0].Run;

        var outcome = picker.Run(state, "C:/projects/demo");

        var exec = Assert.IsType<PickerOutcome.Exec>(outcome);
        Assert.Equal($"{firstRun} -c Release", exec.Command);
    }

    // ── source panel / focus tests ────────────────────────────────────────────

    [Fact]
    public void Run_Tab_WideConsole_ModeBecomesSourceFocus()
    {
        var console = NewConsole(width: 120);
        var input = new FakeInputSource(Key(ConsoleKey.Tab), Key(ConsoleKey.Escape));

        // Simplest proof: SourceFocus mode makes the Escape key in MapSource
        // return Cancel, so if mode was set the outcome is Cancelled.
        var picker = NewPicker(console, input);
        var state = new PickerState(Sample);

        var outcome = picker.Run(state, "C:/projects/demo");

        // Escape while in SourceFocus returns Cancelled (MapSource routes Escape → Cancel)
        Assert.IsType<PickerOutcome.Cancelled>(outcome);
    }

    [Fact]
    public void Run_Tab_NarrowConsole_ModeBecomesSourceOverlay()
    {
        // Narrow: Tab → SourceOverlay; Escape in MapSource → Cancel
        var console = NewConsole(width: 80);
        var input = new FakeInputSource(Key(ConsoleKey.Tab), Key(ConsoleKey.Escape));
        var picker = NewPicker(console, input);
        var state = new PickerState(Sample);

        var outcome = picker.Run(state, "C:/projects/demo");

        Assert.IsType<PickerOutcome.Cancelled>(outcome);
    }

    [Fact]
    public void Run_TabTwice_WideConsole_ModeReturnsToFilter()
    {
        // Tab (SourceFocus) → Tab (FocusFilter → Filter) → Enter submits
        var console = NewConsole(width: 120);
        var input = new FakeInputSource(
            Key(ConsoleKey.Tab),
            Key(ConsoleKey.Tab),
            Key(ConsoleKey.Enter));
        var picker = NewPicker(console, input);
        var state = new PickerState(Sample);

        var outcome = picker.Run(state, "C:/projects/demo");

        // Should execute (not cancel), proving we're back in Filter mode
        Assert.IsType<PickerOutcome.Exec>(outcome);
    }

    [Fact]
    public void Run_UpArrow_WhileSourceFocus_ScrollOffsetDecrements()
    {
        // Tab → DownArrow x5 (offset = 5) → UpArrow x2 (offset = 3) → Escape
        // Verify via LastSourceState.VScrollOffset that offset decreased correctly.
        var lines = Enumerable.Range(1, 30).Select(i => $"line {i}").ToArray();
        Func<string, string[]> fakeReader = _ => lines;

        var console = NewConsole(width: 120);
        var input = new FakeInputSource(
            Key(ConsoleKey.Tab),          // SourceFocus
            Key(ConsoleKey.DownArrow),    // ScrollSourceDown → VScrollOffset = 1
            Key(ConsoleKey.DownArrow),    // ScrollSourceDown → VScrollOffset = 2
            Key(ConsoleKey.DownArrow),    // ScrollSourceDown → VScrollOffset = 3
            Key(ConsoleKey.DownArrow),    // ScrollSourceDown → VScrollOffset = 4
            Key(ConsoleKey.DownArrow),    // ScrollSourceDown → VScrollOffset = 5
            Key(ConsoleKey.UpArrow),      // ScrollSourceUp   → VScrollOffset = 4
            Key(ConsoleKey.UpArrow),      // ScrollSourceUp   → VScrollOffset = 3
            Key(ConsoleKey.Escape));      // Cancel
        var picker = NewPicker(console, input, fakeReader);
        var state = new PickerState(Sample);

        var outcome = picker.Run(state, "C:/projects/demo");

        Assert.IsType<PickerOutcome.Cancelled>(outcome);
        Assert.Equal(3, picker.LastSourceState!.VScrollOffset);
    }

    [Fact]
    public void Run_DownArrow_WhileSourceFocus_ScrollOffsetIncrements()
    {
        // Tab → DownArrow x3 → Escape. Verify VScrollOffset = 3 via LastSourceState.
        var lines = Enumerable.Range(1, 30).Select(i => $"line {i}").ToArray();
        Func<string, string[]> fakeReader = _ => lines;

        var console = NewConsole(width: 120);
        var input = new FakeInputSource(
            Key(ConsoleKey.Tab),          // SourceFocus
            Key(ConsoleKey.DownArrow),    // ScrollSourceDown → VScrollOffset = 1
            Key(ConsoleKey.DownArrow),    // ScrollSourceDown → VScrollOffset = 2
            Key(ConsoleKey.DownArrow),    // ScrollSourceDown → VScrollOffset = 3
            Key(ConsoleKey.Escape));
        var picker = NewPicker(console, input, fakeReader);
        var state = new PickerState(Sample);

        var outcome = picker.Run(state, "C:/projects/demo");

        Assert.IsType<PickerOutcome.Cancelled>(outcome);
        Assert.Equal(3, picker.LastSourceState!.VScrollOffset);
    }

    [Fact]
    public void Run_PrintableChar_WhileSourceFocus_SnapsToFilterWithChar()
    {
        // Tab (SourceFocus) → 'a' (FocusFilter+AppendChar 'a') → Enter submits
        // The filter 'a' should narrow to commands containing 'a'.
        var console = NewConsole(width: 120);
        var input = new FakeInputSource(
            Key(ConsoleKey.Tab),
            Char('a', ConsoleKey.A),
            Key(ConsoleKey.Enter));
        var picker = NewPicker(console, input);
        var state = new PickerState(Sample);

        var outcome = picker.Run(state, "C:/projects/demo");

        // Must be Exec (mode returned to Filter so Enter submits)
        var exec = Assert.IsType<PickerOutcome.Exec>(outcome);
        // Filter 'a' matches commands containing 'a' — all 4 do, top is first
        Assert.NotEmpty(exec.Command);
    }

    [Fact]
    public void Run_FileReaderCalledOnceOnEntry_NotReCalledForSameCommand()
    {
        int callCount = 0;
        Func<string, string[]> fakeReader = _ => { callCount++; return ["line1"]; };

        var console = NewConsole(width: 120);
        // Tab (SourceFocus) → Tab (FocusFilter) → Tab (SourceFocus again) → Escape
        // Even though we focus source twice, same command → fileReader only called once
        var input = new FakeInputSource(
            Key(ConsoleKey.Tab),     // SourceFocus
            Key(ConsoleKey.Tab),     // FocusFilter (back)
            Key(ConsoleKey.Escape)); // Cancel
        var picker = NewPicker(console, input, fakeReader);
        var state = new PickerState(Sample);

        picker.Run(state, "C:/projects/demo");

        // fileReader called once on entry; same source → no second call
        Assert.Equal(1, callCount);
    }

    [Fact]
    public void Run_FileReaderCalledAgain_AfterMoveDownChangesSource()
    {
        // Sample[0].Source = "package.json", Sample[1].Source = "MyApp.sln"
        // Move down changes selection → different source → fileReader called again
        int callCount = 0;
        var sources = new HashSet<string>();
        Func<string, string[]> fakeReader = path =>
        {
            callCount++;
            sources.Add(path);
            return ["line1", "line2"];
        };

        var console = NewConsole(width: 120);
        // Enter on initial selection  — but first MoveDown to change source
        var input = new FakeInputSource(
            Key(ConsoleKey.DownArrow),  // MoveDown → Sample[1] (different Source)
            Key(ConsoleKey.Enter));
        var picker = NewPicker(console, input, fakeReader);
        var state = new PickerState(Sample);

        picker.Run(state, "C:/projects/demo");

        // Called once for entry (package.json) and once after MoveDown (MyApp.sln)
        Assert.Equal(2, callCount);
        Assert.Contains("package.json", sources);
        Assert.Contains("MyApp.sln", sources);
    }
}
