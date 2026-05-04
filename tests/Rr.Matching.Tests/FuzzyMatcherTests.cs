using Rr.Matching;
using Xunit;

namespace Rr.Matching.Tests;

public class FuzzyMatcherTests
{
    [Fact]
    public void empty_query_returns_neutral_match_for_any_target()
    {
        var result = FuzzyMatcher.Score(string.Empty, "npm run build");

        Assert.True(result.IsMatch);
        Assert.Equal(0, result.Value);
        Assert.Empty(result.Positions);
    }

    [Fact]
    public void exact_substring_at_start_matches_with_consecutive_bonus()
    {
        var result = FuzzyMatcher.Score("npm", "npm run build");

        Assert.True(result.IsMatch);
        Assert.Equal(new[] { 0, 1, 2 }, result.Positions);
        // 16 (start) + 8 (consecutive) + 8 (consecutive) = 32, no gap penalty.
        Assert.Equal(32, result.Value);
    }

    [Fact]
    public void word_boundary_after_space_grants_word_boundary_bonus()
    {
        var result = FuzzyMatcher.Score("run", "npm run build");

        Assert.True(result.IsMatch);
        Assert.Equal(new[] { 4, 5, 6 }, result.Positions);
        // 12 (word-boundary 'r' after ' ') + 8 + 8 = 28; gap before first match doesn't count.
        Assert.Equal(28, result.Value);
    }

    [Fact]
    public void subsequence_with_gaps_matches_and_applies_gap_penalty()
    {
        var result = FuzzyMatcher.Score("nrb", "npm run build");

        Assert.True(result.IsMatch);
        Assert.Equal(new[] { 0, 4, 8 }, result.Positions);
        // 16 (start) + 12 (word-boundary r) + 12 (word-boundary b) - 3 - 3 = 34.
        Assert.Equal(34, result.Value);
    }

    [Fact]
    public void non_subsequence_returns_none()
    {
        var result = FuzzyMatcher.Score("xyz", "npm run build");

        Assert.False(result.IsMatch);
        Assert.Equal(MatchScore.None, result);
    }

    [Fact]
    public void match_is_case_insensitive()
    {
        var lower = FuzzyMatcher.Score("npm", "npm run build");
        var upper = FuzzyMatcher.Score("NPM", "npm run build");

        Assert.True(upper.IsMatch);
        Assert.Equal(lower.Value, upper.Value);
        Assert.Equal(lower.Positions, upper.Positions);
    }

    [Fact]
    public void mixed_case_target_still_matches_lowercase_query()
    {
        var result = FuzzyMatcher.Score("npm", "NpM Run BUILD");

        Assert.True(result.IsMatch);
        Assert.Equal(new[] { 0, 1, 2 }, result.Positions);
    }

    [Fact]
    public void consecutive_run_after_word_boundary_uses_word_then_consecutive_bonuses()
    {
        var result = FuzzyMatcher.Score("ru", "npm run build");

        Assert.True(result.IsMatch);
        Assert.Equal(new[] { 4, 5 }, result.Positions);
        // 12 (word-boundary r) + 8 (consecutive u) = 20.
        Assert.Equal(20, result.Value);
    }

    [Fact]
    public void start_anchored_match_outranks_buried_match()
    {
        var anchored = FuzzyMatcher.Score("npmb", "npm run build");
        var buried = FuzzyMatcher.Score("npmb", "open node-pmod barge");

        Assert.True(anchored.IsMatch);
        Assert.True(buried.IsMatch);
        Assert.True(anchored.Value > buried.Value);
    }

    [Fact]
    public void greedy_picks_earliest_qualifying_char()
    {
        var result = FuzzyMatcher.Score("ab", "aabb");

        Assert.True(result.IsMatch);
        Assert.Equal(new[] { 0, 2 }, result.Positions);
    }

    [Fact]
    public void gap_penalty_is_capped_at_minus_fifty()
    {
        // 'a' at 0, 'z' at 100. Raw gap = 99, capped to -50.
        var target = "a" + new string('-', 99) + "z";
        var result = FuzzyMatcher.Score("az", target);

        Assert.True(result.IsMatch);
        // 16 (start a) + 1 (default z, preceded by '-' which IS a word-boundary char... so 12 instead).
        // Actually '-' is in IsWordBoundaryChar => z gets +12 word-boundary bonus.
        // 16 + 12 - 50 (capped) = -22.
        Assert.Equal(-22, result.Value);
    }

    [Fact]
    public void word_boundary_after_path_separators_is_recognized()
    {
        var result = FuzzyMatcher.Score("rb", "a/run.build");

        Assert.True(result.IsMatch);
        // r at 2 (after '/'), b at 6 (after '.').
        Assert.Equal(new[] { 2, 6 }, result.Positions);
        // 12 (word-boundary r after '/') + 12 (word-boundary b after '.') - 3 (gap) = 21.
        Assert.Equal(21, result.Value);
    }

    [Fact]
    public void score_throws_when_query_is_null()
    {
        Assert.Throws<ArgumentNullException>(() => FuzzyMatcher.Score(null!, "x"));
    }

    [Fact]
    public void score_throws_when_target_is_null()
    {
        Assert.Throws<ArgumentNullException>(() => FuzzyMatcher.Score("x", null!));
    }

    [Fact]
    public void empty_query_against_empty_target_is_universal_accept()
    {
        var result = FuzzyMatcher.Score(string.Empty, string.Empty);

        Assert.True(result.IsMatch);
        Assert.Equal(0, result.Value);
        Assert.Empty(result.Positions);
    }
}
