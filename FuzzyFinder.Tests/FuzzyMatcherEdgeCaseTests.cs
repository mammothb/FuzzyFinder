namespace FuzzyFinder.Tests;

/// <summary>
/// Edge cases: long inputs, the greedy fallback, and text outside the basic
/// multilingual plane.
/// </summary>
public class FuzzyMatcherEdgeCaseTests
{
    [Fact]
    public void Match_HandlesALongText()
    {
        string text = new string('a', 10_000) + "abc" + new string('z', 10_000);

        MatchResult result = FuzzyMatcher.Match(text, "abc");

        result.IsMatch.ShouldBeTrue();
        result.Positions.Count.ShouldBe(3);
        result.Positions[0].ShouldBe(10_000);
        result.Positions[1].ShouldBe(10_001);
        result.Positions[2].ShouldBe(10_002);
    }

    [Fact]
    public void Match_FallsBackToTheGreedyMatcher_ForALongPattern()
    {
        string pattern = new('a', 2_000);
        string text = pattern + "tail";

        MatchResult result = FuzzyMatcher.Match(text, pattern);

        result.IsMatch.ShouldBeTrue();
        result.Positions.Count.ShouldBe(pattern.Length);
        result.Start.ShouldBe(0);
        result.End.ShouldBe(2_000);
    }

    [Fact]
    public void Match_FallsBackToTheGreedyMatcher_WhenTheMatrixWouldBeTooLarge()
    {
        string pattern = new('a', 1_000);
        string text = new string('b', 10_000) + pattern;

        MatchResult result = FuzzyMatcher.Match(text, pattern);

        result.IsMatch.ShouldBeTrue();
        result.Positions.Count.ShouldBe(pattern.Length);
    }

    [Fact]
    public void Match_ReportsNoMatch_ForALongPatternThatIsNotPresent()
    {
        string pattern = new('a', 2_000);

        FuzzyMatcher.Match(new string('a', 1_999), pattern).IsMatch.ShouldBeFalse();
    }

    [Fact]
    public void Match_MatchesASurrogatePairAsOneCharacter()
    {
        const string Emoji = "😀";

        MatchResult result = FuzzyMatcher.Match("a" + Emoji + "b", Emoji);

        result.IsMatch.ShouldBeTrue();
        result.Positions.Count.ShouldBe(1);
        result.Positions[0].ShouldBe(1);
        result.Start.ShouldBe(1);
        result.End.ShouldBe(3);
    }

    [Fact]
    public void Match_NeverReportsAPositionInsideASurrogatePair()
    {
        const string Emoji = "😀";

        MatchResult result = FuzzyMatcher.Match("x" + Emoji + Emoji + "y", Emoji + Emoji);

        result.IsMatch.ShouldBeTrue();
        result.Positions.Count.ShouldBe(2);

        foreach (int position in result.Positions)
        {
            char.IsLowSurrogate("x😀😀y"[position]).ShouldBeFalse();
        }
    }

    [Fact]
    public void Match_DoesNotNormalizeCombiningCharacters()
    {
        // "e" + combining acute is two runes; the precomposed "é" is one. Without
        // Unicode normalization they are different text and do not match.
        const string Decomposed = "e\u0301";
        const string Precomposed = "\u00E9";

        Decomposed.Length.ShouldBe(2);
        Precomposed.Length.ShouldBe(1);

        FuzzyMatcher.Match(Decomposed, Precomposed).IsMatch.ShouldBeFalse();
        FuzzyMatcher.Match(Precomposed, Precomposed).IsMatch.ShouldBeTrue();
    }

    [Fact]
    public void Match_ReportsNoMatch_ForAnEmptyText()
    {
        FuzzyMatcher.Match("", "a").IsMatch.ShouldBeFalse();
    }

    [Fact]
    public void Match_ReportsAnEmptyMatch_ForAnEmptyPattern()
    {
        MatchResult result = FuzzyMatcher.Match("foo", "");

        result.IsMatch.ShouldBeTrue();
        result.Score.ShouldBe(0);
        result.Positions.ShouldBeEmpty();
    }
}
