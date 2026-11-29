namespace FuzzyFinder.Tests;

/// <summary>
/// Behaviour of <see cref="FuzzyMatcher"/>.
/// </summary>
public class FuzzyMatcherTests
{
    [Theory]
    [InlineData("fooBarbaz", "oBz", true)]
    [InlineData("fooBarbaz", "foobar", true)]
    [InlineData("fooBarbaz", "fooBarbazz", false)]
    [InlineData("fooBarbaz", "zzz", false)]
    [InlineData("abc", "abc", true)]
    [InlineData("abc", "acb", false)]
    [InlineData("", "", true)]
    [InlineData("abc", "", true)]
    [InlineData("", "a", false)]
    public void IsMatch_ChecksSubsequence(string text, string pattern, bool expected)
    {
        FuzzyMatcher.IsMatch(text, pattern).ShouldBe(expected);
    }

    [Fact]
    public void IsMatch_IsCaseInsensitiveByDefault()
    {
        FuzzyMatcher.IsMatch("fooBarbaz", "obz").ShouldBeTrue();
    }

    [Fact]
    public void IsMatch_IsCaseSensitiveWhenRespected()
    {
        // "fooBarbaz" has no uppercase 'O', so the pattern cannot match.
        FuzzyMatcher
            .IsMatch("fooBarbaz", "OBZ", new FuzzyOptions { Case = CaseMode.Respect })
            .ShouldBeFalse();
    }

    [Fact]
    public void IsMatch_IsCaseInsensitiveWhenIgnored()
    {
        FuzzyMatcher
            .IsMatch("fooBarbaz", "OBZ", new FuzzyOptions { Case = CaseMode.Ignore })
            .ShouldBeTrue();
    }

    [Fact]
    public void IsMatch_SmartCase_RequiresAnUppercaseCharacterInThePattern()
    {
        // Lowercase pattern: case-insensitive, so "OB" matches.
        FuzzyMatcher.IsMatch("foobar", "ob").ShouldBeTrue();

        // Uppercase pattern: case-sensitive, so "OB" does not match "foobar".
        FuzzyMatcher.IsMatch("foobar", "OB").ShouldBeFalse();

        // Uppercase pattern against text that does contain the uppercase characters.
        FuzzyMatcher.IsMatch("fooBarbaz", "oBz").ShouldBeTrue();
    }

    [Fact]
    public void IsMatch_RejectsModesThatAreNotImplemented()
    {
        NotSupportedException exception = Should.Throw<NotSupportedException>(() =>
            FuzzyMatcher.IsMatch("foo", "foo", new FuzzyOptions { Mode = FuzzyMode.Exact })
        );

        exception.Message.ShouldContain(nameof(FuzzyMode.Exact));
    }

    [Fact]
    public void Match_ValidatesArguments()
    {
        Should.Throw<ArgumentNullException>(() => FuzzyMatcher.Match(null!, "f"));
        Should.Throw<ArgumentNullException>(() => FuzzyMatcher.Match("foo", null!));
        Should.Throw<ArgumentNullException>(() => FuzzyMatcher.IsMatch(null!, "f"));
        Should.Throw<ArgumentNullException>(() => FuzzyMatcher.IsMatch("foo", null!));
    }
}
