namespace Rr.Tui;

/// <summary>
/// User action fed into <see cref="PickerState.Apply"/>. The orchestrator
/// translates raw key events into one of these.
/// </summary>
public enum PickerAction
{
    None,
    AppendChar,
    Backspace,
    MoveUp,
    MoveDown,
    PageUp,
    PageDown,
    Submit,
    CopyToClipboard,
    EnterEditMode,
    LeaveEditMode,
    SubmitEdited,
    /// <summary>
    /// Re-scan the workspace. <see cref="PickerState"/> handles this as a no-op — the orchestrator
    /// (e.g., <c>Picker</c> in Task 5) is responsible for reloading commands and constructing a new
    /// <see cref="PickerState"/> with the fresh list, preserving the user's filter text.
    /// </summary>
    Refresh,
    Cancel,
    ScrollSourceUp,
    ScrollSourceDown,
    ScrollSourceLeft,
    ScrollSourceRight,
    ScrollSourcePageUp,
    ScrollSourcePageDown,
    /// <summary>Tab in Filter/EditBeforeRun → moves keyboard focus to the source panel.</summary>
    FocusSource,
    /// <summary>Tab in SourceFocus/SourceOverlay, or printable char while source focused → snaps focus back to filter.</summary>
    FocusFilter,
    /// <summary>Move caret one column left in <see cref="PickerMode.EditBeforeRun"/>.</summary>
    EditCaretLeft,
    /// <summary>Move caret one column right in <see cref="PickerMode.EditBeforeRun"/>.</summary>
    EditCaretRight,
    /// <summary>Move caret to start of buffer in <see cref="PickerMode.EditBeforeRun"/>.</summary>
    EditCaretHome,
    /// <summary>Move caret to end of buffer in <see cref="PickerMode.EditBeforeRun"/>.</summary>
    EditCaretEnd,
    /// <summary>Forward-delete the char under the caret in <see cref="PickerMode.EditBeforeRun"/>.</summary>
    EditDelete,
}

/// <summary>
/// Picker UI mode. The picker starts in <see cref="Filter"/>; Ctrl+E switches
/// to <see cref="EditBeforeRun"/> for free-form command editing.
/// </summary>
public enum PickerMode
{
    Filter,
    EditBeforeRun,
    SourceFocus,    // panel 2 has keyboard focus (wide terminal ≥ 120 cols)
    SourceOverlay,  // panel 2 is full-width overlay (narrow terminal < 120 cols)
}
