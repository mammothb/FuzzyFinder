using FuzzyFinder.Internal;

namespace FuzzyFinder;

/// <summary>
/// Matches a pattern against a text.
/// </summary>
public static class FuzzyMatcher
{
    /// <summary>
    /// Matches a pattern against a text and returns the score and the matched
    /// positions.
    /// </summary>
    /// <param name="text">The text to match against.</param>
    /// <param name="pattern">The pattern to match.</param>
    /// <param name="options">Matching options, or <see langword="null"/> for the defaults.</param>
    public static MatchResult Match(string text, string pattern, FuzzyOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(pattern);

        FuzzyOptions effective = options ?? new FuzzyOptions();

        if (effective.Mode != FuzzyMode.Fuzzy)
        {
            throw new NotSupportedException(
                $"Only {FuzzyMode.Fuzzy} mode is supported; {effective.Mode} is not implemented yet."
            );
        }

        MatchOptions resolved = MatchOptions.Resolve(effective, pattern);

        return FuzzyMatch.Match(text, pattern, resolved.CaseSensitive, resolved.BonusTable);
    }

    /// <summary>
    /// Determines whether a pattern matches a text.
    /// </summary>
    /// <param name="text">The text to match against.</param>
    /// <param name="pattern">The pattern to match.</param>
    /// <param name="options">Matching options, or <see langword="null"/> for the defaults.</param>
    /// <remarks>
    /// Only <see cref="FuzzyMode.Fuzzy"/> is supported. The other modes return a match
    /// only for contiguous occurrences, which this method does not yet handle.
    /// </remarks>
    public static bool IsMatch(string text, string pattern, FuzzyOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(pattern);

        return Match(text, pattern, options).IsMatch;
    }
}
