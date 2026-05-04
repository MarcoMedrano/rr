namespace Rr.Core;

public sealed record FileEntry(
    string Name,
    string FullPath,
    long Size,
    bool IsDirectory);
