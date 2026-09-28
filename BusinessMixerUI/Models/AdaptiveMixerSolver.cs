using System;
using System.Collections.Generic;
using System.Threading;

namespace BusinessMixerUI;

public class AdaptiveMixerSolver
{
    private MixerConfiguration _config;
    private List<SolverStrategy> _strategies;

    public AdaptiveMixerSolver(MixerConfiguration config)
    {
        _config = config;
        _strategies = RelaxationLevel.CreateRelaxationHierarchy(config.TableSize);
    }

    public MixerSolution SolveWithRelaxation(int timeLimitPerAttempt = 60, int maxAttempts = 4,
        CancellationToken cancellationToken = default)
    {
        Console.WriteLine("=== SOLVER Z ADAPTACYJNĄ RELAKSACJĄ ===\n");

        for (int attempt = 0; attempt < Math.Min(maxAttempts, _strategies.Count); attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var strategy = _strategies[attempt];
            Console.WriteLine($"Próba {attempt + 1}/{maxAttempts}: {strategy.Name}");
            Console.WriteLine($"  Max spotkań pary: {strategy.MaxMeetingsPerPair}");
            Console.WriteLine($"  Rozmiar stolika: {strategy.MinTableSize}-{strategy.MaxTableSize}");
            Console.WriteLine($"  Limit czasu: {timeLimitPerAttempt}s\n");

            var solver = new BusinessMixerSolver(_config, strategy);
            var solution = solver.Solve(timeLimitPerAttempt, cancellationToken);

            if (solution.Success)
            {
                solution.Message = $"{solution.Message} (Strategia: {strategy.Name})";
                Console.WriteLine($"\n✓ Znaleziono rozwiązanie ze strategią: {strategy.Name}");
                return solution;
            }

            Console.WriteLine($"✗ Nie znaleziono rozwiązania. Próbuję bardziej elastyczną strategię...\n");
        }

        Console.WriteLine("✗ Nie znaleziono rozwiązania nawet z relaksacją ograniczeń.");
        return new MixerSolution { Success = false, Message = "Brak rozwiązania po wszystkich próbach" };
    }
}