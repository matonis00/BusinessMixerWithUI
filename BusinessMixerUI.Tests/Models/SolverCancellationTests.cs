using System;
using System.Diagnostics;
using System.Threading;
using Xunit;

namespace BusinessMixerUI.Tests.Models;

public class SolverCancellationTests
{
    [Fact]
    public void SolveWithRelaxation_AlreadyCancelledToken_ThrowsImmediately()
    {
        var config = TestConfigs.Create(9, tableSize: 3, rounds: 2);
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        Assert.Throws<OperationCanceledException>(
            () => new AdaptiveMixerSolver(config).SolveWithRelaxation(60, cancellationToken: cts.Token));
    }

    [Fact]
    public void SolveWithRelaxation_CancelledWhileSolving_StopsQuickly()
    {
        // 16 osób, stoliki po 4, 6 rund, każda para max raz: CP-SAT nie rozstrzyga tego w 20 s
        var config = TestConfigs.Create(16, tableSize: 4, rounds: 6);
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(500));
        var stopwatch = Stopwatch.StartNew();

        Assert.ThrowsAny<OperationCanceledException>(
            () => new AdaptiveMixerSolver(config).SolveWithRelaxation(120, cancellationToken: cts.Token));

        stopwatch.Stop();
        Assert.True(stopwatch.Elapsed < TimeSpan.FromSeconds(10),
            $"Solver stopped after {stopwatch.Elapsed.TotalSeconds:F1}s");
    }
}
