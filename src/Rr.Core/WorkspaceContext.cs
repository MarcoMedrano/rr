namespace Rr.Core;

public sealed record WorkspaceContext(
    string Cwd,
    IReadOnlyList<FileEntry> Files,
    RrConfig Config);
