namespace FuzzyFinder.Tests.Internal;

/// <summary>
/// The fuzzy match: scores, offsets and matched positions.
/// </summary>
public class FuzzyMatchTests
{
    /// <summary>
    /// Reference results: the text, the pattern, whether the match is
    /// case-sensitive, and the expected start offset, end offset and score.
    /// </summary>
    /// <remarks>
    /// The arithmetic behind each score is noted next to it.
    /// </remarks>
    public static TheoryData<string, string, bool, int, int, int> ReferenceCases =>
        new()
        {
            // text, pattern, caseSensitive, start, end, score

            // 3 matched characters, one camelCase boundary, one gap: 3*16 + 7 - 3 - 3
            { "fooBarbaz1", "oBZ", false, 2, 9, 49 },
            // 3 matches, two whitespace boundaries, two gaps: 3*16 + 2*10 + 2*10 - 6 - 4
            { "foo bar baz", "fbb", false, 0, 9, 78 },
            // 4 matches, one camelCase boundary, two consecutive: 4*16 + 7 + 2*4
            { "/AutomatorDocument.icns", "rdoc", false, 9, 13, 79 },
            // 4 matches, delimiter boundaries: 4*16 + 2*9 + 3*9
            { "/man1/zshcompctl.1", "zshc", false, 6, 10, 109 },
            // 4 matches, a boundary, a gap and a delimiter: 4*16 + 2*8 + 2*8 - 3 + 9
            { "/.oh-my-zsh/cache", "zshc", false, 8, 13, 102 },
            // 6 matches, all after the leading boundary: 6*16 + 10*(2+5)
            { ".vimrc", ".vimrc", false, 0, 6, 166 },
            // 6 matches, all after the leading delimiter: 6*16 + 9*(2+5)
            { "/.vimrc", ".vimrc", false, 1, 7, 159 },
            // 6 matches, all after a non-word boundary: 6*16 + 8*(2+5)
            { "a.vimrc", ".vimrc", false, 1, 7, 152 },
            // 5 matches, three consecutive, a gap: 5*16 + 3*4 - 3 - 1
            { "ab0123 456", "12356", false, 3, 10, 88 },
            // 5 matches, two camelCase boundaries, one consecutive, a gap: 5*16 + 2*7 + 2*7 + 4 - 3 - 1
            { "abc123 456", "12356", false, 3, 10, 108 },
            // 3 matches, a whitespace and two delimiter boundaries, two gaps: 3*16 + 2*10 + 2*9 - 6 - 4
            { "foo/bar/baz", "fbb", false, 0, 9, 76 },
            // 3 matches, a whitespace and two camelCase boundaries, two gaps: 3*16 + 2*10 + 2*7 - 6 - 2
            { "fooBarBaz", "fbb", false, 0, 7, 74 },
            // 3 matches, two whitespace boundaries, two gaps: 3*16 + 2*10 + 10 - 6 - 3
            { "foo barbaz", "fbb", false, 0, 8, 69 },
            // 4 matches, all after whitespace boundaries: 4*16 + 2*10 + 3*10
            { "fooBar Baz", "foob", false, 0, 4, 114 },
            // 5 matches, two camelCase boundaries, a non-word and a boundary: 5*16 + 2*7 + 2*7 + 8 + 8
            { "xFoo-Bar Baz", "foo-b", false, 1, 6, 124 },
            // Case-sensitive variants.
            { "fooBarbaz", "oBz", true, 2, 9, 49 },
            { "Foo/Bar/Baz", "FBB", true, 0, 9, 76 },
            { "FooBarBaz", "FBB", true, 0, 7, 74 },
            { "FooBar Baz", "FooB", true, 0, 4, 114 },
            { "foo-bar", "o-ba", true, 2, 6, 88 },
            // Patterns that are not subsequences of the text.
            { "fooBarbaz", "oBZ", true, -1, -1, 0 },
            { "Foo Bar Baz", "fbb", true, -1, -1, 0 },
            { "fooBarbaz", "fooBarbazz", true, -1, -1, 0 },
        };

    [Theory]
    [MemberData(nameof(ReferenceCases))]
    public void Match_ProducesTheReferenceResult(
        string text,
        string pattern,
        bool caseSensitive,
        int expectedStart,
        int expectedEnd,
        int expectedScore
    )
    {
        MatchResult result = FuzzyMatcher.Match(
            text,
            pattern,
            new FuzzyOptions { Case = caseSensitive ? CaseMode.Respect : CaseMode.Ignore }
        );

        if (expectedStart < 0)
        {
            result.IsMatch.ShouldBeFalse();
            result.Score.ShouldBe(0);
            result.Start.ShouldBe(-1);
            result.End.ShouldBe(-1);
            result.Positions.ShouldBeEmpty();
            return;
        }

        result.IsMatch.ShouldBeTrue();
        result.Score.ShouldBe(expectedScore);
        result.Start.ShouldBe(expectedStart);
        result.End.ShouldBe(expectedEnd);
        result.Positions.Count.ShouldBe(pattern.Length);
    }

    [Theory]
    [MemberData(nameof(ReferenceCases))]
    public void Match_PositionsSatisfyTheInvariants(
        string text,
        string pattern,
        bool caseSensitive,
        int expectedStart,
        int expectedEnd,
        int expectedScore
    )
    {
        MatchResult result = FuzzyMatcher.Match(
            text,
            pattern,
            new FuzzyOptions { Case = caseSensitive ? CaseMode.Respect : CaseMode.Ignore }
        );

        if (!result.IsMatch)
        {
            result.Positions.ShouldBeEmpty();
            return;
        }

        result.Score.ShouldBe(expectedScore);
        result.Start.ShouldBe(expectedStart);
        result.End.ShouldBe(expectedEnd);
        result.Positions.Count.ShouldBe(pattern.Length);
        result.Positions[0].ShouldBe(result.Start);
        result.Positions[^1].ShouldBe(result.End - 1);

        for (int i = 0; i < pattern.Length; i++)
        {
            int position = result.Positions[i];
            char matched = text[position];
            char expected = pattern[i];

            if (caseSensitive)
            {
                matched.ShouldBe(expected);
            }
            else
            {
                char.ToLowerInvariant(matched).ShouldBe(char.ToLowerInvariant(expected));
            }

            if (i > 0)
            {
                position.ShouldBeGreaterThan(result.Positions[i - 1]);
            }
        }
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
