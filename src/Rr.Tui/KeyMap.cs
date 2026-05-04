namespace Rr.Tui;

/// <summary>
/// Pure mapping from <see cref="ConsoleKeyInfo"/> + <see cref="PickerMode"/>
/// to a <see cref="PickerAction"/> (and optional char payload for AppendChar).
/// No state, no I/O.
/// </summary>
public static class KeyMap
{
    public static (PickerAction Action, char? Payload) Map(ConsoleKeyInfo key, PickerMode mode)
        => mode switch
        {
            PickerMode.Filter       => MapFilter(key),
            PickerMode.EditBeforeRun => MapEdit(key),
            _                       => MapSource(key),
        };

    private static (PickerAction, char?) MapFilter(ConsoleKeyInfo key)
    {
        var ctrl = (key.Modifiers & ConsoleModifiers.Control) != 0;
        var alt = (key.Modifiers & ConsoleModifiers.Alt) != 0;

        switch (key.Key)
        {
            case ConsoleKey.Enter:
                return (PickerAction.Submit, null);
            case ConsoleKey.Escape:
                return (PickerAction.Cancel, null);
            case ConsoleKey.Tab:
                return (PickerAction.FocusSource, null);
            case ConsoleKey.UpArrow:
                return (PickerAction.MoveUp, null);
            case ConsoleKey.DownArrow:
                return (PickerAction.MoveDown, null);
            case ConsoleKey.PageUp:
                return (PickerAction.PageUp, null);
            case ConsoleKey.PageDown:
                return (PickerAction.PageDown, null);
            case ConsoleKey.Backspace:
                return (PickerAction.Backspace, null);
        }

        if (alt && key.Key == ConsoleKey.C)
        {
            return (PickerAction.CopyToClipboard, null);
        }

        if (ctrl)
        {
            switch (key.Key)
            {
                case ConsoleKey.E: return (PickerAction.EnterEditMode, null);
                case ConsoleKey.R: return (PickerAction.Refresh, null);
                case ConsoleKey.C: return (PickerAction.Cancel, null);
                default: return (PickerAction.None, null);
            }
        }

        return IsPrintable(key.KeyChar)
            ? (PickerAction.AppendChar, key.KeyChar)
            : (PickerAction.None, null);
    }

    private static (PickerAction, char?) MapEdit(ConsoleKeyInfo key)
    {
        var ctrl = (key.Modifiers & ConsoleModifiers.Control) != 0;

        switch (key.Key)
        {
            case ConsoleKey.Enter:
                return (PickerAction.SubmitEdited, null);
            case ConsoleKey.Escape:
                return (PickerAction.LeaveEditMode, null);
            case ConsoleKey.Tab:
                return (PickerAction.FocusSource, null);
            case ConsoleKey.Backspace:
                return (PickerAction.Backspace, null);
            case ConsoleKey.Delete:
                return (PickerAction.EditDelete, null);
            case ConsoleKey.LeftArrow:
                return (PickerAction.EditCaretLeft, null);
            case ConsoleKey.RightArrow:
                return (PickerAction.EditCaretRight, null);
            case ConsoleKey.Home:
                return (PickerAction.EditCaretHome, null);
            case ConsoleKey.End:
                return (PickerAction.EditCaretEnd, null);
        }

        if (ctrl && key.Key == ConsoleKey.C)
        {
            return (PickerAction.Cancel, null);
        }

        if (ctrl)
        {
            return (PickerAction.None, null);
        }

        return IsPrintable(key.KeyChar)
            ? (PickerAction.AppendChar, key.KeyChar)
            : (PickerAction.None, null);
    }

    private static (PickerAction, char?) MapSource(ConsoleKeyInfo key)
    {
        var ctrl = (key.Modifiers & ConsoleModifiers.Control) != 0;

        switch (key.Key)
        {
            case ConsoleKey.Tab:
                return (PickerAction.FocusFilter, null);
            case ConsoleKey.Escape:
                return (PickerAction.Cancel, null);
            case ConsoleKey.UpArrow:
                return (PickerAction.ScrollSourceUp, null);
            case ConsoleKey.DownArrow:
                return (PickerAction.ScrollSourceDown, null);
            case ConsoleKey.LeftArrow:
                return (PickerAction.ScrollSourceLeft, null);
            case ConsoleKey.RightArrow:
                return (PickerAction.ScrollSourceRight, null);
            case ConsoleKey.PageUp:
                return (PickerAction.ScrollSourcePageUp, null);
            case ConsoleKey.PageDown:
                return (PickerAction.ScrollSourcePageDown, null);
        }

        if (ctrl && key.Key == ConsoleKey.C)
        {
            return (PickerAction.Cancel, null);
        }

        if (ctrl)
        {
            return (PickerAction.None, null);
        }

        return IsPrintable(key.KeyChar)
            ? (PickerAction.FocusFilter, key.KeyChar)
            : (PickerAction.None, null);
    }

    private static bool IsPrintable(char ch) => ch != '\0' && !char.IsControl(ch);
}
