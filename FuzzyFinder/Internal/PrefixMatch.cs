using System.Text;

namespace FuzzyFinder.Internal;

/// <summary>
/// Prefix matching: the pattern must appear at the start of the text.
/// </summary>
internal static class PrefixMatch
{
    /// <summary>
    /// Matches the pattern against the start of the text. Leading whitespace is
    /// ignored unless the pattern itself starts with whitespace.
    /// </summary>
    internal static MatchResult Match(
        RuneText text,
        Rune[] pattern,
        bool caseSensitive,
        BonusTable table
    )
    {
        if (pattern.Length == 0)
        {
            return MatchResult.Empty;
        }

        int start = Rune.IsWhiteSpace(pattern[0]) ? 0 : text.LeadingWhitespace();

        if (text.Length - start < pattern.Length)
        {
            return MatchResult.NoMatch;
        }

        for (int i = 0; i < pattern.Length; i++)
        {
            Rune rune = text.Runes[start + i];
            Rune comparable = caseSensitive ? rune : Rune.ToLowerInvariant(rune);

            if (comparable != pattern[i])
            {
                return MatchResult.NoMatch;
            }
        }

        int end = start + pattern.Length;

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
