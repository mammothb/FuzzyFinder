namespace FuzzyFinder.Tests.Internal;

/// <summary>
/// Equal matching: the pattern must equal the text, ignoring surrounding whitespace.
/// </summary>
public class EqualMatchTests
{
    [Theory]
    [InlineData("foo", "foo", 0, 3, 88)]
    [InlineData("foo", "FOO", 0, 3, 88)]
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
            new FuzzyOptions { Mode = FuzzyMode.Equal, Case = CaseMode.Ignore }
        );

        result.IsMatch.ShouldBeTrue();
        result.Score.ShouldBe(expectedScore);
        result.Start.ShouldBe(expectedStart);
        result.End.ShouldBe(expectedEnd);
        result.Positions.Count.ShouldBe(pattern.Length);
    }

    [Fact]
    public void Match_IgnoresSurroundingWhitespace()
    {
        MatchResult result = FuzzyMatcher.Match(
            " foo ",
            "foo",
            new FuzzyOptions { Mode = FuzzyMode.Equal }
        );

        result.IsMatch.ShouldBeTrue();
        result.Start.ShouldBe(1);
        result.End.ShouldBe(4);
        result.Score.ShouldBe(88);
    }

    [Fact]
    public void Match_ReportsNoMatch_ForADifferentText()
    {
        FuzzyMatcher
            .Match("foo", "bar", new FuzzyOptions { Mode = FuzzyMode.Equal })
            .IsMatch.ShouldBeFalse();
    }

    [Fact]
    public void Match_ReportsNoMatch_ForAnEmptyPattern()
    {
        FuzzyMatcher
            .Match("foo", "", new FuzzyOptions { Mode = FuzzyMode.Equal })
            .IsMatch.ShouldBeFalse();
    }

    [Fact]
    public void Match_IsCaseSensitive_WhenRespected()
    {
        FuzzyMatcher
            .Match(
                "FOO",
                "foo",
                new FuzzyOptions { Mode = FuzzyMode.Equal, Case = CaseMode.Respect }
            )
            .IsMatch.ShouldBeFalse();
    }
}
