using FuzzyFinder.Internal;

namespace FuzzyFinder.Tests.Internal;

/// <summary>
/// Resolution of the effective matching options, in particular smart case.
/// </summary>
public class MatchOptionsTests
{
    [Fact]
    public void Resolve_RespectsIsCaseSensitive()
    {
        MatchOptions options = MatchOptions.Resolve(
            new FuzzyOptions { Case = CaseMode.Respect },
            "abc"
        );

        options.CaseSensitive.ShouldBeTrue();
    }

    [Fact]
    public void Resolve_RespectsIsCaseInsensitive()
    {
        MatchOptions options = MatchOptions.Resolve(
            new FuzzyOptions { Case = CaseMode.Ignore },
            "aBc"
        );

        options.CaseSensitive.ShouldBeFalse();
    }

    [Theory]
    [InlineData("abc", false)]
    [InlineData("aBc", true)]
    [InlineData("ABC", true)]
    [InlineData("a1", false)]
    [InlineData("", false)]
    public void Resolve_SmartCase_FollowsThePattern(string pattern, bool expected)
    {
        MatchOptions options = MatchOptions.Resolve(
            new FuzzyOptions { Case = CaseMode.Smart },
            pattern
        );

        options.CaseSensitive.ShouldBe(expected);
    }

    [Fact]
    public void Resolve_SelectsTheBonusTableForTheScheme()
    {
        MatchOptions options = MatchOptions.Resolve(
            new FuzzyOptions { Scheme = BoundaryScheme.Path },
            "abc"
        );

        options.BonusTable.BoundaryWhite.ShouldBe(8);
        options.BonusTable.InitialClass.ShouldBe(CharClass.Delimiter);
    }
}
