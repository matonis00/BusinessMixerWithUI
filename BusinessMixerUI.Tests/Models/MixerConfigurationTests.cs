using System.Linq;
using Xunit;

namespace BusinessMixerUI.Tests.Models;

public class MixerConfigurationTests
{
    [Fact]
    public void AddForbiddenPair_BothOrders_StoresSingleMinMaxPair()
    {
        var config = new MixerConfiguration();

        config.AddForbiddenPair(3, 1);
        config.AddForbiddenPair(1, 3);

        Assert.Equal((1, 3), Assert.Single(config.ForbiddenPairs));
    }

    [Fact]
    public void AddNeededPairs_BothOrders_StoresSingleMinMaxPair()
    {
        var config = new MixerConfiguration();

        config.AddNeededPairs(7, 2);
        config.AddNeededPairs(2, 7);

        Assert.Equal((2, 7), Assert.Single(config.NeededPairs));
    }

    [Fact]
    public void AddForbiddenPair_Duplicates_AreStoredOnce()
    {
        var config = new MixerConfiguration();

        config.AddForbiddenPair(0, 1);
        config.AddForbiddenPair(0, 1);
        config.AddForbiddenPair(0, 2);

        Assert.Equal(2, config.ForbiddenPairs.Count);
    }

    [Fact]
    public void AddPair_SameParticipantTwice_IsIgnored()
    {
        var config = new MixerConfiguration();

        config.AddForbiddenPair(2, 2);
        config.AddNeededPairs(4, 4);

        Assert.Empty(config.ForbiddenPairs);
        Assert.Empty(config.NeededPairs);
    }

    [Fact]
    public void ForbiddenPairsList_Setter_NormalizesAndSkipsMalformedEntries()
    {
        var config = new MixerConfiguration
        {
            ForbiddenPairsList = new() { new[] { 5, 4 }, new[] { 4, 5 }, new[] { 1 }, new[] { 1, 2, 3 } }
        };

        Assert.Equal((4, 5), Assert.Single(config.ForbiddenPairs));
    }

    [Fact]
    public void GenerateForbiddenPairsFromCompanies_SameCompany_AddsAllPairsWithinCompany()
    {
        var config = TestConfigs.Create(5, 3, 1, i => i < 3 ? "A" : i == 3 ? "B" : "");

        config.GenerateForbiddenPairsFromCompanies();

        Assert.Equal(new[] { (0, 1), (0, 2), (1, 2) }, config.ForbiddenPairs.OrderBy(p => p));
    }

    [Fact]
    public void GenerateForbiddenPairsFromCompanies_OptionDisabled_AddsNothing()
    {
        var config = TestConfigs.Create(3, 3, 1, _ => "A");
        config.AutoForbidSameCompany = false;

        config.GenerateForbiddenPairsFromCompanies();

        Assert.Empty(config.ForbiddenPairs);
    }
}
