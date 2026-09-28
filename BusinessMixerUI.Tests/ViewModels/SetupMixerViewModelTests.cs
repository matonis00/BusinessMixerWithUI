using System.Linq;
using BusinessMixerUI.ViewModels;
using Xunit;

namespace BusinessMixerUI.Tests.ViewModels;

public class SetupMixerViewModelTests
{
    [Fact]
    public void Next_AvoidSameFirms_GeneratesSameCompanyForbiddenPairs()
    {
        var navigation = TestNavigation.WithConfiguration(TestConfigs.Create(4, 2, 1, i => i < 3 ? "A" : "B"));
        var vm = new SetupMixerViewModel(navigation) { AvoidSameFirms = true };

        vm.NextCommand.Execute(null);

        Assert.Equal(new[] { (0, 1), (0, 2), (1, 2) }, navigation.Configuration!.ForbiddenPairs.OrderBy(p => p));
    }

    [Fact]
    public void Next_AvoidSameFirmsUnchecked_RemovesSameCompanyPairsButKeepsManualOnes()
    {
        var navigation = TestNavigation.WithConfiguration(TestConfigs.Create(4, 2, 1, i => i < 2 ? "A" : $"F{i}"));
        var config = navigation.Configuration!;
        config.GenerateForbiddenPairsFromCompanies();
        config.AddForbiddenPair(2, 3);
        var vm = new SetupMixerViewModel(navigation) { AvoidSameFirms = false };

        vm.NextCommand.Execute(null);

        Assert.False(config.AutoForbidSameCompany);
        Assert.Equal((2, 3), Assert.Single(config.ForbiddenPairs));
    }
}
