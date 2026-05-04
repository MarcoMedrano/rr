namespace Rr.Core;

public sealed record Command(
    string Run,
    string Tag,
    string Source,
    int Priority = 0,
    int? SourceLine = null);   // 1-based; null = line unknown or inapplicable
