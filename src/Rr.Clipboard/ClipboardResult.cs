namespace Rr.Clipboard;

/// <summary>
/// Outcome of a <see cref="ClipboardCopier.Copy(string)"/> call.
/// </summary>
/// <param name="Success">True if at least one backend reported success.</param>
/// <param name="Backend">Name of the backend that succeeded, or empty if none did.</param>
/// <param name="Error">Concatenated diagnostic from every attempted backend on failure; null on success.</param>
public readonly record struct ClipboardResult(bool Success, string Backend, string? Error);
