using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Google.OrTools.Sat;

namespace BusinessMixerUI;

public class BusinessMixerSolver
{
    private MixerConfiguration _config;
    private SolverStrategy _strategy;
    private CpModel _model = new();
    private Dictionary<(int, int, int), IntVar> _tableAssignment = new();

    public BusinessMixerSolver(MixerConfiguration config, SolverStrategy strategy)
    {
        _config = config;
        _strategy = strategy;
    }

    public MixerSolution Solve(int timeLimitSeconds = 60, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        _model = new CpModel();
        _tableAssignment = new Dictionary<(int, int, int), IntVar>();

        int numParticipants = _config.Participants.Count;
        int numTables = (int)Math.Ceiling((double)numParticipants / _strategy.MaxTableSize);
        int numRounds = _config.NumberOfRounds;

        // Decision Variables: Matrix with bool value of 1 if Participant p sits at Table t in Round r
        for (int p = 0; p < numParticipants; p++)
        {
            for (int r = 0; r < numRounds; r++)
            {
                for (int t = 0; t < numTables; t++)
                {
                    _tableAssignment[(p, r, t)] = _model.NewBoolVar($"p{p}_r{r}_t{t}");
                }
            }
        }

        // Constraint 1: Each participant sits at only one table at given round
        for (int p = 0; p < numParticipants; p++)
        {
            for (int r = 0; r < numRounds; r++)
            {
                var tableVars = new IntVar[numTables];
                for (int t = 0; t < numTables; t++)
                {
                    tableVars[t] = _tableAssignment[(p, r, t)];
                }
                _model.Add(LinearExpr.Sum(tableVars) == 1);
            }
        }

        // Constraint 2: Each table have limited size
        for (int r = 0; r < numRounds; r++)
        {
            for (int t = 0; t < numTables; t++)
            {
                var participantsAtTable = new IntVar[numParticipants];
                for (int p = 0; p < numParticipants; p++)
                {
                    participantsAtTable[p] = _tableAssignment[(p, r, t)];
                }
                _model.AddLinearConstraint(
                    LinearExpr.Sum(participantsAtTable),
                    _strategy.MinTableSize,
                    _strategy.MaxTableSize
                );
            }
        }

        // Constraint 3: Max of one meeting between 2 individuals or optymalization
        var pairPenalties = new List<IntVar>(); // Lista kar za powtórzone spotkania

        for (int p1 = 0; p1 < numParticipants; p1++)
        {
            // Budowa modelu dla dużych grup trwa - sprawdzaj anulowanie
            cancellationToken.ThrowIfCancellationRequested();

            for (int p2 = p1 + 1; p2 < numParticipants; p2++)
            {
                var meetingVars = new List<IntVar>();

                for (int r = 0; r < numRounds; r++)
                {
                    for (int t = 0; t < numTables; t++)
                    {
                        var bothAtTable = _model.NewBoolVar($"together_p{p1}_p{p2}_r{r}_t{t}");
                        _model.AddMultiplicationEquality(
                            bothAtTable,
                            new IntVar[] { _tableAssignment[(p1, r, t)], _tableAssignment[(p2, r, t)] }
                        );
                        meetingVars.Add(bothAtTable);
                    }
                }

                // Mox of one meeting between p1 and p2
                var totalMeetings = _model.NewIntVar(0, _strategy.MaxMeetingsPerPair,
                    $"total_meetings_p{p1}_p{p2}");
                _model.Add(totalMeetings == LinearExpr.Sum(meetingVars.ToArray()));

                // Hard constraint: max MaxMeetingsPerPair 
                _model.Add(totalMeetings <= _strategy.MaxMeetingsPerPair);

                // Soft constraint if choosen in strategy
                if (_strategy.MinimizeRepeatedMeetings)
                {
                    var penalty = _model.NewIntVar(0, _strategy.MaxMeetingsPerPair - 1,
                        $"penalty_p{p1}_p{p2}");

                    var squaredPenalty = _model.NewIntVar(0,
                        (_strategy.MaxMeetingsPerPair - 1) * (_strategy.MaxMeetingsPerPair - 1),
                        $"squared_penalty_p{p1}_p{p2}");

                    _model.AddMultiplicationEquality(squaredPenalty,
                        new IntVar[] { penalty, penalty });

                    pairPenalties.Add(squaredPenalty);
                }
            }
        }

        // Constraint 4: Forbidden Pairs
        foreach (var (id1, id2) in _config.ForbiddenPairs)
        {
            for (int r = 0; r < numRounds; r++)
            {
                for (int t = 0; t < numTables; t++)
                {
                    _model.Add(
                        LinearExpr.Sum(new IntVar[] {
                        _tableAssignment[(id1, r, t)],
                        _tableAssignment[(id2, r, t)]
                        }) <= 1
                    );
                }
            }
        }

        // Constraint 4: Needed Pairs
        foreach (var (id1, id2) in _config.NeededPairs)
        {
            var meetingVars = new List<IntVar>();
            for (int r = 0; r < numRounds; r++)
            {
                for (int t = 0; t < numTables; t++)
                {
                    var bothAtTable = _model.NewBoolVar($"together_p{id1}_p{id2}_r{r}_t{t}_np");
                    _model.AddMultiplicationEquality(
                        bothAtTable,
                        new IntVar[] { _tableAssignment[(id1, r, t)], _tableAssignment[(id2, r, t)] }
                    );
                    meetingVars.Add(bothAtTable);
                }
            }
            // Mox of one meeting between p1 and p2
            var totalMeetings = _model.NewIntVar(0, _strategy.MaxMeetingsPerPair,
                $"total_meetings_p{id1}_p{id2}_np");
            _model.Add(totalMeetings == LinearExpr.Sum(meetingVars.ToArray()));

            // Hard constraint: max MaxMeetingsPerPair 
            _model.Add(0 < totalMeetings);

        }


        // 🎯 Target function
        if (_strategy.MinimizeRepeatedMeetings && pairPenalties.Count > 0)
        {
            var totalPenalty = LinearExpr.Sum(pairPenalties.ToArray());
            _model.Minimize(totalPenalty);

            Console.WriteLine($"  Optymalizacja: minimalizacja powtórzonych spotkań");
        }

        CpSolver solver = new CpSolver();
        solver.StringParameters = $"max_time_in_seconds:{timeLimitSeconds}";

        cancellationToken.ThrowIfCancellationRequested();

        CpSolverStatus status;
        using (cancellationToken.Register(solver.StopSearch))
        {
            status = solver.Solve(_model);
        }

        // Po anulowaniu wynik jest odrzucany, nawet jeśli solver zdążył coś znaleźć
        cancellationToken.ThrowIfCancellationRequested();

        stopwatch.Stop();

        MixerSolution solution = new MixerSolution();
        solution.SolveTimeSeconds = stopwatch.Elapsed.TotalSeconds;

        if (status == CpSolverStatus.Optimal || status == CpSolverStatus.Feasible)
        {
            solution.Success = true;
            solution.Message = status == CpSolverStatus.Optimal ? "Optymalne" : "Dopuszczalne";

            if (_strategy.MinimizeRepeatedMeetings && pairPenalties.Count > 0)
            {
                long totalRepeated = pairPenalties.Sum(p => solver.Value(p));
                solution.Message += $" (Powtórzenia: {totalRepeated})";
                solution.RepeatedMeetingsCount = (int)totalRepeated; // Dodaj to pole do MixerSolution
            }

            for (int r = 0; r < numRounds; r++)
            {
                var roundTables = new List<List<int>>();
                for (int t = 0; t < numTables; t++)
                {
                    var tableParticipants = new List<int>();
                    for (int p = 0; p < numParticipants; p++)
                    {
                        if (solver.Value(_tableAssignment[(p, r, t)]) == 1)
                        {
                            tableParticipants.Add(p);
                        }
                    }
                    if (tableParticipants.Count > 0)
                    {
                        roundTables.Add(tableParticipants);
                    }
                }
                solution.Arrangement.Add(roundTables);
            }
        }
        else
        {
            solution.Success = false;
            solution.Message = $"Status: {status}";
        }

        return solution;
    }
}