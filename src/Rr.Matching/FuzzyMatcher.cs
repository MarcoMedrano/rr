namespace Rr.Matching;

/// <summary>
/// Pure, allocation-light fuzzy subsequence scorer used to rank picker candidates.
/// </summary>
public static class FuzzyMatcher
{
    private const int StartOfTargetBonus = 16;
    private const int WordBoundaryBonus = 12;
    private const int ConsecutiveBonus = 8;
    private const int DefaultBonus = 1;
    private const int MaxGapPenalty = -50;

    /// <summary>
    /// Score how well <paramref name="query"/> matches <paramref name="target"/> as a case-insensitive subsequence.
    /// Returns <see cref="MatchScore.None"/> when no subsequence match exists.
    /// An empty <paramref name="query"/> is a universal accept with neutral score 0 and no positions.
    /// </summary>
    public static MatchScore Score(string query, string target)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(target);

        if (query.Length == 0)
        {
            return new MatchScore(0, Array.Empty<int>());
        }

        var queryChars = query.AsSpan();
        var targetChars = target.AsSpan();

        var positions = new List<int>(queryChars.Length);
        var score = 0;
        var gapPenalty = 0;
        var previousMatchIndex = -1;
        var targetCursor = 0;

        for (var q = 0; q < queryChars.Length; q++)
        {
            var queryLower = char.ToLowerInvariant(queryChars[q]);
            var matchedAt = FindNext(targetChars, queryLower, targetCursor);
            if (matchedAt < 0)
            {
                return MatchScore.None;
            }

            score += BonusFor(targetChars, matchedAt, previousMatchIndex);

            if (previousMatchIndex >= 0)
            {
                gapPenalty -= matchedAt - previousMatchIndex - 1;
            }

            positions.Add(matchedAt);
            previousMatchIndex = matchedAt;
            targetCursor = matchedAt + 1;
        }

        if (gapPenalty < MaxGapPenalty)
        {
            gapPenalty = MaxGapPenalty;
        }

        return new MatchScore(score + gapPenalty, positions);
    }

    private static int FindNext(ReadOnlySpan<char> target, char queryLower, int from)
    {
        for (var i = from; i < target.Length; i++)
        {
            if (char.ToLowerInvariant(target[i]) == queryLower)
            {
                return i;
            }
        }
        return -1;
    }

    private static int BonusFor(ReadOnlySpan<char> target, int index, int previousMatchIndex)
    {
        if (index == 0)
        {
            return StartOfTargetBonus;
        }
        if (IsWordBoundaryChar(target[index - 1]))
        {
            return WordBoundaryBonus;
        }
        if (previousMatchIndex >= 0 && index == previousMatchIndex + 1)
        {
            return ConsecutiveBonus;
        }
        return DefaultBonus;
    }

    private static bool IsWordBoundaryChar(char ch) =>
        char.IsWhiteSpace(ch) || ch is '/' or '\\' or '-' or '_' or '.' or ':';
}
