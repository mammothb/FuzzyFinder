using System.Text;

namespace FuzzyFinder.Tests;

/// <summary>
/// Rune decoding: offsets, lengths and whitespace handling.
/// </summary>
public class RuneTextTests
{
    [Fact]
    public void Decode_CountsRunes_NotCodeUnits()
    {
        RuneText text = new("a😀b");

        text.Length.ShouldBe(3);
        text.Utf16Length.ShouldBe(4);
    }

    [Fact]
    public void Decode_RecordsTheOffsetOfEachRune()
    {
        RuneText text = new("a😀b");

        text.OffsetOf(0).ShouldBe(0);
        text.OffsetOf(1).ShouldBe(1);
        text.OffsetOf(2).ShouldBe(3);
    }

    [Fact]
    public void Decode_ReportsTheLengthOfARune()
    {
        RuneText text = new("a😀b");

        text.Utf16LengthOf(0).ShouldBe(1);
        text.Utf16LengthOf(1).ShouldBe(2);
    }

    [Fact]
    public void LeadingWhitespace_CountsRunes()
    {
        new RuneText("  a").LeadingWhitespace().ShouldBe(2);
        new RuneText("a").LeadingWhitespace().ShouldBe(0);
    }

    [Fact]
    public void TrailingWhitespace_CountsRunes()
    {
        new RuneText("a  ").TrailingWhitespace().ShouldBe(2);
        new RuneText("a").TrailingWhitespace().ShouldBe(0);
    }

    [Fact]
    public void Lowered_FoldsTheCase()
    {
        Rune[] lowered = new RuneText("aBc").Lowered();

        lowered[0].Value.ShouldBe('a');
        lowered[1].Value.ShouldBe('b');
        lowered[2].Value.ShouldBe('c');
    }

    [Fact]
    public void Decode_HandlesAnEmptyString()
    {
        RuneText text = new("");

        text.Length.ShouldBe(0);
        text.Utf16Length.ShouldBe(0);
    }
}
