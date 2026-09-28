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


    // Pary są zawsze przechowywane jako (min, max)
    public static (int, int) NormalizePair(int participantId1, int participantId2)
    {
        return (Math.Min(participantId1, participantId2), Math.Max(participantId1, participantId2));
    }

    public void AddForbiddenPair(int participantId1, int participantId2)
    {
        // Para z samą sobą czyniłaby model niespełnialnym
        if (participantId1 == participantId2) return;
        ForbiddenPairs.Add(NormalizePair(participantId1, participantId2));
    }

    public void AddNeededPairs(int participantId1, int participantId2)
    {
        if (participantId1 == participantId2) return;
        NeededPairs.Add(NormalizePair(participantId1, participantId2));
    }

    public bool RemoveForbiddenPair(int participantId1, int participantId2)
    {
        return ForbiddenPairs.Remove(NormalizePair(participantId1, participantId2));
    }

    public bool RemoveNeededPair(int participantId1, int participantId2)
    {
        return NeededPairs.Remove(NormalizePair(participantId1, participantId2));
    }

    public void GenerateForbiddenPairsFromCompanies()
    {
        if (!AutoForbidSameCompany) return;

        foreach (var (id1, id2) in GetSameCompanyPairs())
        {
            AddForbiddenPair(id1, id2);
        }
    }

    public void RemoveForbiddenPairsFromCompanies()
    {
        foreach (var (id1, id2) in GetSameCompanyPairs())
        {
            RemoveForbiddenPair(id1, id2);
        }
    }

    private IEnumerable<(int, int)> GetSameCompanyPairs()
    {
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
                    yield return (companyParticipants[i].Id, companyParticipants[j].Id);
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
        return JsonSerializer.Deserialize<MixerConfiguration>(jsonString, options)
            ?? throw new InvalidDataException($"Plik nie zawiera konfiguracji: {filePath}");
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