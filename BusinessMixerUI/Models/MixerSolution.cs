using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace BusinessMixerUI;

public class MixerSolution
{
    public bool Success { get; set; }
    public List<List<List<int>>> Arrangement { get; set; } = new();
    public string Message { get; set; } = "";
    public double SolveTimeSeconds { get; set; }
    public int RepeatedMeetingsCount { get; set; } = 0;

    public void SaveToJson(string filePath)
    {
        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            WriteIndented = true
        };
        string jsonString = JsonSerializer.Serialize(this, options);
        File.WriteAllText(filePath, jsonString);
    }

    public void SaveToExcel(MixerConfiguration config, string filePath, ExportType exportType = ExportType.All)
    {
        var exporter = new ExcelSolutionExporter(config, this);

        switch (exportType)
        {
            case ExportType.Admin:
                exporter.ExportAdminView(filePath);
                break;
            case ExportType.ByTables:
                exporter.ExportByTables(filePath);
                break;
            case ExportType.ByRounds:
                exporter.ExportByRounds(filePath);
                break;
            case ExportType.All:
                exporter.ExportAll(filePath);
                break;
        }
    }

    public enum ExportType
    {
        Admin,
        ByTables,
        ByRounds,
        All
    }

    public static MixerSolution LoadFromJson(string filePath)
    {
        string jsonString = File.ReadAllText(filePath);
        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            WriteIndented = true
        };
        return JsonSerializer.Deserialize<MixerSolution>(jsonString, options)
            ?? throw new InvalidDataException($"Plik nie zawiera rozwiązania: {filePath}");
    }

    /*public void PrintSolution(MixerConfiguration config)
    {
        if (!Success)
        {
            Console.WriteLine($"Nie znaleziono rozwiązania: {Message}");
            Console.WriteLine($"Czas poszukiwania: {SolveTimeSeconds:F2} sekund");
            return;
        }

        Console.WriteLine("\n=== ROZWIĄZANIE ===\n");
        Console.WriteLine($"Czas poszukiwania: {SolveTimeSeconds:F2} sekund\n");

        for (int round = 0; round < Arrangement.Count; round++)
        {
            Console.WriteLine($"RUNDA {round + 1}:");
            for (int table = 0; table < Arrangement[round].Count; table++)
            {
                Console.Write($"  Stolik {table + 1}: ");
                var participants = Arrangement[round][table]
                    .Select(id => config.Participants.First(p => p.Id == id));
                Console.WriteLine(string.Join(", ", participants.Select(p => p.FirstName+" "+p.LastName)));
            }
            Console.WriteLine();
        }
    }*/
}