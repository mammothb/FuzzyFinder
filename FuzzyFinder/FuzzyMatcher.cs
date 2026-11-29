using System.Text;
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
        MatchOptions resolved = MatchOptions.Resolve(effective, pattern);

        RuneText subject = new(text);
        RuneText subjectPattern = new(pattern);
        Rune[] comparisonPattern = resolved.CaseSensitive
            ? subjectPattern.Runes
            : subjectPattern.Lowered();

        return effective.Mode switch
        {
            FuzzyMode.Fuzzy => FuzzyMatch.Match(
                subject,
                comparisonPattern,
                resolved.CaseSensitive,
                resolved.BonusTable
            ),
            FuzzyMode.Exact => ExactMatch.Match(
                subject,
                comparisonPattern,
                resolved.CaseSensitive,
                resolved.BonusTable
            ),
            FuzzyMode.Prefix => PrefixMatch.Match(
                subject,
                comparisonPattern,
                resolved.CaseSensitive,
                resolved.BonusTable
            ),
            FuzzyMode.Suffix => SuffixMatch.Match(
                subject,
                comparisonPattern,
                resolved.CaseSensitive,
                resolved.BonusTable
            ),
            FuzzyMode.Equal => EqualMatch.Match(
                subject,
                comparisonPattern,
                resolved.CaseSensitive,
                resolved.BonusTable
            ),
            _ => throw new ArgumentOutOfRangeException(nameof(options)),
        };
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
