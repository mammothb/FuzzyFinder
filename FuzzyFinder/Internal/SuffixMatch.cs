using System.Text;

namespace FuzzyFinder.Internal;

/// <summary>
/// Suffix matching: the pattern must appear at the end of the text.
/// </summary>
internal static class SuffixMatch
{
    /// <summary>
    /// Matches the pattern against the end of the text. Trailing whitespace is
    /// ignored unless the pattern itself ends with whitespace.
    /// </summary>
    internal static MatchResult Match(
        RuneText text,
        Rune[] pattern,
        bool caseSensitive,
        BonusTable table
    )
    {
        int end = text.Length;

        if (pattern.Length == 0 || !Rune.IsWhiteSpace(pattern[^1]))
        {
            end -= text.TrailingWhitespace();
        }

        if (pattern.Length == 0)
        {
            int offset = end < text.Length ? text.OffsetOf(end) : text.Utf16Length;

            return new MatchResult
            {
                IsMatch = true,
                Score = 0,
                Start = offset,
                End = offset,
                Positions = [],
            };
        }

        if (end < pattern.Length)
        {
            return MatchResult.NoMatch;
        }

        int start = end - pattern.Length;

        for (int i = 0; i < pattern.Length; i++)
        {
            Rune rune = text.Runes[start + i];
            Rune comparable = caseSensitive ? rune : Rune.ToLowerInvariant(rune);

            if (comparable != pattern[i])
            {
                return MatchResult.NoMatch;
            }
        }

        return new MatchResult
        {
            IsMatch = true,
            Score = ScoreCalculator.Calculate(text, pattern, start, end, caseSensitive, table),
            Start = text.OffsetOf(start),
            End = text.OffsetOf(end - 1) + text.Utf16LengthOf(end - 1),
            Positions = ExactMatch.MatchPositions(text, start, end),
        };
    }
}
