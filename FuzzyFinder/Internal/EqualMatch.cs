using System.Text;

namespace FuzzyFinder.Internal;

/// <summary>
/// Equal matching: the pattern must equal the text, ignoring surrounding whitespace.
/// </summary>
internal static class EqualMatch
{
    /// <summary>
    /// Matches the pattern against the whole text. Leading and trailing whitespace is
    /// ignored unless the pattern itself starts or ends with whitespace.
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
            return MatchResult.NoMatch;
        }

        int start = Rune.IsWhiteSpace(pattern[0]) ? 0 : text.LeadingWhitespace();
        int end = text.Length;

        if (!Rune.IsWhiteSpace(pattern[^1]))
        {
            end -= text.TrailingWhitespace();
        }

        if (end - start != pattern.Length)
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

        int score =
            ((ScoreConstants.Match + table.BoundaryWhite) * pattern.Length)
            + ((ScoreConstants.FirstCharMultiplier - 1) * table.BoundaryWhite);

        return new MatchResult
        {
            IsMatch = true,
            Score = score,
            Start = text.OffsetOf(start),
            End = text.OffsetOf(end - 1) + text.Utf16LengthOf(end - 1),
            Positions = ExactMatch.MatchPositions(text, start, end),
        };
    }
}
