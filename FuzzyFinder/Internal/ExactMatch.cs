using System.Text;

namespace FuzzyFinder.Internal;

/// <summary>
/// Exact matching: the pattern must appear in the text as a contiguous substring.
/// </summary>
internal static class ExactMatch
{
    /// <summary>
    /// Finds the occurrence of the pattern with the strongest boundary bonus and
    /// scores it.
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

        if (text.Length < pattern.Length)
        {
            return MatchResult.NoMatch;
        }

        int bestPosition = -1;
        int bestBonus = -1;
        int patternIndex = 0;

        for (int index = 0; index < text.Length; index++)
        {
            Rune rune = text.Runes[index];
            Rune comparable = caseSensitive ? rune : Rune.ToLowerInvariant(rune);
            bool matched = comparable == pattern[patternIndex];
            int bonus = 0;

            if (matched && patternIndex == 0)
            {
                bonus = table.BonusAt(text, index);
            }

            if (matched)
            {
                patternIndex++;

                if (patternIndex == pattern.Length)
                {
                    if (bonus > bestBonus)
                    {
                        bestPosition = index;
                        bestBonus = bonus;
                    }

                    if (bonus >= ScoreConstants.Boundary)
                    {
                        break;
                    }

                    index -= patternIndex - 1;
                    patternIndex = 0;
                }
            }
            else
            {
                index -= patternIndex;
                patternIndex = 0;
            }
        }

        if (bestPosition < 0)
        {
            return MatchResult.NoMatch;
        }

        int start = bestPosition - pattern.Length + 1;
        int end = bestPosition + 1;

        return new MatchResult
        {
            IsMatch = true,
            Score = ScoreCalculator.Calculate(text, pattern, start, end, caseSensitive, table),
            Start = text.OffsetOf(start),
            End = text.OffsetOf(end - 1) + text.Utf16LengthOf(end - 1),
            Positions = MatchPositions(text, start, end),
        };
    }

    internal static int[] MatchPositions(RuneText text, int start, int end)
    {
        int[] positions = new int[end - start];

        for (int i = 0; i < positions.Length; i++)
        {
            positions[i] = text.OffsetOf(start + i);
        }

        return positions;
    }
}
