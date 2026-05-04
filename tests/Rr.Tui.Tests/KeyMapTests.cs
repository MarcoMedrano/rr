using Rr.Tui;
using Xunit;

namespace Rr.Tui.Tests;

public class KeyMapTests
{
    private static ConsoleKeyInfo Key(ConsoleKey k, bool ctrl = false, bool shift = false, bool alt = false, char? ch = null)
        => new(ch ?? '\0', k, shift, alt, control: ctrl);

    [Fact]
    public void Filter_EnterNoShift_Submit()
    {
        var (a, p) = KeyMap.Map(Key(ConsoleKey.Enter), PickerMode.Filter);
        Assert.Equal(PickerAction.Submit, a);
        Assert.Null(p);
    }

    [Fact]
    public void Filter_AltC_CopyToClipboard()
    {
        var (a, p) = KeyMap.Map(Key(ConsoleKey.C, alt: true, ch: 'c'), PickerMode.Filter);
        Assert.Equal(PickerAction.CopyToClipboard, a);
        Assert.Null(p);
    }

    [Fact]
    public void Filter_EnterShift_StaysSubmit()
    {
        // Shift+Enter no longer routes to copy — Alt+C is the only copy binding.
        var (a, _) = KeyMap.Map(Key(ConsoleKey.Enter, shift: true), PickerMode.Filter);
        Assert.Equal(PickerAction.Submit, a);
    }

    [Fact]
    public void Filter_CtrlE_EnterEditMode()
    {
        var (a, p) = KeyMap.Map(Key(ConsoleKey.E, ctrl: true), PickerMode.Filter);
        Assert.Equal(PickerAction.EnterEditMode, a);
        Assert.Null(p);
    }

    [Fact]
    public void Filter_CtrlR_Refresh()
    {
        var (a, p) = KeyMap.Map(Key(ConsoleKey.R, ctrl: true), PickerMode.Filter);
        Assert.Equal(PickerAction.Refresh, a);
        Assert.Null(p);
    }

    [Fact]
    public void Filter_CtrlC_Cancel()
    {
        var (a, p) = KeyMap.Map(Key(ConsoleKey.C, ctrl: true), PickerMode.Filter);
        Assert.Equal(PickerAction.Cancel, a);
        Assert.Null(p);
    }

    [Fact]
    public void Filter_Escape_Cancel()
    {
        var (a, p) = KeyMap.Map(Key(ConsoleKey.Escape), PickerMode.Filter);
        Assert.Equal(PickerAction.Cancel, a);
        Assert.Null(p);
    }

    [Fact]
    public void Filter_UpArrow_MoveUp()
    {
        var (a, _) = KeyMap.Map(Key(ConsoleKey.UpArrow), PickerMode.Filter);
        Assert.Equal(PickerAction.MoveUp, a);
    }

    [Fact]
    public void Filter_DownArrow_MoveDown()
    {
        var (a, _) = KeyMap.Map(Key(ConsoleKey.DownArrow), PickerMode.Filter);
        Assert.Equal(PickerAction.MoveDown, a);
    }

    [Fact]
    public void Filter_Backspace_Backspace()
    {
        var (a, _) = KeyMap.Map(Key(ConsoleKey.Backspace), PickerMode.Filter);
        Assert.Equal(PickerAction.Backspace, a);
    }

    [Fact]
    public void Filter_PrintableA_AppendCharA()
    {
        var (a, p) = KeyMap.Map(Key(ConsoleKey.A, ch: 'a'), PickerMode.Filter);
        Assert.Equal(PickerAction.AppendChar, a);
        Assert.Equal('a', p);
    }

    [Fact]
    public void Edit_Enter_SubmitEdited()
    {
        var (a, _) = KeyMap.Map(Key(ConsoleKey.Enter), PickerMode.EditBeforeRun);
        Assert.Equal(PickerAction.SubmitEdited, a);
    }

    [Fact]
    public void Edit_Escape_LeaveEditMode()
    {
        var (a, _) = KeyMap.Map(Key(ConsoleKey.Escape), PickerMode.EditBeforeRun);
        Assert.Equal(PickerAction.LeaveEditMode, a);
    }

    // --- bonus coverage ---

    [Fact]
    public void Filter_PageUp_PageUp()
    {
        var (a, _) = KeyMap.Map(Key(ConsoleKey.PageUp), PickerMode.Filter);
        Assert.Equal(PickerAction.PageUp, a);
    }

    [Fact]
    public void Filter_PageDown_PageDown()
    {
        var (a, _) = KeyMap.Map(Key(ConsoleKey.PageDown), PickerMode.Filter);
        Assert.Equal(PickerAction.PageDown, a);
    }

    [Fact]
    public void Edit_CtrlC_Cancel()
    {
        var (a, _) = KeyMap.Map(Key(ConsoleKey.C, ctrl: true), PickerMode.EditBeforeRun);
        Assert.Equal(PickerAction.Cancel, a);
    }

    [Fact]
    public void Edit_UpArrow_None()
    {
        var (a, _) = KeyMap.Map(Key(ConsoleKey.UpArrow), PickerMode.EditBeforeRun);
        Assert.Equal(PickerAction.None, a);
    }

    [Fact]
    public void Edit_PrintablePlus_AppendChar()
    {
        var (a, p) = KeyMap.Map(Key(ConsoleKey.OemPlus, ch: '+'), PickerMode.EditBeforeRun);
        Assert.Equal(PickerAction.AppendChar, a);
        Assert.Equal('+', p);
    }

    // --- Tab focus switching ---

    [Fact]
    public void Filter_Tab_FocusSource()
    {
        var (a, p) = KeyMap.Map(Key(ConsoleKey.Tab), PickerMode.Filter);
        Assert.Equal(PickerAction.FocusSource, a);
        Assert.Null(p);
    }

    [Fact]
    public void Edit_Tab_FocusSource()
    {
        var (a, p) = KeyMap.Map(Key(ConsoleKey.Tab), PickerMode.EditBeforeRun);
        Assert.Equal(PickerAction.FocusSource, a);
        Assert.Null(p);
    }

    [Fact]
    public void SourceFocus_Tab_FocusFilter()
    {
        var (a, p) = KeyMap.Map(Key(ConsoleKey.Tab), PickerMode.SourceFocus);
        Assert.Equal(PickerAction.FocusFilter, a);
        Assert.Null(p);
    }

    [Fact]
    public void SourceOverlay_Tab_FocusFilter()
    {
        var (a, p) = KeyMap.Map(Key(ConsoleKey.Tab), PickerMode.SourceOverlay);
        Assert.Equal(PickerAction.FocusFilter, a);
        Assert.Null(p);
    }

    // --- Source panel scroll actions ---

    [Fact]
    public void SourceFocus_UpArrow_ScrollSourceUp()
    {
        var (a, p) = KeyMap.Map(Key(ConsoleKey.UpArrow), PickerMode.SourceFocus);
        Assert.Equal(PickerAction.ScrollSourceUp, a);
        Assert.Null(p);
    }

    [Fact]
    public void SourceFocus_DownArrow_ScrollSourceDown()
    {
        var (a, p) = KeyMap.Map(Key(ConsoleKey.DownArrow), PickerMode.SourceFocus);
        Assert.Equal(PickerAction.ScrollSourceDown, a);
        Assert.Null(p);
    }

    [Fact]
    public void SourceOverlay_LeftArrow_ScrollSourceLeft()
    {
        var (a, p) = KeyMap.Map(Key(ConsoleKey.LeftArrow), PickerMode.SourceOverlay);
        Assert.Equal(PickerAction.ScrollSourceLeft, a);
        Assert.Null(p);
    }

    [Fact]
    public void SourceFocus_RightArrow_ScrollSourceRight()
    {
        var (a, p) = KeyMap.Map(Key(ConsoleKey.RightArrow), PickerMode.SourceFocus);
        Assert.Equal(PickerAction.ScrollSourceRight, a);
        Assert.Null(p);
    }

    [Fact]
    public void SourceFocus_PageDown_ScrollSourcePageDown()
    {
        var (a, p) = KeyMap.Map(Key(ConsoleKey.PageDown), PickerMode.SourceFocus);
        Assert.Equal(PickerAction.ScrollSourcePageDown, a);
        Assert.Null(p);
    }

    [Fact]
    public void SourceOverlay_PageUp_ScrollSourcePageUp()
    {
        var (a, p) = KeyMap.Map(Key(ConsoleKey.PageUp), PickerMode.SourceOverlay);
        Assert.Equal(PickerAction.ScrollSourcePageUp, a);
        Assert.Null(p);
    }

    // --- Source panel printable char → FocusFilter with payload ---

    [Fact]
    public void SourceFocus_PrintableA_FocusFilterWithPayload()
    {
        var (a, p) = KeyMap.Map(Key(ConsoleKey.A, ch: 'a'), PickerMode.SourceFocus);
        Assert.Equal(PickerAction.FocusFilter, a);
        Assert.Equal('a', p);
    }

    // --- Existing Filter printable char unchanged ---

    [Fact]
    public void Filter_PrintableA_AppendChar_Unchanged()
    {
        var (a, p) = KeyMap.Map(Key(ConsoleKey.A, ch: 'a'), PickerMode.Filter);
        Assert.Equal(PickerAction.AppendChar, a);
        Assert.Equal('a', p);
    }

    // --- Escape in SourceFocus preserves Cancel ---

    [Fact]
    public void SourceFocus_Escape_Cancel()
    {
        var (a, p) = KeyMap.Map(Key(ConsoleKey.Escape), PickerMode.SourceFocus);
        Assert.Equal(PickerAction.Cancel, a);
        Assert.Null(p);
    }
}
