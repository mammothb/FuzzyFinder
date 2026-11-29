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
    /// computed with a greedy scan instead of the dynamic program.
    /// </summary>
    /// <remarks>
    /// ponytail: the greedy fallback is approximate. It exists so that a
    /// pathological query cannot allocate an unbounded matrix; replace it with
    /// the faithful greedy matcher when the edge-case work lands.
    /// </remarks>
    private const int MaxMatrixCells = 4_000_000;

    /// <summary>
    /// Matches <paramref name="pattern"/> against <paramref name="text"/> and
    /// returns the score and the matched positions.
    /// </summary>
    internal static MatchResult Match(
        string text,
        string pattern,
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

        Rune[] textRunes = Decode(text, out int[] textOffsets);
        Rune[] patternRunes = Decode(pattern, out _);

        if (patternRunes.Length > textRunes.Length)
        {
            return MatchResult.NoMatch;
        }

        // Comparison forms: case-folded when matching case-insensitively. The classes
        // used for bonuses are always taken from the original runes.
        Rune[] haystack = caseSensitive ? textRunes : Lower(textRunes);
        Rune[] needle = caseSensitive ? patternRunes : Lower(patternRunes);

        // Phase 1 - locate the window that can hold the best match.
        if (!Locate(haystack, needle, out int windowStart, out int windowEnd))
        {
            return MatchResult.NoMatch;
        }

        int windowLength = windowEnd - windowStart + 1;

        if ((long)windowLength * patternRunes.Length > MaxMatrixCells)
        {
            return Greedy(textOffsets, textRunes, haystack, needle, windowStart, windowEnd, table);
        }

        // Phase 2 - bonus per position, and the score of the first pattern character.
        int[] bonuses = new int[windowLength];
        int[] firstRow = new int[windowLength];
        int[] firstRowRuns = new int[windowLength];
        int[] firstOccurrence = new int[patternRunes.Length];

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
            CharClass characterClass = table.Classify(textRunes[absolute]);
            int bonus = table.BonusFor(previousClass, characterClass);
            bonuses[offset] = bonus;
            previousClass = characterClass;

            Rune comparable = haystack[absolute];

            if (comparable == current)
            {
                if (patternIndex < patternRunes.Length)
                {
                    firstOccurrence[patternIndex] = offset;
                    patternIndex++;
                    current = needle[Math.Min(patternIndex, patternRunes.Length - 1)];
                }

                lastIndex = offset;
            }

            if (comparable == first)
            {
                int score = ScoreConstants.Match + (bonus * ScoreConstants.FirstCharMultiplier);
                firstRow[offset] = score;
                firstRowRuns[offset] = 1;

                if (patternRunes.Length == 1 && score > maxScore)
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

        if (patternIndex != patternRunes.Length)
        {
            return MatchResult.NoMatch;
        }

        if (patternRunes.Length == 1)
        {
            int absolute = windowStart + maxScorePosition;
            int start = textOffsets[absolute];

            return new MatchResult
            {
                IsMatch = true,
                Score = maxScore,
                Start = start,
                End = start + textRunes[absolute].Utf16SequenceLength,
                Positions = [start],
            };
        }

        // Phase 3 - fill the score matrix, one row per pattern character.
        int first0 = firstOccurrence[0];
        int width = lastIndex - first0 + 1;
        int[] scores = new int[patternRunes.Length * width];
        int[] runs = new int[patternRunes.Length * width];
        Array.Copy(firstRow, first0, scores, 0, width);
        Array.Copy(firstRowRuns, first0, runs, 0, width);

        for (int row = 1; row < patternRunes.Length; row++)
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

                if (row == patternRunes.Length - 1 && score > maxScore)
                {
                    maxScore = score;
                    maxScorePosition = offset;
                }

                scores[rowOffset + column] = score;
            }
        }

        // Phase 4 - walk the matrix back to recover the matched positions.
        List<int> matched = new(patternRunes.Length);
        int position = maxScorePosition;
        int index = patternRunes.Length - 1;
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
                    row + 1 < patternRunes.Length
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
            positions[i] = textOffsets[matched[i]];
        }

        int lastPosition = positions[^1];
        int lastRune = matched[^1];

        return new MatchResult
        {
            IsMatch = true,
            Score = maxScore,
            Start = positions[0],
            End = lastPosition + textRunes[lastRune].Utf16SequenceLength,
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
    private static MatchResult Greedy(
        int[] textOffsets,
        Rune[] textRunes,
        Rune[] haystack,
        Rune[] needle,
        int windowStart,
        int windowEnd,
        BonusTable table
    )
    {
        List<int> matched = new(needle.Length);
        int index = windowStart;
        int score = 0;
        CharClass previousClass = table.InitialClass;
        bool inGap = false;

        for (int p = 0; p < needle.Length; p++)
        {
            bool found = false;

            while (index <= windowEnd)
            {
                Rune rune = textRunes[index];
                CharClass characterClass = table.Classify(rune);
                int bonus = table.BonusFor(previousClass, characterClass);

                if (haystack[index] == needle[p])
                {
                    score += ScoreConstants.Match + bonus;
                    previousClass = characterClass;
                    inGap = false;
                    matched.Add(index);
                    index++;
                    found = true;
                    break;
                }

                score += inGap ? ScoreConstants.GapExtension : ScoreConstants.GapStart;
                previousClass = characterClass;
                inGap = true;
                index++;
            }

            if (!found)
            {
                return MatchResult.NoMatch;
            }
        }

        int[] positions = new int[matched.Count];
        for (int i = 0; i < matched.Count; i++)
        {
            positions[i] = textOffsets[matched[i]];
        }

        int lastRune = matched[^1];

        return new MatchResult
        {
            IsMatch = true,
            Score = score,
            Start = positions[0],
            End = positions[^1] + textRunes[lastRune].Utf16SequenceLength,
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

    private static Rune[] Decode(string value, out int[] offsets)
    {
        Rune[] runes = new Rune[value.Length];
        int[] starts = new int[value.Length];
        int count = 0;
        int index = 0;

        while (index < value.Length)
        {
            Rune.DecodeFromUtf16(value.AsSpan(index), out Rune rune, out int consumed);
            runes[count] = rune;
            starts[count] = index;
            count++;
            index += consumed;
        }

        Array.Resize(ref runes, count);
        Array.Resize(ref starts, count);

        offsets = starts;
        return runes;
    }

    private static Rune[] Lower(Rune[] runes)
    {
        Rune[] lowered = new Rune[runes.Length];

        for (int i = 0; i < runes.Length; i++)
        {
            lowered[i] = Rune.ToLowerInvariant(runes[i]);
        }

        return lowered;
    }
}
