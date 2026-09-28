using System.Linq;
using BusinessMixerUI.ViewModels;
using Xunit;

namespace BusinessMixerUI.Tests.ViewModels;

public class ForbiddenPairsViewModelTests
{
    [Fact]
    public void RemoveRule_PairAddedInReverseOrder_IsRemovedFromConfiguration()
    {
        var navigation = TestNavigation.WithConfiguration(TestConfigs.Create(4, 2, 1));
        var vm = new ForbiddenPairsViewModel(navigation);
        vm.SelectedParticipant1 = navigation.Configuration!.Participants[3];
        vm.SelectedParticipant2 = navigation.Configuration.Participants[1];
        vm.AddRuleCommand.Execute(null);
        var pair = Assert.Single(vm.ForbiddenPairs);

        vm.RemoveRuleCommand.Execute(pair);

        Assert.Empty(vm.ForbiddenPairs);
        Assert.Empty(navigation.Configuration.ForbiddenPairs);
    }

    [Fact]
    public void Constructor_DoesNotRestoreRemovedSameCompanyPair()
    {
        var navigation = TestNavigation.WithConfiguration(TestConfigs.Create(4, 2, 1, i => i < 2 ? "A" : $"F{i}"));
        navigation.Configuration!.GenerateForbiddenPairsFromCompanies();
        var vm = new ForbiddenPairsViewModel(navigation);
        vm.RemoveRuleCommand.Execute(Assert.Single(vm.ForbiddenPairs));

        // e.g. "Dalej" to NeededPairs and "Wstecz" back again
        var revisited = new ForbiddenPairsViewModel(navigation);

        Assert.Empty(revisited.ForbiddenPairs);
        Assert.Empty(navigation.Configuration.ForbiddenPairs);
    }
}
