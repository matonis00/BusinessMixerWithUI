using System;
using System.Collections.Generic;
using System.Linq;

namespace BusinessMixerUI;

// Szybkie sprawdzenie warunków koniecznych, zanim strategia trafi do CP-SAT.
// CP-SAT często nie potrafi szybko udowodnić niewykonalności i liczy do limitu czasu.
public static class FeasibilityAnalyzer
{
    public static List<string> FindBlockers(MixerConfiguration config, SolverStrategy strategy)
    {
        var blockers = new List<string>();

        int numParticipants = config.Participants.Count;
        int numRounds = config.NumberOfRounds;
        if (numParticipants == 0 || strategy.MaxTableSize <= 0) return blockers;

        int numTables = (int)Math.Ceiling((double)numParticipants / strategy.MaxTableSize);

        // Każdy stolik musi mieć co najmniej MinTableSize osób
        if (numTables * strategy.MinTableSize > numParticipants)
        {
            blockers.Add($"Za mało osób ({numParticipants}), by zapełnić {numTables} stolików " +
                         $"po min. {strategy.MinTableSize} osób.");
        }

        // Osoby z jednej firmy muszą siedzieć przy różnych stolikach w każdej rundzie
        if (config.AutoForbidSameCompany)
        {
            var largestCompany = config.Participants
                .Where(p => !string.IsNullOrEmpty(p.Company))
                .GroupBy(p => p.Company)
                .OrderByDescending(g => g.Count())
                .FirstOrDefault();

            if (largestCompany != null && largestCompany.Count() > numTables)
            {
                blockers.Add($"Firma \"{largestCompany.Key}\" ma {largestCompany.Count()} osób, " +
                             $"a stolików jest tylko {numTables}.");
            }
        }

        if (strategy.MaxMeetingsPerPair == 1)
        {
            // Osoby przy jednym stoliku w kolejnej rundzie muszą pochodzić z różnych stolików
            // poprzedniej rundy, więc stolik nie może mieć więcej osób niż jest stolików.
            int largestTable = (int)Math.Ceiling((double)numParticipants / numTables);
            if (numRounds >= 2 && largestTable > numTables)
            {
                blockers.Add($"Przy max 1 spotkaniu na parę stolik nie może mieć więcej osób niż jest stolików " +
                             $"({largestTable} > {numTables}).");
            }

            // Każda osoba musi poznać co najmniej R * (MinTableSize - 1) różnych, dozwolonych osób
            var forbiddenCount = new int[numParticipants];
            foreach (var (id1, id2) in config.ForbiddenPairs)
            {
                if (id1 < numParticipants) forbiddenCount[id1]++;
                if (id2 < numParticipants) forbiddenCount[id2]++;
            }

            int neededMeetings = numRounds * (strategy.MinTableSize - 1);
            var blockedParticipant = config.Participants
                .FirstOrDefault(p => neededMeetings > numParticipants - 1 - forbiddenCount[p.Id]);
            if (blockedParticipant != null)
            {
                blockers.Add($"{blockedParticipant.FirstName} {blockedParticipant.LastName} nie ma wystarczająco " +
                             $"wielu dozwolonych osób do poznania (potrzeba {neededMeetings}).");
            }
        }

        return blockers;
    }
}
