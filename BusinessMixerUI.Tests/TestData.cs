using System;
using System.Collections.Generic;
using System.IO;
using ClosedXML.Excel;

namespace BusinessMixerUI.Tests;

/// <summary>
/// A temporary file under %TEMP% that is deleted on Dispose.
/// </summary>
public sealed class TempFile : IDisposable
{
    public string Path { get; }

    private TempFile(string path)
    {
        Path = path;
    }

    public static TempFile WithExtension(string extension)
    {
        var path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"bm_test_{Guid.NewGuid():N}{extension}");
        return new TempFile(path);
    }

    /// <summary>
    /// Creates an .xlsx file whose first worksheet contains the given rows (row 0 = headers).
    /// A null row leaves that worksheet row empty.
    /// </summary>
    public static TempFile Excel(params string[]?[] rows)
    {
        var file = WithExtension(".xlsx");
        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add("Uczestnicy");
        for (int r = 0; r < rows.Length; r++)
        {
            var row = rows[r];
            if (row == null) continue;
            for (int c = 0; c < row.Length; c++)
            {
                worksheet.Cell(r + 1, c + 1).Value = row[c];
            }
        }
        workbook.SaveAs(file.Path);
        return file;
    }

    public void Dispose()
    {
        try
        {
            File.Delete(Path);
        }
        catch (IOException)
        {
        }
    }
}

public static class TestConfigs
{
    /// <summary>
    /// Participants with IDs 0..count-1, each from a different company unless companies are given.
    /// </summary>
    public static MixerConfiguration Create(int count, int tableSize, int rounds, Func<int, string>? company = null)
    {
        var config = new MixerConfiguration
        {
            TableSize = tableSize,
            NumberOfRounds = rounds,
            AutoForbidSameCompany = true
        };
        for (int i = 0; i < count; i++)
        {
            config.Participants.Add(new Participant(i, $"Imie{i}", $"Nazwisko{i}", company?.Invoke(i) ?? $"Firma{i}", "Stanowisko"));
        }
        return config;
    }

    public static IEnumerable<(int, int)> MeetingPairs(MixerSolution solution)
    {
        foreach (var round in solution.Arrangement)
        {
            foreach (var table in round)
            {
                for (int i = 0; i < table.Count; i++)
                {
                    for (int j = i + 1; j < table.Count; j++)
                    {
                        yield return MinMax(table[i], table[j]);
                    }
                }
            }
        }
    }

    private static (int, int) MinMax(int a, int b) => (Math.Min(a, b), Math.Max(a, b));
}
