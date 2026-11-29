namespace FuzzyFinder.Internal;

/// <summary>
/// Character classes used to compute bonus points.
/// </summary>
/// <remarks>
/// The numeric values are significant: the bonus rules compare class ordinals,
/// and <see cref="White"/> must stay the only class below
/// <see cref="NonWord"/>.
/// </remarks>
internal enum CharClass
{
    /// <summary>Whitespace.</summary>
    White = 0,

    /// <summary>Anything that is not a letter, digit or whitespace.</summary>
    NonWord = 1,

    /// <summary>A scheme-specific delimiter, e.g. <c>/</c> or <c>:</c>.</summary>
    Delimiter = 2,

    /// <summary>A lowercase letter.</summary>
    Lower = 3,

    /// <summary>An uppercase letter.</summary>
    Upper = 4,

    /// <summary>A caseless letter (non-ASCII).</summary>
    Letter = 5,

    /// <summary>A digit.</summary>
    Number = 6,
}

/// <summary>
/// Classifies characters into <see cref="CharClass"/> values.
/// </summary>
internal static class CharClassifier
{
    private static readonly CharClass[] s_asciiBase = Builds_asciiBase();

    /// <summary>
    /// Classifies a character. Delimiters are scheme-specific, so the caller
    /// resolves them (see <see cref="BonusTable.Classify"/>).
    /// </summary>
    internal static CharClass Of(char c, bool isDelimiter)
    {
        if (isDelimiter)
        {
            return CharClass.Delimiter;
        }

        if (c < s_asciiBase.Length)
        {
            return s_asciiBase[c];
        }

        return ClassifyNonAscii(c);
    }

    private static CharClass[] Builds_asciiBase()
    {
        CharClass[] table = new CharClass[128];

        for (int i = 0; i < table.Length; i++)
        {
            char c = (char)i;

            table[i] = c switch
            {
                >= 'a' and <= 'z' => CharClass.Lower,
                >= 'A' and <= 'Z' => CharClass.Upper,
                >= '0' and <= '9' => CharClass.Number,
                _ when char.IsWhiteSpace(c) => CharClass.White,
                _ => CharClass.NonWord,
            };
        }

        return table;
    }

    private static CharClass ClassifyNonAscii(char c)
    {
        if (char.IsLower(c))
        {
            return CharClass.Lower;
        }

        if (char.IsUpper(c))
        {
            return CharClass.Upper;
        }

        if (char.IsNumber(c))
        {
            return CharClass.Number;
        }

        if (char.IsLetter(c))
        {
            return CharClass.Letter;
        }

        if (char.IsWhiteSpace(c))
        {
            return CharClass.White;
        }

        return CharClass.NonWord;
    }
}
