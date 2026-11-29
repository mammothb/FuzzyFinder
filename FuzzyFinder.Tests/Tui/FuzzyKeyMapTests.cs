using FuzzyFinder.Tui;
using Terminal.Gui.Input;

namespace FuzzyFinder.Tests.Tui;

/// <summary>
/// The key bindings.
/// </summary>
public class FuzzyKeyMapTests
{
    [Theory]
    [InlineData(FuzzyAction.Accept)]
    [InlineData(FuzzyAction.Abort)]
    [InlineData(FuzzyAction.ClearQuery)]
    [InlineData(FuzzyAction.DeleteWord)]
    [InlineData(FuzzyAction.Toggle)]
    [InlineData(FuzzyAction.ToggleAll)]
    [InlineData(FuzzyAction.Reverse)]
    public void ActionFor_MapsTheDefaultBindings(FuzzyAction action)
    {
        FuzzyKeyMap map = FuzzyKeyMap.Default;
        Key key = action switch
        {
            FuzzyAction.Accept => Key.Enter,
            FuzzyAction.Abort => Key.Esc,
            FuzzyAction.ClearQuery => Key.U.WithCtrl,
            FuzzyAction.DeleteWord => Key.W.WithCtrl,
            FuzzyAction.Toggle => Key.Tab,
            FuzzyAction.ToggleAll => Key.Space.WithCtrl,
            FuzzyAction.Reverse => Key.R.WithCtrl,
            _ => Key.Enter,
        };

        map.ActionFor(key).ShouldBe(action);
    }

    [Fact]
    public void ActionFor_ReturnsNull_ForAnUnboundKey()
    {
        FuzzyKeyMap.Default.ActionFor(Key.Q).ShouldBeNull();
    }

    [Fact]
    public void ActionFor_UsesTheConfiguredBindings()
    {
        FuzzyKeyMap map = FuzzyKeyMap.Default with { Accept = Key.F5 };

        map.ActionFor(Key.F5).ShouldBe(FuzzyAction.Accept);
        map.ActionFor(Key.Enter).ShouldBeNull();
    }
}
