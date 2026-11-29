namespace FuzzyFinder.Tests.Internal;

/// <summary>
/// Prefix matching: the pattern must appear at the start of the text.
/// </summary>
public class PrefixMatchTests
{
    [Theory]
    [InlineData("fooBarbaz", "Foo", 0, 3, 88)]
    [InlineData("foOBarBaZ", "foo", 0, 3, 88)]
    [InlineData("f-oBarbaz", "f-o", 0, 3, 88)]
    public void Match_ProducesTheReferenceResult(
        string text,
        string pattern,
        int expectedStart,
        int expectedEnd,
        int expectedScore
    )
    {
        MatchResult result = FuzzyMatcher.Match(
            text,
            pattern,
            new FuzzyOptions { Mode = FuzzyMode.Prefix, Case = CaseMode.Ignore }
        );

        result.IsMatch.ShouldBeTrue();
        result.Score.ShouldBe(expectedScore);
        result.Start.ShouldBe(expectedStart);
        result.End.ShouldBe(expectedEnd);
    }

    [Fact]
    public void Match_IgnoresLeadingWhitespace()
    {
        MatchResult result = FuzzyMatcher.Match(
            " fooBar",
            "foo",
            new FuzzyOptions { Mode = FuzzyMode.Prefix }
        );

        result.IsMatch.ShouldBeTrue();
        result.Start.ShouldBe(1);
        result.End.ShouldBe(4);
        result.Score.ShouldBe(88);
    }

    [Fact]
    public void Match_KeepsLeadingWhitespace_WhenThePatternHasIt()
    {
        MatchResult result = FuzzyMatcher.Match(
            " fooBar",
            " fo",
            new FuzzyOptions { Mode = FuzzyMode.Prefix }
        );

        result.IsMatch.ShouldBeTrue();
        result.Start.ShouldBe(0);
        result.End.ShouldBe(3);
        result.Score.ShouldBe(88);
    }

    [Fact]
    public void Match_ReportsNoMatch_ForAPatternThatIsNotAPrefix()
    {
        FuzzyMatcher
            .Match("     fo", "foo", new FuzzyOptions { Mode = FuzzyMode.Prefix })
            .IsMatch.ShouldBeFalse();
    }

    [Fact]
    public void Match_IsCaseSensitive_WhenRespected()
    {
        FuzzyMatcher
            .Match(
                "fooBarbaz",
                "Foo",
                new FuzzyOptions { Mode = FuzzyMode.Prefix, Case = CaseMode.Respect }
            )
            .IsMatch.ShouldBeFalse();
    }
}
