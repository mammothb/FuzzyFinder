namespace FuzzyFinder.Tests.Internal;

/// <summary>
/// The fuzzy match: scores, offsets and matched positions.
/// </summary>
public class FuzzyMatchTests
{
    [Theory]
    [InlineData("fooBarbaz1", "oBZ", 2, 9, 49)]
    [InlineData("foo bar baz", "fbb", 0, 9, 78)]
    [InlineData("/AutomatorDocument.icns", "rdoc", 9, 13, 79)]
    [InlineData("/man1/zshcompctl.1", "zshc", 6, 10, 109)]
    [InlineData("/.oh-my-zsh/cache", "zshc", 8, 13, 102)]
    [InlineData(".vimrc", ".vimrc", 0, 6, 166)]
    [InlineData("a.vimrc", ".vimrc", 1, 7, 152)]
    [InlineData("abc123 456", "12356", 3, 10, 108)]
    [InlineData("foo/bar/baz", "fbb", 0, 9, 76)]
    [InlineData("fooBarBaz", "fbb", 0, 7, 74)]
    [InlineData("fooBar Baz", "foob", 0, 4, 114)]
    [InlineData("xFoo-Bar Baz", "foo-b", 1, 6, 124)]
    public void Match_ProducesExpectedScoreAndOffsets(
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
            new FuzzyOptions { Case = CaseMode.Ignore }
        );

        result.IsMatch.ShouldBeTrue();
        result.Score.ShouldBe(expectedScore);
        result.Start.ShouldBe(expectedStart);
        result.End.ShouldBe(expectedEnd);
    }

    [Theory]
    [InlineData("fooBarbaz", "oBZ")]
    [InlineData("fooBarbaz", "fooBarbazz")]
    [InlineData("Foo Bar Baz", "fbb")]
    public void Match_ReportsNoMatch_WhenThePatternIsNotASubsequence(string text, string pattern)
    {
        MatchResult result = FuzzyMatcher.Match(
            text,
            pattern,
            new FuzzyOptions { Case = CaseMode.Respect }
        );

        result.IsMatch.ShouldBeFalse();
        result.Score.ShouldBe(0);
        result.Start.ShouldBe(-1);
        result.End.ShouldBe(-1);
        result.Positions.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("fooBarbaz1", "oBZ")]
    [InlineData("foo bar baz", "fbb")]
    [InlineData("/AutomatorDocument.icns", "rdoc")]
    [InlineData(".vimrc", ".vimrc")]
    [InlineData("xFoo-Bar Baz", "foo-b")]
    public void Match_PositionsCorrespondToThePatternCharacters(string text, string pattern)
    {
        MatchResult result = FuzzyMatcher.Match(
            text,
            pattern,
            new FuzzyOptions { Case = CaseMode.Ignore }
        );

        result.Positions.Count.ShouldBe(pattern.Length);

        for (int i = 0; i < pattern.Length; i++)
        {
            char matched = text[result.Positions[i]];
            char expected = pattern[i];

            char.ToLowerInvariant(matched).ShouldBe(char.ToLowerInvariant(expected));
        }
    }

    [Theory]
    [InlineData("fooBarbaz1", "oBZ")]
    [InlineData("foo bar baz", "fbb")]
    [InlineData(".vimrc", ".vimrc")]
    public void Match_PositionsAreAscendingAndConsistentWithTheOffsets(string text, string pattern)
    {
        MatchResult result = FuzzyMatcher.Match(
            text,
            pattern,
            new FuzzyOptions { Case = CaseMode.Ignore }
        );

        result.Positions[0].ShouldBe(result.Start);
        result.Positions[^1].ShouldBe(result.End - 1);

        for (int i = 1; i < result.Positions.Count; i++)
        {
            result.Positions[i].ShouldBeGreaterThan(result.Positions[i - 1]);
        }
    }

    [Fact]
    public void Match_ReportsAnEmptyMatch_ForAnEmptyPattern()
    {
        MatchResult result = FuzzyMatcher.Match("foobar", "");

        result.IsMatch.ShouldBeTrue();
        result.Score.ShouldBe(0);
        result.Start.ShouldBe(0);
        result.End.ShouldBe(0);
        result.Positions.ShouldBeEmpty();
    }

    [Fact]
    public void Match_ReportsNoMatch_WhenThePatternIsLongerThanTheText()
    {
        MatchResult result = FuzzyMatcher.Match("ab", "abc");

        result.IsMatch.ShouldBeFalse();
    }

    [Fact]
    public void Match_IsCaseSensitiveWhenRespected()
    {
        MatchResult result = FuzzyMatcher.Match(
            "fooBarbaz",
            "oBz",
            new FuzzyOptions { Case = CaseMode.Respect }
        );

        result.IsMatch.ShouldBeTrue();
        result.Score.ShouldBe(49);
        result.Start.ShouldBe(2);
        result.End.ShouldBe(9);
    }

    [Fact]
    public void Match_IsCaseInsensitiveWhenIgnored()
    {
        MatchResult result = FuzzyMatcher.Match(
            "fooBarbaz",
            "OBZ",
            new FuzzyOptions { Case = CaseMode.Ignore }
        );

        result.IsMatch.ShouldBeTrue();
    }

    [Fact]
    public void Match_UsesSmartCase_ByDefault()
    {
        // Uppercase in the pattern forces a case-sensitive match, so this does not match.
        FuzzyMatcher.Match("fooBarbaz", "OBZ").IsMatch.ShouldBeFalse();

        // A lowercase pattern matches case-insensitively.
        FuzzyMatcher.Match("fooBarbaz", "obz").IsMatch.ShouldBeTrue();
    }
}
