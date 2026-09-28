using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace BusinessMixerUI;

public class MixerConfiguration
{
    public List<Participant> Participants { get; set; } = new();
    public int TableSize { get; set; }
    public int NumberOfRounds { get; set; }

    public bool AutoForbidSameCompany { get; set; } = true;
    
    [JsonIgnore]
    public HashSet<(int, int)> ForbiddenPairs { get; set; } = new();
    
    [JsonIgnore]
    public HashSet<(int, int)> NeededPairs { get; set; } = new();
    
    
    // Dla serializacji JSON
    public List<int[]> ForbiddenPairsList 
    { 
        get => ForbiddenPairs.Select(p => new int[] { p.Item1, p.Item2 }).ToList();
        set 
        {
            ForbiddenPairs = new HashSet<(int, int)>();
            if (value != null)
            {
                foreach (var pair in value)
                {
                    if (pair.Length == 2)
                    {
                        AddForbiddenPair(pair[0], pair[1]);
                    }
                }
            }
        }
    }
    
    // Dla serializacji JSON
    public List<int[]> NeededPairsList 
    { 
        get => NeededPairs.Select(p => new int[] { p.Item1, p.Item2 }).ToList();
        set 
        {
            NeededPairs = new HashSet<(int, int)>();
            if (value != null)
            {
                foreach (var pair in value)
                {
                    if (pair.Length == 2)
                    {
                        AddNeededPairs(pair[0], pair[1]);
                    }
                }
            }
        }
    }


    public void AddForbiddenPair(int participantId1, int participantId2)
    {
        int min = Math.Min(participantId1, participantId2);
        int max = Math.Max(participantId1, participantId2);
        ForbiddenPairs.Add((min, max));
    }
    
    public void AddNeededPairs(int participantId1, int participantId2)
    {
        int min = Math.Min(participantId1, participantId2);
        int max = Math.Max(participantId1, participantId2);
        NeededPairs.Add((min, max));
    }

    public void GenerateForbiddenPairsFromCompanies()
    {
        if (!AutoForbidSameCompany) return;

        var participantsByCompany = Participants
            .Where(p => !string.IsNullOrEmpty(p.Company))
            .GroupBy(p => p.Company);

        foreach (var group in participantsByCompany)
        {
            var companyParticipants = group.ToList();
            for (int i = 0; i < companyParticipants.Count; i++)
            {
                for (int j = i + 1; j < companyParticipants.Count; j++)
                {
                    AddForbiddenPair(companyParticipants[i].Id, companyParticipants[j].Id);
                }
            }
        }
    }
    
    public static MixerConfiguration LoadFromExcel(
        string filePath, 
        int tableSize, 
        int numberOfRounds,
        bool autoForbidSameCompany = true)
    {
        return ExcelConfigurationLoader.LoadFromExcel(
            filePath, 
            tableSize, 
            numberOfRounds, 
            autoForbidSameCompany
        );
    }
    
    public void SaveToExcel(string filePath, bool includeMetadata = true)
    {
        ExcelConfigurationLoader.SaveConfigurationToExcel(this, filePath, includeMetadata);
    }
    
    public static MixerConfiguration LoadFromJson(string filePath)
    {
        string jsonString = File.ReadAllText(filePath);
        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            WriteIndented = true
        };
        return JsonSerializer.Deserialize<MixerConfiguration>(jsonString, options);
    }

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
}