using Jar.ViewModel;
using Xunit;

namespace Jar.Tests;

public class MainViewModelTests
{
    [Fact]
    public void DefaultsEnableBuildAndShowDerivedSizes()
    {
        var vm = new MainViewModel();
        Assert.True(vm.BuildCommand.CanExecute(null));
        Assert.False(vm.HasErrors);
        Assert.Equal("67,9 мм", vm.NeckDiameterText);
        Assert.Equal("4", vm.ThreadTurnsText);
    }

    [Fact]
    public void DependentHeightsMarkBothFields()
    {
        var vm = new MainViewModel { NeckHeightText = "19" };
        Assert.False(vm.BuildCommand.CanExecute(null));
        Assert.NotEmpty(vm.GetErrors(nameof(vm.BodyHeightText)));
        Assert.NotEmpty(vm.GetErrors(nameof(vm.NeckHeightText)));
        Assert.Equal("7,5", vm.ThreadTurnsText);
        Assert.Equal("Нарушена зависимость H1 и h1.", vm.ValidationTitle);
        Assert.Equal("Уменьшите h1 до 18 мм или H1 ≥ 76 мм.", vm.ValidationSummary);
        Assert.Equal("76–80 мм", vm.BodyHeightRangeText);
        Assert.Equal("9–18 мм", vm.NeckHeightRangeText);
    }

    [Fact]
    public void ChangingBodyHeightPreservesNeckInputAndClearsErrors()
    {
        var vm = new MainViewModel { NeckHeightText = "19", BodyHeightText = "76" };
        Assert.Equal("19", vm.NeckHeightText);
        Assert.True(vm.BuildCommand.CanExecute(null));
        Assert.Empty(vm.GetErrors(null));
        Assert.Equal("7,5", vm.ThreadTurnsText);
    }

    [Theory]
    [InlineData("")]
    [InlineData("текст")]
    [InlineData("1,2.3")]
    public void InvalidInputStaysVisibleAndBlocksBuild(string value)
    {
        var vm = new MainViewModel { BodyDiameterText = value };
        Assert.Equal(value, vm.BodyDiameterText);
        Assert.NotEmpty(vm.GetErrors(nameof(vm.BodyDiameterText)));
        Assert.Equal("—", vm.NeckDiameterText);
        Assert.False(vm.BuildCommand.CanExecute(null));
    }

    [Theory]
    [InlineData("1,25")]
    [InlineData("1.25")]
    public void DecimalSeparatorsGiveIdenticalTurns(string text)
    {
        var vm = new MainViewModel { ThreadRunoutText = text };
        Assert.False(vm.HasErrors);
        Assert.Equal("4,25", vm.ThreadTurnsText);
    }

    [Fact]
    public void IndependentErrorsRemainUntilEachIsCorrected()
    {
        var vm = new MainViewModel { BodyDiameterText = "abc", ThreadRunoutText = "0,9" };
        Assert.NotEmpty(vm.GetErrors(nameof(vm.BodyDiameterText)));
        Assert.NotEmpty(vm.GetErrors(nameof(vm.ThreadRunoutText)));
        vm.BodyDiameterText = "70";
        Assert.Empty(vm.GetErrors(nameof(vm.BodyDiameterText)));
        Assert.False(vm.BuildCommand.CanExecute(null));
    }

    [Fact]
    public void ResetRestoresEveryFieldAndCommand()
    {
        var vm = new MainViewModel { BodyDiameterText = "", NeckHeightText = "19",
            BodyHeightText = "65", ThreadPitchText = "3", ThreadRunoutText = "0" };
        vm.ResetCommand.Execute(null);
        Assert.Equal(("70", "72", "12", "2", "1,5"), (vm.BodyDiameterText, vm.BodyHeightText,
            vm.NeckHeightText, vm.ThreadPitchText, vm.ThreadRunoutText));
        Assert.True(vm.BuildCommand.CanExecute(null));
    }
}
