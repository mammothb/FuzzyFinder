using System.Text;

namespace FuzzyFinder.Internal;

/// <summary>
/// Fuzzy matching: finds the highest-scoring occurrence of a pattern in a text
/// and reports where it matched.
/// </summary>
/// <remarks>
/// The text and the pattern are treated as sequences of runes, so a surrogate
/// pair is always matched as a unit and never split. Positions are reported as
/// UTF-16 indices into the original text.
/// </remarks>
internal static class FuzzyMatch
{
    /// <summary>
    /// Largest score matrix that will be allocated. Beyond this the match is
    /// computed with the greedy matcher instead of the dynamic program.
    /// </summary>
    private const int MaxMatrixCells = 4_000_000;

    /// <summary>
    /// Longest pattern the dynamic program will handle. Longer patterns are
    /// matched greedily.
    /// </summary>
    private const int MaxPatternLength = 1000;

    /// <summary>
    /// Matches <paramref name="pattern"/> against <paramref name="text"/> and
    /// returns the score and the matched positions.
    /// </summary>
    /// <param name="text">The text to match against.</param>
    /// <param name="pattern">
    /// The pattern runes, already case-folded when the match is case-insensitive.
    /// </param>
    /// <param name="caseSensitive">Whether characters are compared case-sensitively.</param>
    /// <param name="table">The bonus table for the scheme.</param>
    internal static MatchResult Match(
        RuneText text,
        Rune[] pattern,
        bool caseSensitive,
        BonusTable table
    )
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(pattern);
        ArgumentNullException.ThrowIfNull(table);

        if (pattern.Length == 0)
        {
            return MatchResult.Empty;
        }

        if (text.Length == 0)
        {
            return MatchResult.NoMatch;
        }

        if (pattern.Length > text.Length)
        {
            return MatchResult.NoMatch;
        }

        // The classes used for bonuses are always taken from the original runes.
        Rune[] haystack = caseSensitive ? text.Runes : text.Lowered();
        Rune[] needle = pattern;

        // Phase 1 - locate the window that can hold the best match.
        if (!Locate(haystack, needle, out int windowStart, out int windowEnd))
        {
            return MatchResult.NoMatch;
        }

        int windowLength = windowEnd - windowStart + 1;

        if (
            (long)windowLength * pattern.Length > MaxMatrixCells
            || pattern.Length > MaxPatternLength
        )
        {
            return MatchGreedy(text, pattern, caseSensitive, table);
        }

        // Phase 2 - bonus per position, and the score of the first pattern character.
        int[] bonuses = new int[windowLength];
        int[] firstRow = new int[windowLength];
        int[] firstRowRuns = new int[windowLength];
        int[] firstOccurrence = new int[pattern.Length];

        int patternIndex = 0;
        int lastIndex = 0;
        Rune current = needle[0];
        Rune first = needle[0];
        int previousScore = 0;
        CharClass previousClass = table.InitialClass;
        bool inGap = false;
        int maxScore = 0;
        int maxScorePosition = 0;

        for (int offset = 0; offset < windowLength; offset++)
        {
            int absolute = windowStart + offset;
            CharClass characterClass = table.Classify(text.Runes[absolute]);
            int bonus = table.BonusFor(previousClass, characterClass);
            bonuses[offset] = bonus;
            previousClass = characterClass;

            Rune comparable = haystack[absolute];

            if (comparable == current)
            {
                if (patternIndex < pattern.Length)
                {
                    firstOccurrence[patternIndex] = offset;
                    patternIndex++;
                    current = needle[Math.Min(patternIndex, pattern.Length - 1)];
                }

                lastIndex = offset;
            }

            if (comparable == first)
            {
                int score = ScoreConstants.Match + (bonus * ScoreConstants.FirstCharMultiplier);
                firstRow[offset] = score;
                firstRowRuns[offset] = 1;

                if (pattern.Length == 1 && score > maxScore)
                {
                    maxScore = score;
                    maxScorePosition = offset;

                    if (bonus >= ScoreConstants.Boundary)
                    {
                        break;
                    }
                }

                inGap = false;
            }
            else
            {
                int penalty = inGap ? ScoreConstants.GapExtension : ScoreConstants.GapStart;
                firstRow[offset] = Math.Max(previousScore + penalty, 0);
                firstRowRuns[offset] = 0;
                inGap = true;
            }

            previousScore = firstRow[offset];
        }

        if (patternIndex != pattern.Length)
        {
            return MatchResult.NoMatch;
        }

        if (pattern.Length == 1)
        {
            int absolute = windowStart + maxScorePosition;
            int start = text.OffsetOf(absolute);

            return new MatchResult
            {
                IsMatch = true,
                Score = maxScore,
                Start = start,
                End = start + text.Utf16LengthOf(absolute),
                Positions = [start],
            };
        }

        // Phase 3 - fill the score matrix, one row per pattern character.
        int first0 = firstOccurrence[0];
        int width = lastIndex - first0 + 1;
        int[] scores = new int[pattern.Length * width];
        int[] runs = new int[pattern.Length * width];
        Array.Copy(firstRow, first0, scores, 0, width);
        Array.Copy(firstRowRuns, first0, runs, 0, width);

        for (int row = 1; row < pattern.Length; row++)
        {
            int rowStart = firstOccurrence[row];
            int rowOffset = row * width;
            int previousRow = rowOffset - width;
            Rune patternRune = needle[row];
            bool gap = false;

            for (int offset = rowStart; offset <= lastIndex; offset++)
            {
                int column = offset - first0;

                int left = offset == rowStart ? 0 : scores[rowOffset + column - 1];
                int gapScore = left + (gap ? ScoreConstants.GapExtension : ScoreConstants.GapStart);

                int matchScore = 0;
                int run = 0;

                if (haystack[windowStart + offset] == patternRune)
                {
                    matchScore = scores[previousRow + column - 1] + ScoreConstants.Match;
                    int bonus = bonuses[offset];
                    run = runs[previousRow + column - 1] + 1;

                    if (run > 1)
                    {
                        int chunkBonus = bonuses[offset - run + 1];

                        if (bonus >= ScoreConstants.Boundary && bonus > chunkBonus)
                        {
                            run = 1;
                        }
                        else
                        {
                            bonus = Math.Max(
                                bonus,
                                Math.Max(ScoreConstants.Consecutive, chunkBonus)
                            );
                        }
                    }

                    if (matchScore + bonus < gapScore)
                    {
                        matchScore += bonuses[offset];
                        run = 0;
                    }
                    else
                    {
                        matchScore += bonus;
                    }
                }

                runs[rowOffset + column] = run;
                gap = matchScore < gapScore;

                int score = Math.Max(Math.Max(matchScore, gapScore), 0);

                if (row == pattern.Length - 1 && score > maxScore)
                {
                    maxScore = score;
                    maxScorePosition = offset;
                }

                scores[rowOffset + column] = score;
            }
        }

        // Phase 4 - walk the matrix back to recover the matched positions.
        List<int> matched = new(pattern.Length);
        int position = maxScorePosition;
        int index = pattern.Length - 1;
        bool preferMatch = true;

        while (true)
        {
            int rowOffset = index * width;
            int cell = position - first0;
            int score = scores[rowOffset + cell];

            int diagonal = 0;
            int left = 0;

            if (index > 0 && position >= firstOccurrence[index])
            {
                diagonal = scores[rowOffset - width + cell - 1];
            }

            if (position > firstOccurrence[index])
            {
                left = scores[rowOffset + cell - 1];
            }

            int row = index;

            if (score > diagonal && (score > left || (score == left && preferMatch)))
            {
                matched.Add(windowStart + position);

                if (index == 0)
                {
                    break;
                }

                index--;
            }

            preferMatch =
                runs[rowOffset + cell] > 1
                || (
                    row + 1 < pattern.Length
                    && position < lastIndex
                    && position + 1 >= firstOccurrence[row + 1]
                    && runs[rowOffset + width + cell + 1] > 0
                );

            position--;
        }

        matched.Reverse();

        int[] positions = new int[matched.Count];
        for (int i = 0; i < matched.Count; i++)
        {
            positions[i] = text.OffsetOf(matched[i]);
        }

        int lastPosition = positions[^1];
        int lastRune = matched[^1];

        return new MatchResult
        {
            IsMatch = true,
            Score = maxScore,
            Start = positions[0],
            End = lastPosition + text.Utf16LengthOf(lastRune),
            Positions = positions,
        };
    }

    /// <summary>
    /// Finds the window of the text that can contain a match: it starts one character
    /// before the first occurrence of the pattern's first character, and ends at the
    /// last occurrence of the pattern's last character.
    /// </summary>
    private static bool Locate(
        Rune[] haystack,
        Rune[] needle,
        out int windowStart,
        out int windowEnd
    )
    {
        int index = 0;
        windowStart = 0;
        int last = 0;
        Rune lastPattern = needle[0];

        for (int i = 0; i < needle.Length; i++)
        {
            lastPattern = needle[i];
            index = IndexOf(haystack, lastPattern, index);

            if (index < 0)
            {
                windowEnd = 0;
                return false;
            }

            if (i == 0 && index > 0)
            {
                windowStart = index - 1;
            }

            last = index;
            index++;
        }

        windowEnd = LastIndexOf(haystack, lastPattern, last + 1);

        if (windowEnd < 0)
        {
            windowEnd = last;
        }

        return true;
    }

    /// <summary>
    /// Approximate match used when the score matrix would be too large: the leftmost
    /// subsequence occurrence, scored with the same rules.
    /// </summary>
    /// <summary>
    /// Greedy matching: finds the first occurrence of the pattern as a subsequence,
    /// then the leftmost alignment of it, and scores that span.
    /// </summary>
    /// <remarks>
    /// Used when the score matrix would be too large. It is linear in the length of
    /// the text, and it finds the first match rather than the best-scoring one.
    /// </remarks>
    private static MatchResult MatchGreedy(
        RuneText text,
        Rune[] pattern,
        bool caseSensitive,
        BonusTable table
    )
    {
        int start = -1;
        int end = -1;
        int patternIndex = 0;

        // Forward scan for the first occurrence.
        for (int index = 0; index < text.Length; index++)
        {
            Rune rune = text.Runes[index];
            Rune comparable = caseSensitive ? rune : Rune.ToLowerInvariant(rune);

            if (comparable == pattern[patternIndex])
            {
                if (start < 0)
                {
                    start = index;
                }

                patternIndex++;

                if (patternIndex == pattern.Length)
                {
                    end = index + 1;
                    break;
                }
            }
        }

        if (start < 0 || end < 0)
        {
            return MatchResult.NoMatch;
        }

        // Backward scan for the leftmost alignment of the pattern within the span.
        patternIndex = pattern.Length - 1;

        for (int index = end - 1; index >= start; index--)
        {
            Rune rune = text.Runes[index];
            Rune comparable = caseSensitive ? rune : Rune.ToLowerInvariant(rune);

            if (comparable == pattern[patternIndex])
            {
                patternIndex--;

                if (patternIndex < 0)
                {
                    start = index;
                    break;
                }
            }
        }

        List<int> matched = new(pattern.Length);
        int score = ScoreCalculator.Calculate(
            text,
            pattern,
            start,
            end,
            caseSensitive,
            table,
            matched
        );

        int[] positions = new int[matched.Count];

        for (int i = 0; i < matched.Count; i++)
        {
            positions[i] = text.OffsetOf(matched[i]);
        }

        int lastRune = matched.Count > 0 ? matched[^1] : start;

        return new MatchResult
        {
            IsMatch = true,
            Score = score,
            Start = positions.Length > 0 ? positions[0] : text.OffsetOf(start),
            End =
                positions.Length > 0
                    ? positions[^1] + text.Utf16LengthOf(lastRune)
                    : text.OffsetOf(start),
            Positions = positions,
        };
    }

    private static int IndexOf(Rune[] haystack, Rune needle, int from)
    {
        for (int i = from; i < haystack.Length; i++)
        {
            if (haystack[i] == needle)
            {
                return i;
            }
        }

        return -1;
    }

    private static int LastIndexOf(Rune[] haystack, Rune needle, int from)
    {
        for (int i = haystack.Length - 1; i >= from; i--)
        {
            if (haystack[i] == needle)
            {
                return i;
            }
        }

        return -1;
    }
}
