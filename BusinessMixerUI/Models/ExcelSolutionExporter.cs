using System;
using System.IO;
using System.Linq;
using ClosedXML.Excel;

namespace BusinessMixerUI;

public class ExcelSolutionExporter
{
    private readonly MixerConfiguration _config;
    private readonly MixerSolution _solution;

    public ExcelSolutionExporter(MixerConfiguration config, MixerSolution solution)
    {
        _config = config;
        _solution = solution;
    }

    #region Wariant 1: Administrator - jeden arkusz z wszystkimi uczestnikami

    public void ExportAdminView(string filePath)
    {
        if (!_solution.Success)
        {
            throw new InvalidOperationException("Nie można wyeksportować - brak rozwiązania");
        }

        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add("Uczestnicy");

        // Nagłówki
        int col = 1;
        worksheet.Cell(1, col++).Value = "ID";
        worksheet.Cell(1, col++).Value = "Imię";
        worksheet.Cell(1, col++).Value = "Nazwisko";
        worksheet.Cell(1, col++).Value = "Firma";
        worksheet.Cell(1, col++).Value = "Stanowisko";

        // Dodaj kolumny dla każdej rundy
        for (int round = 0; round < _solution.Arrangement.Count; round++)
        {
            worksheet.Cell(1, col++).Value = $"Runda {round + 1}";
        }

        // Formatowanie nagłówków
        var headerRange = worksheet.Range(1, 1, 1, col - 1);
        headerRange.Style.Font.Bold = true;
        headerRange.Style.Fill.BackgroundColor = XLColor.LightBlue;
        headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        headerRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thick;

        // Dane uczestników
        int row = 2;
        foreach (var participant in _config.Participants.OrderBy(p => p.Id))
        {
            col = 1;
            worksheet.Cell(row, col++).Value = participant.Id;
            worksheet.Cell(row, col++).Value = participant.FirstName;
            worksheet.Cell(row, col++).Value = participant.LastName;
            worksheet.Cell(row, col++).Value = participant.Company;
            worksheet.Cell(row, col++).Value = participant.Position;

            // Znajdź numer stolika dla każdej rundy
            for (int roundIdx = 0; roundIdx < _solution.Arrangement.Count; roundIdx++)
            {
                int tableNumber = FindTableForParticipant(participant.Id, roundIdx);
                worksheet.Cell(row, col++).Value = tableNumber;
            }

            // Formatowanie wierszy - co drugi szary
            if (row % 2 == 0)
            {
                worksheet.Range(row, 1, row, col - 1).Style.Fill.BackgroundColor = XLColor.LightGray;
            }

            row++;
        }

        // Dostosuj szerokość kolumn
        worksheet.Columns().AdjustToContents();

        // Dodaj arkusz z metadanymi
        AddMetadataSheet(workbook);

        workbook.SaveAs(filePath);
        /*Console.WriteLine($"✓ Eksport widoku administratora zapisany: {filePath}");*/
    }

    #endregion

    #region Wariant 2: Podział per Stolik

    public void ExportByTables(string filePath)
    {
        if (!_solution.Success)
        {
            throw new InvalidOperationException("Nie można wyeksportować - brak rozwiązania");
        }

        using var workbook = new XLWorkbook();

        // Znajdź maksymalną liczbę stolików
        int maxTables = _solution.Arrangement.Max(round => round.Count);

        for (int tableIdx = 0; tableIdx < maxTables; tableIdx++)
        {
            var worksheet = workbook.Worksheets.Add($"Stolik_{tableIdx + 1}");

            // Nagłówki
            worksheet.Cell(1, 1).Value = "Runda";
            worksheet.Cell(1, 2).Value = "Imię";
            worksheet.Cell(1, 3).Value = "Nazwisko";
            worksheet.Cell(1, 4).Value = "Firma";
            worksheet.Cell(1, 5).Value = "Stanowisko";

            var headerRange = worksheet.Range(1, 1, 1, 5);
            headerRange.Style.Font.Bold = true;
            headerRange.Style.Fill.BackgroundColor = XLColor.LightGreen;
            headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            headerRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thick;

            int row = 2;

            // Iteruj po rundach
            for (int roundIdx = 0; roundIdx < _solution.Arrangement.Count; roundIdx++)
            {
                var round = _solution.Arrangement[roundIdx];

                // Sprawdź czy ten stolik istnieje w tej rundzie
                if (tableIdx >= round.Count)
                    continue;

                var table = round[tableIdx];
                int startRow = row;

                // Dodaj uczestników przy tym stoliku
                foreach (var participantId in table)
                {
                    var participant = _config.Participants.First(p => p.Id == participantId);

                    worksheet.Cell(row, 1).Value = $"Runda {roundIdx + 1}";
                    worksheet.Cell(row, 2).Value = participant.FirstName;
                    worksheet.Cell(row, 3).Value = participant.LastName;
                    worksheet.Cell(row, 4).Value = participant.Company;
                    worksheet.Cell(row, 5).Value = participant.Position;

                    row++;
                }

                // Scal komórki w kolumnie "Runda" dla tej grupy
                if (row - startRow > 1)
                {
                    worksheet.Range(startRow, 1, row - 1, 1).Merge();
                    worksheet.Range(startRow, 1, row - 1, 1).Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                    worksheet.Range(startRow, 1, row - 1, 1).Style.Font.Bold = true;
                }

                // Dodaj obramowanie grupy
                worksheet.Range(startRow, 1, row - 1, 5).Style.Border.OutsideBorder = XLBorderStyleValues.Medium;
                worksheet.Range(startRow, 1, row - 1, 5).Style.Fill.BackgroundColor = 
                    roundIdx % 2 == 0 ? XLColor.White : XLColor.AliceBlue;

                // Pusta linia między rundami
                row++;
            }

            // Dostosuj szerokość kolumn
            worksheet.Columns().AdjustToContents();
            worksheet.Column(1).Width = 15;
            
        }

        // Dodaj arkusz z metadanymi
        AddMetadataSheet(workbook);

        workbook.SaveAs(filePath);
        Console.WriteLine($"✓ Eksport per stolik zapisany: {filePath}");
    }

    #endregion

    #region Wariant 3: Podział per Runda

    public void ExportByRounds(string filePath)
    {
        if (!_solution.Success)
        {
            throw new InvalidOperationException("Nie można wyeksportować - brak rozwiązania");
        }

        using var workbook = new XLWorkbook();

        for (int roundIdx = 0; roundIdx < _solution.Arrangement.Count; roundIdx++)
        {
            var worksheet = workbook.Worksheets.Add($"Runda_{roundIdx + 1}");

            // Nagłówki
            worksheet.Cell(1, 1).Value = "Stolik";
            worksheet.Cell(1, 2).Value = "Imię";
            worksheet.Cell(1, 3).Value = "Nazwisko";
            worksheet.Cell(1, 4).Value = "Firma";
            worksheet.Cell(1, 5).Value = "Stanowisko";

            var headerRange = worksheet.Range(1, 1, 1, 5);
            headerRange.Style.Font.Bold = true;
            headerRange.Style.Fill.BackgroundColor = XLColor.LightCoral;
            headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            headerRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thick;

            int row = 2;
            var round = _solution.Arrangement[roundIdx];

            // Iteruj po stolikach w tej rundzie
            for (int tableIdx = 0; tableIdx < round.Count; tableIdx++)
            {
                var table = round[tableIdx];
                int startRow = row;

                // Dodaj uczestników przy tym stoliku
                foreach (var participantId in table)
                {
                    var participant = _config.Participants.First(p => p.Id == participantId);

                    worksheet.Cell(row, 1).Value = $"Stolik {tableIdx + 1}";
                    worksheet.Cell(row, 2).Value = participant.FirstName;
                    worksheet.Cell(row, 3).Value = participant.LastName;
                    worksheet.Cell(row, 4).Value = participant.Company;
                    worksheet.Cell(row, 5).Value = participant.Position;

                    row++;
                }

                // Scal komórki w kolumnie "Stolik" dla tej grupy
                if (row - startRow > 1)
                {
                    worksheet.Range(startRow, 1, row - 1, 1).Merge();
                    worksheet.Range(startRow, 1, row - 1, 1).Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                    worksheet.Range(startRow, 1, row - 1, 1).Style.Font.Bold = true;
                }

                // Dodaj obramowanie grupy
                worksheet.Range(startRow, 1, row - 1, 5).Style.Border.OutsideBorder = XLBorderStyleValues.Medium;
                worksheet.Range(startRow, 1, row - 1, 5).Style.Fill.BackgroundColor = 
                    tableIdx % 2 == 0 ? XLColor.White : XLColor.Honeydew;

                // Pusta linia między stolikami
                row++;
            }

            // Dostosuj szerokość kolumn
            worksheet.Columns().AdjustToContents();
            worksheet.Column(1).Width = 15;
        }

        // Dodaj arkusz z metadanymi
        AddMetadataSheet(workbook);

        workbook.SaveAs(filePath);
        Console.WriteLine($"✓ Eksport per runda zapisany: {filePath}");
    }

    #endregion

    #region Metody pomocnicze

    private int FindTableForParticipant(int participantId, int roundIndex)
    {
        var round = _solution.Arrangement[roundIndex];
        
        for (int tableIdx = 0; tableIdx < round.Count; tableIdx++)
        {
            if (round[tableIdx].Contains(participantId))
            {
                return tableIdx + 1; // Numeracja od 1
            }
        }

        return 0; // Nie znaleziono (nie powinno się zdarzyć)
    }

    private void AddMetadataSheet(XLWorkbook workbook)
    {
        var metadata = workbook.Worksheets.Add("Informacje");

        int row = 1;

        // Tytuł
        metadata.Cell(row, 1).Value = "BUSINESS MIXER - INFORMACJE O ROZWIĄZANIU";
        metadata.Cell(row, 1).Style.Font.Bold = true;
        metadata.Cell(row, 1).Style.Font.FontSize = 16;
        metadata.Range(row, 1, row, 2).Merge();
        row += 2;

        // Informacje podstawowe
        metadata.Cell(row, 1).Value = "Status:";
        metadata.Cell(row, 2).Value = _solution.Message;
        metadata.Cell(row, 1).Style.Font.Bold = true;
        row++;

        metadata.Cell(row, 1).Value = "Czas rozwiązywania:";
        metadata.Cell(row, 2).Value = $"{_solution.SolveTimeSeconds:F2} sekund";
        metadata.Cell(row, 1).Style.Font.Bold = true;
        row++;

        metadata.Cell(row, 1).Value = "Powtórzone spotkania:";
        metadata.Cell(row, 2).Value = _solution.RepeatedMeetingsCount;
        metadata.Cell(row, 1).Style.Font.Bold = true;
        row += 2;

        // Konfiguracja
        metadata.Cell(row, 1).Value = "KONFIGURACJA:";
        metadata.Cell(row, 1).Style.Font.Bold = true;
        row++;

        metadata.Cell(row, 1).Value = "Liczba uczestników:";
        metadata.Cell(row, 2).Value = _config.Participants.Count;
        row++;

        metadata.Cell(row, 1).Value = "Rozmiar stolika:";
        metadata.Cell(row, 2).Value = _config.TableSize;
        row++;

        metadata.Cell(row, 1).Value = "Liczba rund:";
        metadata.Cell(row, 2).Value = _config.NumberOfRounds;
        row++;

        metadata.Cell(row, 1).Value = "Liczba firm:";
        metadata.Cell(row, 2).Value = _config.Participants.Select(p => p.Company).Distinct().Count();
        row++;

        metadata.Cell(row, 1).Value = "Zabronione pary:";
        metadata.Cell(row, 2).Value = _config.ForbiddenPairs.Count;
        row += 2;

        // Statystyki
        metadata.Cell(row, 1).Value = "STATYSTYKI:";
        metadata.Cell(row, 1).Style.Font.Bold = true;
        row++;

        int totalTables = _solution.Arrangement.Sum(r => r.Count);
        metadata.Cell(row, 1).Value = "Łączna liczba stolików:";
        metadata.Cell(row, 2).Value = totalTables;
        row++;

        var avgTableSize = _solution.Arrangement
            .SelectMany(r => r)
            .Average(t => t.Count);
        metadata.Cell(row, 1).Value = "Średni rozmiar stolika:";
        metadata.Cell(row, 2).Value = $"{avgTableSize:F1}";
        row++;

        metadata.Cell(row, 1).Value = "Data wygenerowania:";
        metadata.Cell(row, 2).Value = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        row++;

        // Formatowanie
        metadata.Columns().AdjustToContents();
        metadata.Column(1).Width = 25;
    }

    #endregion

    #region Metody publiczne - eksport wszystkich wariantów

    public void ExportAll(string baseFileName)
    {
        var directory = Path.GetDirectoryName(baseFileName) ?? ".";
        var fileNameWithoutExt = Path.GetFileNameWithoutExtension(baseFileName);

        ExportAdminView(Path.Combine(directory, $"{fileNameWithoutExt}_admin.xlsx"));
        ExportByTables(Path.Combine(directory, $"{fileNameWithoutExt}_stoliki.xlsx"));
        ExportByRounds(Path.Combine(directory, $"{fileNameWithoutExt}_rundy.xlsx"));

        Console.WriteLine($"\n✓ Wszystkie warianty wyeksportowane do: {directory}");
    }

    #endregion
}