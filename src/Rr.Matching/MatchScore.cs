namespace Rr.Matching;

/// <summary>
/// Result of a fuzzy match attempt: a numeric score and the matched character positions in the target.
/// </summary>
public readonly record struct MatchScore(int Value, IReadOnlyList<int> Positions)
{
    /// <summary>
    /// Sentinel returned when the query is not a subsequence of the target.
    /// Use <see cref="IsMatch"/> to check rather than comparing instances directly.
    /// </summary>
    public static MatchScore None { get; } = new(int.MinValue, Array.Empty<int>());

    /// <summary>
    /// True when this score represents a real match (i.e., not the <see cref="None"/> sentinel).
    /// </summary>
    public bool IsMatch => Value > int.MinValue;
}
