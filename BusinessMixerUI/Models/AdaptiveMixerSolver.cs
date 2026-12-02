using System;
using System.Collections.Generic;
using System.Linq;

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

    public MixerSolution SolveWithRelaxation(int timeLimitPerAttempt = 60, int maxAttempts = 4)
    {
        Console.WriteLine("=== SOLVER Z ADAPTACYJNĄ RELAKSACJĄ ===\n");

        // Pary firmowe muszą być w konfiguracji przed analizą wykonalności
        _config.GenerateForbiddenPairsFromCompanies();
        var skippedReasons = new List<string>();

        for (int attempt = 0; attempt < Math.Min(maxAttempts, _strategies.Count); attempt++)
        {
            var strategy = _strategies[attempt];
            int timeLimit = Math.Min(timeLimitPerAttempt, strategy.TimeLimitSeconds ?? timeLimitPerAttempt);
            Console.WriteLine($"Próba {attempt + 1}/{maxAttempts}: {strategy.Name}");
            Console.WriteLine($"  Max spotkań pary: {strategy.MaxMeetingsPerPair}");
            Console.WriteLine($"  Rozmiar stolika: {strategy.MinTableSize}-{strategy.MaxTableSize}");
            Console.WriteLine($"  Limit czasu: {timeLimit}s\n");

            var blockers = FeasibilityAnalyzer.FindBlockers(_config, strategy);
            if (blockers.Count > 0)
            {
                Console.WriteLine("✗ Strategia niewykonalna, pomijam:");
                foreach (var blocker in blockers)
                {
                    Console.WriteLine($"  - {blocker}");
                }
                Console.WriteLine();
                skippedReasons.Add($"{strategy.Name}: {blockers[0]}");
                continue;
            }

            var solver = new BusinessMixerSolver(_config, strategy);
            var solution = solver.Solve(timeLimit);

            if (solution.Success)
            {
                solution.Message = $"{solution.Message} (Strategia: {strategy.Name})";
                Console.WriteLine($"\n✓ Znaleziono rozwiązanie ze strategią: {strategy.Name}");
                return solution;
            }

            Console.WriteLine($"✗ Nie znaleziono rozwiązania ({solution.Message}). Próbuję bardziej elastyczną strategię...\n");
        }

        Console.WriteLine("✗ Nie znaleziono rozwiązania nawet z relaksacją ograniczeń.");
        string message = "Brak rozwiązania po wszystkich próbach";
        if (skippedReasons.Count > 0)
        {
            message += ". Pominięte strategie:\n" + string.Join("\n", skippedReasons.Take(4));
        }
        return new MixerSolution { Success = false, Message = message };
    }
}
