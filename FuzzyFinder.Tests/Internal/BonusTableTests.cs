using FuzzyFinder.Internal;

namespace FuzzyFinder.Tests.Internal;

/// <summary>
/// Bonus values and transitions, per scheme.
/// </summary>
public class BonusTableTests
{
    private static readonly BonusTable s_default = BonusTable.For(BoundaryScheme.Default);
    private static readonly BonusTable s_path = BonusTable.For(BoundaryScheme.Path);
    private static readonly BonusTable s_history = BonusTable.For(BoundaryScheme.History);

    [Fact]
    public void DefaultScheme_UsesExpectedBonuses()
    {
        s_default.BoundaryWhite.ShouldBe(10);
        s_default.BoundaryDelimiter.ShouldBe(9);
        s_default.InitialClass.ShouldBe(CharClass.White);
    }

    [Fact]
    public void PathScheme_UsesExpectedBonuses()
    {
        s_path.BoundaryWhite.ShouldBe(8);
        s_path.BoundaryDelimiter.ShouldBe(9);
        s_path.InitialClass.ShouldBe(CharClass.Delimiter);
    }

    [Fact]
    public void HistoryScheme_UsesExpectedBonuses()
    {
        s_history.BoundaryWhite.ShouldBe(8);
        s_history.BoundaryDelimiter.ShouldBe(8);
        s_history.InitialClass.ShouldBe(CharClass.White);
    }

    [Theory]
    // Boundary bonuses.
    [InlineData("White", "Lower", 10)]
    [InlineData("Delimiter", "Lower", 9)]
    [InlineData("NonWord", "Lower", 8)]
    // camelCase / letter-to-digit boundaries.
    [InlineData("Lower", "Upper", 7)]
    [InlineData("Lower", "Number", 7)]
    [InlineData("Number", "Number", 0)]
    // Everything else.
    [InlineData("Lower", "Lower", 0)]
    [InlineData("Lower", "Letter", 0)]
    [InlineData("Upper", "Lower", 0)]
    [InlineData("Lower", "White", 10)]
    [InlineData("White", "White", 10)]
    [InlineData("Lower", "NonWord", 8)]
    [InlineData("Lower", "Delimiter", 8)]
    [InlineData("NonWord", "NonWord", 8)]
    [InlineData("Delimiter", "Delimiter", 9)]
    public void BonusFor_FollowsExpectedRules(string previous, string current, int expected)
    {
        s_default.BonusFor(Parse(previous), Parse(current)).ShouldBe(expected);
    }

    [Fact]
    public void PathScheme_AdjustsBoundaryBonuses()
    {
        s_path.BonusFor(CharClass.White, CharClass.Lower).ShouldBe(8);
        s_path.BonusFor(CharClass.Delimiter, CharClass.Lower).ShouldBe(9);
    }

    [Fact]
    public void HistoryScheme_AdjustsBoundaryBonuses()
    {
        s_history.BonusFor(CharClass.White, CharClass.Lower).ShouldBe(8);
        s_history.BonusFor(CharClass.Delimiter, CharClass.Lower).ShouldBe(8);
    }

    [Fact]
    public void BonusAt_StartsWithWhitespaceBoundary()
    {
        s_default.BonusAt("foo", 0).ShouldBe(10);
    }

    [Theory]
    [InlineData("foo", 1, 0)]
    [InlineData("foo", 2, 0)]
    [InlineData("f o", 2, 10)]
    [InlineData("f/o", 2, 9)]
    [InlineData("a.b", 2, 8)]
    public void BonusAt_UsesThePrecedingCharacter(string text, int index, int expected)
    {
        s_default.BonusAt(text, index).ShouldBe(expected);
    }

    private static CharClass Parse(string name) => Enum.Parse<CharClass>(name);
}
