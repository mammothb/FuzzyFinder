using FuzzyFinder.Internal;

namespace FuzzyFinder.Tests.Internal;

/// <summary>
/// Character classification rules.
/// </summary>
public class CharClassTests
{
    private static readonly BonusTable s_default = BonusTable.For(BoundaryScheme.Default);
    private static readonly BonusTable s_path = BonusTable.For(BoundaryScheme.Path);

    [Theory]
    [InlineData('a', "Lower")]
    [InlineData('z', "Lower")]
    [InlineData('A', "Upper")]
    [InlineData('Z', "Upper")]
    [InlineData('0', "Number")]
    [InlineData('9', "Number")]
    [InlineData(' ', "White")]
    [InlineData('\t', "White")]
    [InlineData('\n', "White")]
    [InlineData('-', "NonWord")]
    [InlineData('_', "NonWord")]
    [InlineData('.', "NonWord")]
    [InlineData('/', "Delimiter")]
    [InlineData(':', "Delimiter")]
    [InlineData(',', "Delimiter")]
    [InlineData(';', "Delimiter")]
    [InlineData('|', "Delimiter")]
    public void AsciiCharacters_AreClassified(char c, string expected)
    {
        s_default.Classify(c).ShouldBe(Parse(expected));
    }

    [Theory]
    [InlineData('é', "Lower")]
    [InlineData('É', "Upper")]
    [InlineData('Ω', "Upper")]
    [InlineData('中', "Letter")]
    [InlineData('٣', "Number")]
    [InlineData('\u00A0', "White")]
    [InlineData('\u0085', "White")]
    public void NonAsciiCharacters_AreClassified(char c, string expected)
    {
        s_default.Classify(c).ShouldBe(Parse(expected));
    }

    [Fact]
    public void PathScheme_TreatsOnlyPathSeparatorsAsDelimiters()
    {
        s_path.Classify('/').ShouldBe(CharClass.Delimiter);
        s_path.Classify(':').ShouldBe(CharClass.NonWord);
        s_path.Classify(',').ShouldBe(CharClass.NonWord);
    }

    [Fact]
    public void DefaultScheme_TreatsPunctuationAsDelimiters()
    {
        s_default.Classify(':').ShouldBe(CharClass.Delimiter);
        s_default.Classify(',').ShouldBe(CharClass.Delimiter);
    }

    private static CharClass Parse(string name) => Enum.Parse<CharClass>(name);
}
