using BusinessMixerUI.ViewModels;
using Xunit;

namespace BusinessMixerUI.Tests.ViewModels;

public class NeededPairsViewModelTests
{
    [Fact]
    public void RemoveRule_PairAddedInReverseOrder_IsRemovedFromConfiguration()
    {
        var navigation = TestNavigation.WithConfiguration(TestConfigs.Create(4, 2, 1));
        var vm = new NeededPairsViewModel(navigation);
        vm.SelectedParticipant1 = navigation.Configuration!.Participants[2];
        vm.SelectedParticipant2 = navigation.Configuration.Participants[0];
        vm.AddRuleCommand.Execute(null);
        var pair = Assert.Single(vm.NeededPairs);

        vm.RemoveRuleCommand.Execute(pair);

        Assert.Empty(vm.NeededPairs);
        Assert.Empty(navigation.Configuration.NeededPairs);
    }
}
