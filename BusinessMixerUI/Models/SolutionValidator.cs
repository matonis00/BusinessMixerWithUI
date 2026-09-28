using System;
using System.Collections.Generic;
using System.Linq;

namespace BusinessMixerUI;

public class SolutionValidator
{
    private MixerConfiguration _config;
    private MixerSolution _solution;

    public SolutionValidator(MixerConfiguration config, MixerSolution solution)
    {
        _config = config;
        _solution = solution;
    }

    public ValidationResult Validate()
    {
        var result = new ValidationResult { IsValid = true };

        // Walidacja 1: Czy rozwiązanie istnieje
        if (!_solution.Success || _solution.Arrangement == null || _solution.Arrangement.Count == 0)
        {
            result.Errors.Add("Brak rozwiązania do walidacji");
            result.IsValid = false;
            return result;
        }

        // Walidacja 2: Liczba rund
        ValidateRoundCount(result);

        // Walidacja 3: Każdy uczestnik występuje raz w każdej rundzie
        ValidateParticipantOccurrence(result);

        // Walidacja 4: Rozmiar stolików
        ValidateTableSizes(result);

        // Walidacja 5: Pary nie spotykają się więcej niż raz
        ValidatePairMeetings(result);

        // Walidacja 6: Zabronione pary nigdy się nie spotykają
        ValidateForbiddenPairs(result);

        // Statystyki
        CalculateStatistics(result);

        return result;
    }

    private void ValidateRoundCount(ValidationResult result)
    {
        if (_solution.Arrangement.Count != _config.NumberOfRounds)
        {
            result.Errors.Add($"Nieprawidłowa liczba rund: oczekiwano {_config.NumberOfRounds}, otrzymano {_solution.Arrangement.Count}");
            result.IsValid = false;
        }
    }

    private void ValidateParticipantOccurrence(ValidationResult result)
    {
        int numParticipants = _config.Participants.Count;

        for (int round = 0; round < _solution.Arrangement.Count; round++)
        {
            var participantsInRound = new HashSet<int>();

            foreach (var table in _solution.Arrangement[round])
            {
                foreach (var participantId in table)
                {
                    if (participantId < 0 || participantId >= numParticipants)
                    {
                        result.Errors.Add($"Runda {round + 1}: Nieprawidłowe ID uczestnika: {participantId}");
                        result.IsValid = false;
                    }
                    else if (participantsInRound.Contains(participantId))
                    {
                        var participant = _config.Participants[participantId];
                        result.Errors.Add($"Runda {round + 1}: Uczestnik '{participant.FirstName} {participant.LastName}' (ID: {participantId}) występuje więcej niż raz");
                        result.IsValid = false;
                    }
                    else
                    {
                        participantsInRound.Add(participantId);
                    }
                }
            }

            // Sprawdź czy wszyscy uczestnicy są w rundzie
            if (participantsInRound.Count != numParticipants)
            {
                result.Errors.Add($"Runda {round + 1}: Brakuje uczestników (jest {participantsInRound.Count}, powinno być {numParticipants})");
                result.IsValid = false;

                // Znajdź brakujących
                for (int i = 0; i < numParticipants; i++)
                {
                    if (!participantsInRound.Contains(i))
                    {
                        result.Errors.Add($"  Brakuje uczestnika: '{_config.Participants[i].FirstName} {_config.Participants[i].LastName}' (ID: {i})");
                    }
                }
            }
        }
    }

    private void ValidateTableSizes(ValidationResult result)
    {
        for (int round = 0; round < _solution.Arrangement.Count; round++)
        {
            for (int tableIdx = 0; tableIdx < _solution.Arrangement[round].Count; tableIdx++)
            {
                var table = _solution.Arrangement[round][tableIdx];
                int tableSize = table.Count;

                if (tableSize < 2)
                {
                    result.Errors.Add($"Runda {round + 1}, Stolik {tableIdx + 1}: Zbyt mało osób ({tableSize})");
                    result.IsValid = false;
                }
                else if (tableSize > _config.TableSize)
                {
                    result.Errors.Add($"Runda {round + 1}, Stolik {tableIdx + 1}: Zbyt dużo osób ({tableSize}, max: {_config.TableSize})");
                    result.IsValid = false;
                }
                else if (tableSize < _config.TableSize)
                {
                    result.Warnings.Add($"Runda {round + 1}, Stolik {tableIdx + 1}: Niepełny stolik ({tableSize}/{_config.TableSize})");
                }
            }
        }
    }

    private void ValidatePairMeetings(ValidationResult result)
    {
        int numParticipants = _config.Participants.Count;
        var pairMeetings = new Dictionary<(int, int), List<int>>();

        for (int round = 0; round < _solution.Arrangement.Count; round++)
        {
            foreach (var table in _solution.Arrangement[round])
            {
                for (int i = 0; i < table.Count; i++)
                {
                    for (int j = i + 1; j < table.Count; j++)
                    {
                        int p1 = Math.Min(table[i], table[j]);
                        int p2 = Math.Max(table[i], table[j]);
                        var pair = (p1, p2);

                        if (!pairMeetings.ContainsKey(pair))
                        {
                            pairMeetings[pair] = new List<int>();
                        }
                        pairMeetings[pair].Add(round + 1);
                    }
                }
            }
        }

        // Sprawdź pary spotykające się więcej niż raz
        int repeatedPairsCount = 0;
        int totalExtraMeetings = 0;
    
        foreach (var kvp in pairMeetings.Where(kv => kv.Value.Count > 1))
        {
            repeatedPairsCount++;
            totalExtraMeetings += kvp.Value.Count - 1;
        
            var p1Name = _config.Participants[kvp.Key.Item1].FirstName + " " + _config.Participants[kvp.Key.Item1].LastName;
            var p2Name = _config.Participants[kvp.Key.Item2].FirstName + " " + _config.Participants[kvp.Key.Item2].LastName;
            var rounds = string.Join(", ", kvp.Value);
        
            result.Warnings.Add(
                $"Para '{p1Name}' i '{p2Name}' spotyka się {kvp.Value.Count} razy (rundy: {rounds})"
            );
        }

        result.Statistics["Liczba unikalnych spotkań par"] = pairMeetings.Count;
        result.Statistics["Par spotykających się wielokrotnie"] = repeatedPairsCount;
        result.Statistics["Suma dodatkowych spotkań"] = totalExtraMeetings;
    }

    private void ValidateForbiddenPairs(ValidationResult result)
    {
        int violationCount = 0;

        for (int round = 0; round < _solution.Arrangement.Count; round++)
        {
            foreach (var table in _solution.Arrangement[round])
            {
                // Sprawdź wszystkie pary przy tym stoliku
                for (int i = 0; i < table.Count; i++)
                {
                    for (int j = i + 1; j < table.Count; j++)
                    {
                        int p1 = Math.Min(table[i], table[j]);
                        int p2 = Math.Max(table[i], table[j]);

                        if (_config.ForbiddenPairs.Contains((p1, p2)))
                        {
                            var p1Name = _config.Participants[p1].FirstName + " " + _config.Participants[p1].LastName;
                            var p2Name = _config.Participants[p2].FirstName + " " + _config.Participants[p2].LastName;
                            result.Errors.Add($"Runda {round + 1}: Zabroniona para '{p1Name}' i '{p2Name}' siedzi razem");
                            result.IsValid = false;
                            violationCount++;
                        }
                    }
                }
            }
        }

        if (violationCount == 0)
        {
            result.Statistics["Naruszone zabronione pary"] = 0;
        }
        else
        {
            result.Statistics["Naruszone zabronione pary"] = violationCount;
        }
    }

    private void CalculateStatistics(ValidationResult result)
    {
        result.Statistics["Liczba uczestników"] = _config.Participants.Count;
        result.Statistics["Liczba rund"] = _solution.Arrangement.Count;
        result.Statistics["Liczba zabronionych par"] = _config.ForbiddenPairs.Count;

        int totalTables = _solution.Arrangement.Sum(round => round.Count);
        result.Statistics["Łączna liczba stolików"] = totalTables;

        int totalSeats = _solution.Arrangement.Sum(round => round.Sum(table => table.Count));
        result.Statistics["Łączna liczba miejsc"] = totalSeats;
    }

    public static ValidationResult ValidateFromFiles(string configPath, string solutionPath)
    {
        var config = MixerConfiguration.LoadFromJson(configPath);
        config.GenerateForbiddenPairsFromCompanies();
        
        var solution = MixerSolution.LoadFromJson(solutionPath);
        
        var validator = new SolutionValidator(config, solution);
        return validator.Validate();
    }
}