namespace FuzzyFinder.Tests.Internal;

/// <summary>
/// Exact matching: the pattern must appear as a contiguous substring.
/// </summary>
public class ExactMatchTests
{
    [Theory]
    [InlineData("fooBarbaz", "oBA", 2, 5, 59)]
    [InlineData("/AutomatorDocument.icns", "rdoc", 9, 13, 79)]
    [InlineData("/man1/zshcompctl.1", "zshc", 6, 10, 109)]
    [InlineData("/.oh-my-zsh/cache", "zsh/c", 8, 13, 129)]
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
            new FuzzyOptions { Mode = FuzzyMode.Exact, Case = CaseMode.Ignore }
        );

        result.IsMatch.ShouldBeTrue();
        result.Score.ShouldBe(expectedScore);
        result.Start.ShouldBe(expectedStart);
        result.End.ShouldBe(expectedEnd);
        result.Positions.Count.ShouldBe(pattern.Length);
    }

    [Theory]
    [InlineData("fooBarbaz", "oBA")]
    [InlineData("fooBarbaz", "fooBarbazz")]
    public void Match_ReportsNoMatch_CaseSensitively(string text, string pattern)
    {
        MatchResult result = FuzzyMatcher.Match(
            text,
            pattern,
            new FuzzyOptions { Mode = FuzzyMode.Exact, Case = CaseMode.Respect }
        );

        result.IsMatch.ShouldBeFalse();
        result.Score.ShouldBe(0);
        result.Start.ShouldBe(-1);
        result.End.ShouldBe(-1);
        result.Positions.ShouldBeEmpty();
    }

    [Fact]
    public void Match_PrefersTheOccurrenceWithTheStrongestBoundary()
    {
        MatchResult result = FuzzyMatcher.Match(
            "foo foo",
            "foo",
            new FuzzyOptions { Mode = FuzzyMode.Exact }
        );

        result.IsMatch.ShouldBeTrue();
        result.Start.ShouldBe(0);
    }

    [Fact]
    public void Match_ReportsNoMatch_ForAPatternThatIsNotContiguous()
    {
        FuzzyMatcher
            .Match("fooBarbaz", "obz", new FuzzyOptions { Mode = FuzzyMode.Exact })
            .IsMatch.ShouldBeFalse();
    }
}
