namespace BusinessMixerUI;

public class SolverStrategy
{
    public string Name { get; set; }
    public bool AllowMultipleMeetings { get; set; }
    public int MaxMeetingsPerPair { get; set; } = 1;
    public bool MinimizeRepeatedMeetings { get; set; } = false;
    public bool RelaxTableSizes { get; set; }
    public int MinTableSize { get; set; } = 2;
    public int MaxTableSize { get; set; }
    public int? TimeLimitSeconds { get; set; }

    public SolverStrategy(int tableSize)
    {
        MaxTableSize = tableSize;
    }
}