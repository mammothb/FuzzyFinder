using System.Text;

namespace FuzzyFinder.Internal;

/// <summary>
/// A text decoded into runes, with the UTF-16 offset of each rune.
/// </summary>
/// <remarks>
/// Working in runes keeps surrogate pairs together: a match can never split one.
/// </remarks>
internal sealed class RuneText
{
    internal RuneText(string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        Rune[] runes = new Rune[value.Length];
        int[] offsets = new int[value.Length];
        int count = 0;
        int index = 0;

        while (index < value.Length)
        {
            Rune.DecodeFromUtf16(value.AsSpan(index), out Rune rune, out int consumed);
            runes[count] = rune;
            offsets[count] = index;
            count++;
            index += consumed;
        }

        Array.Resize(ref runes, count);
        Array.Resize(ref offsets, count);

        Runes = runes;
        Offsets = offsets;
        Utf16Length = value.Length;
    }

    /// <summary>The runes of the text.</summary>
    internal Rune[] Runes { get; }

    /// <summary>The UTF-16 offset of each rune.</summary>
    internal int[] Offsets { get; }

    /// <summary>The length of the original text in UTF-16 code units.</summary>
    internal int Utf16Length { get; }

    /// <summary>The number of runes.</summary>
    internal int Length => Runes.Length;

    /// <summary>The UTF-16 offset of the rune at <paramref name="index"/>.</summary>
    internal int OffsetOf(int index) => Offsets[index];

    /// <summary>The UTF-16 length of the rune at <paramref name="index"/>.</summary>
    internal int Utf16LengthOf(int index) => Runes[index].Utf16SequenceLength;

    /// <summary>The number of leading whitespace runes.</summary>
    internal int LeadingWhitespace()
    {
        int count = 0;

        while (count < Runes.Length && Rune.IsWhiteSpace(Runes[count]))
        {
            count++;
        }

        return count;
    }

    /// <summary>The number of trailing whitespace runes.</summary>
    internal int TrailingWhitespace()
    {
        int count = 0;

        while (count < Runes.Length && Rune.IsWhiteSpace(Runes[Runes.Length - 1 - count]))
        {
            count++;
        }

        return count;
    }

    /// <summary>The runes, case-folded.</summary>
    internal Rune[] Lowered()
    {
        Rune[] lowered = new Rune[Runes.Length];

        for (int i = 0; i < Runes.Length; i++)
        {
            lowered[i] = Rune.ToLowerInvariant(Runes[i]);
        }

        return lowered;
    }
}
