using System.Text;

namespace FuzzyFinder.Internal;

/// <summary>
/// Per-scheme bonus table: which characters are delimiters, how much a boundary
/// is worth, and what bonus a given class transition earns.
/// </summary>
/// <remarks>
/// One instance per <see cref="BoundaryScheme"/>; immutable after construction.
/// </remarks>
internal sealed class BonusTable
{
    private static readonly BonusTable s_defaultTable = new(BoundaryScheme.Default);
    private static readonly BonusTable s_pathTable = new(BoundaryScheme.Path);
    private static readonly BonusTable s_historyTable = new(BoundaryScheme.History);

    private readonly bool[] _delimiters = new bool[128];

    private BonusTable(BoundaryScheme scheme)
    {
        switch (scheme)
        {
            case BoundaryScheme.Default:
                BoundaryWhite = ScoreConstants.Boundary + 2;
                BoundaryDelimiter = ScoreConstants.Boundary + 1;
                InitialClass = CharClass.White;
                MarkDelimiters("/,:;|");
                break;

            case BoundaryScheme.Path:
                BoundaryWhite = ScoreConstants.Boundary;
                BoundaryDelimiter = ScoreConstants.Boundary + 1;
                InitialClass = CharClass.Delimiter;
                MarkDelimiters('/');
                MarkDelimiters(Path.DirectorySeparatorChar);
                break;

            case BoundaryScheme.History:
                BoundaryWhite = ScoreConstants.Boundary;
                BoundaryDelimiter = ScoreConstants.Boundary;
                InitialClass = CharClass.White;
                MarkDelimiters("/,:;|");
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(scheme));
        }
    }

    /// <summary>Bonus for matching a character that follows whitespace (or
    /// starts the text).</summary>
    internal int BoundaryWhite { get; }

    /// <summary>Bonus for matching a character that follows a delimiter.</summary>
    internal int BoundaryDelimiter { get; }

    /// <summary>
    /// Class assumed to precede the first character of the text. A path starts
    /// after a delimiter, everything else starts after whitespace.
    /// </summary>
    internal CharClass InitialClass { get; }

    /// <summary>Gets the table for a scheme.</summary>
    internal static BonusTable For(BoundaryScheme scheme) =>
        scheme switch
        {
            BoundaryScheme.Default => s_defaultTable,
            BoundaryScheme.Path => s_pathTable,
            BoundaryScheme.History => s_historyTable,
            _ => throw new ArgumentOutOfRangeException(nameof(scheme)),
        };

    /// <summary>Classifies a character under this scheme.</summary>
    internal CharClass Classify(char c) => CharClassifier.Of(c, IsDelimiter(c));

    /// <summary>Classifies a rune under this scheme.</summary>
    internal CharClass Classify(Rune rune) => CharClassifier.Of(rune, IsDelimiter(rune));

    /// <summary>
    /// Bonus for a transition from <paramref name="previous"/> to
    /// <paramref name="current"/>.
    /// </summary>
    internal int BonusFor(CharClass previous, CharClass current)
    {
        if (current >= CharClass.NonWord)
        {
            switch (previous)
            {
                case CharClass.White:
                    return BoundaryWhite;
                case CharClass.Delimiter:
                    return BoundaryDelimiter;
                case CharClass.NonWord:
                    return ScoreConstants.Boundary;
            }
        }

        if (
            (previous == CharClass.Lower && current == CharClass.Upper)
            || (previous != CharClass.Number && current == CharClass.Number)
        )
        {
            return ScoreConstants.Camel123;
        }

        return current switch
        {
            CharClass.NonWord or CharClass.Delimiter => ScoreConstants.NonWord,
            CharClass.White => BoundaryWhite,
            _ => 0,
        };
    }

    /// <summary>Bonus for the character at <paramref name="index"/> in
    /// <paramref name="text"/>.</summary>
    internal int BonusAt(string text, int index)
    {
        if (index == 0)
        {
            return BoundaryWhite;
        }

        return BonusFor(Classify(text[index - 1]), Classify(text[index]));
    }

    /// <summary>Bonus for the rune at <paramref name="index"/> in
    /// <paramref name="text"/>.</summary>
    internal int BonusAt(RuneText text, int index)
    {
        if (index == 0)
        {
            return BoundaryWhite;
        }

        return BonusFor(Classify(text.Runes[index - 1]), Classify(text.Runes[index]));
    }

    private bool IsDelimiter(char c) => c < _delimiters.Length && _delimiters[c];

    private bool IsDelimiter(Rune rune) => rune.IsAscii && _delimiters[rune.Value];

    private void MarkDelimiters(string delimiters)
    {
        foreach (char c in delimiters)
        {
            MarkDelimiters(c);
        }
    }

    private void MarkDelimiters(char c)
    {
        if (c < _delimiters.Length)
        {
            _delimiters[c] = true;
        }
    }
}
