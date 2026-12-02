using System;
using System.Collections.Generic;

namespace BusinessMixerUI;

public class RelaxationLevel
{
    public static List<SolverStrategy> CreateRelaxationHierarchy(int tableSize)
    {
        return new List<SolverStrategy>
        {
            // Poziom 0: Idealne - każda para max 1 raz
            new SolverStrategy(tableSize)
            {
                Name = "Idealne (max 1 spotkanie na parę)",
                AllowMultipleMeetings = false,
                MaxMeetingsPerPair = 1,
                MinimizeRepeatedMeetings = false,
                RelaxTableSizes = false,
                MinTableSize = Math.Max(2, tableSize - 1),
                MaxTableSize = tableSize,
                // Bez funkcji celu CP-SAT liczy do limitu, jeśli nie znajdzie rozwiązania
                TimeLimitSeconds = 60
            },

            // Poziom 2: Do 2 spotkań, ale MINIMALIZUJ ich liczbę
            new SolverStrategy(tableSize)
            {
                Name = "Do 2 spotkań (minimalizowane)",
                AllowMultipleMeetings = true,
                MaxMeetingsPerPair = 2,
                MinimizeRepeatedMeetings = true, // 🎯 TUTAJ!
                RelaxTableSizes = true,
                MinTableSize = Math.Max(2, tableSize - 1),
                MaxTableSize = tableSize
            },
            
            // Poziom 3: Do 3 spotkań, również minimalizowane
            new SolverStrategy(tableSize)
            {
                Name = "Do 3 spotkań (minimalizowane)",
                AllowMultipleMeetings = true,
                MaxMeetingsPerPair = 3,
                MinimizeRepeatedMeetings = true,
                RelaxTableSizes = true,
                MinTableSize = Math.Max(2, tableSize - 1),
                MaxTableSize = tableSize
            },
            
            // Poziom 4: Elastyczne stoliki, wciąż max 1 spotkanie
            new SolverStrategy(tableSize)
            {
            Name = "Elastyczne stoliki (max 2 spotkanie)",
            AllowMultipleMeetings = false,
            MaxMeetingsPerPair = 2,
            MinimizeRepeatedMeetings = false,
            RelaxTableSizes = true,
            MinTableSize = Math.Max(2, tableSize - 2),
            MaxTableSize = tableSize + 2
            }
        };
    }
}