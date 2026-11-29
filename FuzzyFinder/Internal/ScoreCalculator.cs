using System.Text;

namespace FuzzyFinder.Internal;

/// <summary>
/// Scores a range of text that is known to match a pattern.
/// </summary>
internal static class ScoreCalculator
{
    /// <summary>
    /// Scores the runes in <c>[start, end)</c> against <paramref name="pattern"/>.
    /// </summary>
    /// <param name="text">The text being matched.</param>
    /// <param name="pattern">
    /// The pattern runes to compare against, already case-folded when the match is
    /// case-insensitive.
    /// </param>
    /// <param name="start">Index of the first rune to score.</param>
    /// <param name="end">Index after the last rune to score.</param>
    /// <param name="caseSensitive">Whether characters are compared case-sensitively.</param>
    /// <param name="table">The bonus table for the scheme.</param>
    internal static int Calculate(
        RuneText text,
        Rune[] pattern,
        int start,
        int end,
        bool caseSensitive,
        BonusTable table
    ) => Calculate(text, pattern, start, end, caseSensitive, table, null);

    /// <summary>
    /// Scores the runes in <c>[start, end)</c> against <paramref name="pattern"/>,
    /// collecting the indices of the matched runes.
    /// </summary>
    /// <param name="text">The text being matched.</param>
    /// <param name="pattern">
    /// The pattern runes to compare against, already case-folded when the match is
    /// case-insensitive.
    /// </param>
    /// <param name="start">Index of the first rune to score.</param>
    /// <param name="end">Index after the last rune to score.</param>
    /// <param name="caseSensitive">Whether characters are compared case-sensitively.</param>
    /// <param name="table">The bonus table for the scheme.</param>
    /// <param name="matched">
    /// Receives the indices of the matched runes, in ascending order. May be
    /// <see langword="null"/>.
    /// </param>
    internal static int Calculate(
        RuneText text,
        Rune[] pattern,
        int start,
        int end,
        bool caseSensitive,
        BonusTable table,
        List<int>? matched
    )
    {
        int patternIndex = 0;
        int score = 0;
        bool inGap = false;
        int consecutive = 0;
        int firstBonus = 0;
        CharClass previousClass =
            start > 0 ? table.Classify(text.Runes[start - 1]) : table.InitialClass;

        for (int index = start; index < end; index++)
        {
            Rune rune = text.Runes[index];
            CharClass characterClass = table.Classify(rune);
            Rune comparable = caseSensitive ? rune : Rune.ToLowerInvariant(rune);

            if (comparable == pattern[patternIndex])
            {
                matched?.Add(index);
                score += ScoreConstants.Match;
                int bonus = table.BonusFor(previousClass, characterClass);

                if (consecutive == 0)
                {
                    firstBonus = bonus;
                }
                else
                {
                    // A stronger boundary starts a new consecutive run.
                    if (bonus >= ScoreConstants.Boundary && bonus > firstBonus)
                    {
                        firstBonus = bonus;
                    }

                    bonus = Math.Max(bonus, Math.Max(firstBonus, ScoreConstants.Consecutive));
                }

                score += patternIndex == 0 ? bonus * ScoreConstants.FirstCharMultiplier : bonus;

                inGap = false;
                consecutive++;
                patternIndex++;
            }
            else
            {
                score += inGap ? ScoreConstants.GapExtension : ScoreConstants.GapStart;
                inGap = true;
                consecutive = 0;
                firstBonus = 0;
            }

            previousClass = characterClass;
        }

        return score;
    }
}
