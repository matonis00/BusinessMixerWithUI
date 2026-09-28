using System.Linq;
using Xunit;

namespace BusinessMixerUI.Tests.Models;

public class BusinessMixerSolverTests
{
    private const int TimeLimitSeconds = 10;

    [Fact]
    public void SolveWithRelaxation_SmallInstance_ProducesValidSolution()
    {
        var config = TestConfigs.Create(9, tableSize: 3, rounds: 2);

        var solution = new AdaptiveMixerSolver(config).SolveWithRelaxation(TimeLimitSeconds, maxAttempts: 1);

        Assert.True(solution.Success, solution.Message);
        var validation = new SolutionValidator(config, solution).Validate();
        Assert.True(validation.IsValid, string.Join("\n", validation.Errors));
        Assert.Empty(validation.Warnings);
    }

    [Fact]
    public void SolveWithRelaxation_ForbiddenPair_NeverSitsTogether()
    {
        var config = TestConfigs.Create(9, tableSize: 3, rounds: 2);
        config.AddForbiddenPair(0, 1);
        config.AddForbiddenPair(2, 5);

        var solution = new AdaptiveMixerSolver(config).SolveWithRelaxation(TimeLimitSeconds);

        Assert.True(solution.Success, solution.Message);
        var meetings = TestConfigs.MeetingPairs(solution).ToHashSet();
        Assert.DoesNotContain((0, 1), meetings);
        Assert.DoesNotContain((2, 5), meetings);
        var validation = new SolutionValidator(config, solution).Validate();
        Assert.True(validation.IsValid, string.Join("\n", validation.Errors));
    }

    [Fact]
    public void SolveWithRelaxation_NeededPair_MeetsAtLeastOnce()
    {
        var config = TestConfigs.Create(9, tableSize: 3, rounds: 2);
        config.AddNeededPairs(0, 8);
        config.AddNeededPairs(3, 4);

        var solution = new AdaptiveMixerSolver(config).SolveWithRelaxation(TimeLimitSeconds);

        Assert.True(solution.Success, solution.Message);
        var meetings = TestConfigs.MeetingPairs(solution).ToHashSet();
        Assert.Contains((0, 8), meetings);
        Assert.Contains((3, 4), meetings);
    }

    [Fact]
    public void Constructor_DoesNotRegenerateSameCompanyPairsRemovedByUser()
    {
        var config = TestConfigs.Create(4, tableSize: 2, rounds: 1, company: _ => "A");
        config.GenerateForbiddenPairsFromCompanies();
        config.ForbiddenPairs.Clear(); // user removed all same-company rules

        _ = new BusinessMixerSolver(config, RelaxationLevel.CreateRelaxationHierarchy(2)[0]);

        Assert.Empty(config.ForbiddenPairs);
    }

    [Fact]
    public void SolveWithRelaxation_ForbiddenSelfPairInConfig_StillSolvable()
    {
        var config = TestConfigs.Create(9, tableSize: 3, rounds: 2);
        config.AddForbiddenPair(4, 4);

        var solution = new AdaptiveMixerSolver(config).SolveWithRelaxation(TimeLimitSeconds, maxAttempts: 1);

        Assert.True(solution.Success, solution.Message);
    }

    [Fact]
    public void SolveWithRelaxation_SameCompanyPairsForbidden_AreRespected()
    {
        var config = TestConfigs.Create(9, tableSize: 3, rounds: 2, company: i => $"Firma{i / 3}");
        config.GenerateForbiddenPairsFromCompanies();

        var solution = new AdaptiveMixerSolver(config).SolveWithRelaxation(TimeLimitSeconds);

        Assert.True(solution.Success, solution.Message);
        var validation = new SolutionValidator(config, solution).Validate();
        Assert.True(validation.IsValid, string.Join("\n", validation.Errors));
        Assert.Equal(0, validation.Statistics["Naruszone zabronione pary"]);
    }
}
