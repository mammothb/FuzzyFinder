namespace FuzzyFinder.Tests.Internal;

/// <summary>
/// Suffix matching: the pattern must appear at the end of the text.
/// </summary>
public class SuffixMatchTests
{
    [Theory]
    [InlineData("fooBarbaz", "baz", 6, 9, 56)]
    [InlineData("fooBarBaZ", "baz", 6, 9, 76)]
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
            new FuzzyOptions { Mode = FuzzyMode.Suffix, Case = CaseMode.Ignore }
        );

        result.IsMatch.ShouldBeTrue();
        result.Score.ShouldBe(expectedScore);
        result.Start.ShouldBe(expectedStart);
        result.End.ShouldBe(expectedEnd);
    }

    [Fact]
    public void Match_IgnoresTrailingWhitespace()
    {
        MatchResult result = FuzzyMatcher.Match(
            "fooBarbaz ",
            "baz",
            new FuzzyOptions { Mode = FuzzyMode.Suffix }
        );

        result.IsMatch.ShouldBeTrue();
        result.Start.ShouldBe(6);
        result.End.ShouldBe(9);
        result.Score.ShouldBe(56);
    }

    [Fact]
    public void Match_KeepsTrailingWhitespace_WhenThePatternHasIt()
    {
        MatchResult result = FuzzyMatcher.Match(
            "fooBarbaz ",
            "baz ",
            new FuzzyOptions { Mode = FuzzyMode.Suffix }
        );

        result.IsMatch.ShouldBeTrue();
        result.Start.ShouldBe(6);
        result.End.ShouldBe(10);
        result.Score.ShouldBe(82);
    }

    [Fact]
    public void Match_ReportsNoMatch_ForAPatternThatIsNotASuffix()
    {
        FuzzyMatcher
            .Match("fooBarbaz", "foo", new FuzzyOptions { Mode = FuzzyMode.Suffix })
            .IsMatch.ShouldBeFalse();
    }

    [Fact]
    public void Match_IsCaseSensitive_WhenRespected()
    {
        FuzzyMatcher
            .Match(
                "fooBarbaz",
                "Baz",
                new FuzzyOptions { Mode = FuzzyMode.Suffix, Case = CaseMode.Respect }
            )
            .IsMatch.ShouldBeFalse();
    }

    [Fact]
    public void Match_ReportsAnEmptyMatch_AtTheEnd_ForAnEmptyPattern()
    {
        MatchResult result = FuzzyMatcher.Match(
            "foobar",
            "",
            new FuzzyOptions { Mode = FuzzyMode.Suffix }
        );

        result.IsMatch.ShouldBeTrue();
        result.Score.ShouldBe(0);
        result.Start.ShouldBe(6);
        result.End.ShouldBe(6);
        result.Positions.ShouldBeEmpty();
    }
}
