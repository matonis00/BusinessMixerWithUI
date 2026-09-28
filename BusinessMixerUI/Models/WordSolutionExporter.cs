using System;
using System.IO;
using System.Linq;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace BusinessMixerUI;

public class WordSolutionExporter
{
    private readonly MixerConfiguration _config;
    private readonly MixerSolution _solution;

    public WordSolutionExporter(MixerConfiguration config, MixerSolution solution)
    {
        _config = config;
        _solution = solution;
    }

    #region Wariant 1: Administrator - widok tabelaryczny

    public void ExportAdminView(string filePath)
    {
        if (!_solution.Success)
        {
            throw new InvalidOperationException("Nie można wyeksportować - brak rozwiązania");
        }

        using var wordDocument = WordprocessingDocument.Create(filePath, WordprocessingDocumentType.Document);
        var mainPart = wordDocument.AddMainDocumentPart();
        mainPart.Document = new Document();
        var body = mainPart.Document.AppendChild(new Body());

        // Tytuł
        AddTitle(body, "Business Mixer - Widok Administratora");
        AddParagraph(body, "");

        // Metadane
        AddMetadataSection(body);
        AddParagraph(body, "");

        // Tabela z uczestnikami
        var table = new Table();
        
        // Właściwości tabeli
        var tableProperties = new TableProperties(
            new TableBorders(
                new TopBorder { Val = BorderValues.Single, Size = 12 },
                new BottomBorder { Val = BorderValues.Single, Size = 12 },
                new LeftBorder { Val = BorderValues.Single, Size = 12 },
                new RightBorder { Val = BorderValues.Single, Size = 12 },
                new InsideHorizontalBorder { Val = BorderValues.Single, Size = 6 },
                new InsideVerticalBorder { Val = BorderValues.Single, Size = 6 }
            )
        );
        table.AppendChild(tableProperties);

        // Nagłówki
        var headerRow = new TableRow();
        AddTableCell(headerRow, "ID", true);
        AddTableCell(headerRow, "Imię", true);
        AddTableCell(headerRow, "Nazwisko", true);
        AddTableCell(headerRow, "Firma", true);
        AddTableCell(headerRow, "Stanowisko", true);
        
        for (int round = 0; round < _solution.Arrangement.Count; round++)
        {
            AddTableCell(headerRow, $"Runda {round + 1}", true);
        }
        table.AppendChild(headerRow);

        // Dane uczestników
        foreach (var participant in _config.Participants.OrderBy(p => p.Id))
        {
            var row = new TableRow();
            AddTableCell(row, participant.Id.ToString());
            AddTableCell(row, participant.FirstName);
            AddTableCell(row, participant.LastName);
            AddTableCell(row, participant.Company);
            AddTableCell(row, participant.Position);

            for (int roundIdx = 0; roundIdx < _solution.Arrangement.Count; roundIdx++)
            {
                int tableNumber = FindTableForParticipant(participant.Id, roundIdx);
                AddTableCell(row, tableNumber.ToString());
            }
            table.AppendChild(row);
        }

        body.AppendChild(table);
        mainPart.Document.Save();
    }

    #endregion

    #region Wariant 2: Podział per Stolik

    public void ExportByTables(string filePath)
    {
        if (!_solution.Success)
        {
            throw new InvalidOperationException("Nie można wyeksportować - brak rozwiązania");
        }

        using var wordDocument = WordprocessingDocument.Create(filePath, WordprocessingDocumentType.Document);
        var mainPart = wordDocument.AddMainDocumentPart();
        mainPart.Document = new Document();
        var body = mainPart.Document.AppendChild(new Body());

        // Tytuł
        AddTitle(body, "Business Mixer - Podział per Stolik");
        AddParagraph(body, "");

        // Metadane
        AddMetadataSection(body);

        // Znajdź maksymalną liczbę stolików
        int maxTables = _solution.Arrangement.Max(round => round.Count);

        for (int tableIdx = 0; tableIdx < maxTables; tableIdx++)
        {
            AddPageBreak(body);
            AddHeading2(body, $"Stolik {tableIdx + 1}");
            AddParagraph(body, "");

            // Iteruj po rundach
            for (int roundIdx = 0; roundIdx < _solution.Arrangement.Count; roundIdx++)
            {
                var round = _solution.Arrangement[roundIdx];

                if (tableIdx >= round.Count)
                    continue;

                var table = round[tableIdx];

                AddHeading3(body, $"Runda {roundIdx + 1}");

                var tableElement = CreateParticipantTable();
                
                foreach (var participantId in table)
                {
                    var participant = _config.Participants.First(p => p.Id == participantId);
                    var row = new TableRow();
                    AddTableCell(row, participant.FirstName);
                    AddTableCell(row, participant.LastName);
                    AddTableCell(row, participant.Company);
                    AddTableCell(row, participant.Position);
                    tableElement.AppendChild(row);
                }

                body.AppendChild(tableElement);
                AddParagraph(body, "");
            }
        }

        mainPart.Document.Save();
    }

    #endregion

    #region Wariant 3: Podział per Runda

    public void ExportByRounds(string filePath)
    {
        if (!_solution.Success)
        {
            throw new InvalidOperationException("Nie można wyeksportować - brak rozwiązania");
        }

        using var wordDocument = WordprocessingDocument.Create(filePath, WordprocessingDocumentType.Document);
        var mainPart = wordDocument.AddMainDocumentPart();
        mainPart.Document = new Document();
        var body = mainPart.Document.AppendChild(new Body());

        // Tytuł
        AddTitle(body, "Business Mixer - Podział per Runda");
        AddParagraph(body, "");

        // Metadane
        AddMetadataSection(body);

        for (int roundIdx = 0; roundIdx < _solution.Arrangement.Count; roundIdx++)
        {
            if (roundIdx > 0)
                AddPageBreak(body);

            AddHeading2(body, $"Runda {roundIdx + 1}");
            AddParagraph(body, "");

            var round = _solution.Arrangement[roundIdx];

            for (int tableIdx = 0; tableIdx < round.Count; tableIdx++)
            {
                var table = round[tableIdx];

                AddHeading3(body, $"Stolik {tableIdx + 1}");

                var tableElement = CreateParticipantTable();
                
                foreach (var participantId in table)
                {
                    var participant = _config.Participants.First(p => p.Id == participantId);
                    var row = new TableRow();
                    AddTableCell(row, participant.FirstName);
                    AddTableCell(row, participant.LastName);
                    AddTableCell(row, participant.Company);
                    AddTableCell(row, participant.Position);
                    tableElement.AppendChild(row);
                }

                body.AppendChild(tableElement);
                AddParagraph(body, "");
            }
        }

        mainPart.Document.Save();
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
                return tableIdx + 1;
            }
        }

        return 0;
    }

    private void AddMetadataSection(Body body)
    {
        AddHeading2(body, "Informacje o rozwiązaniu");
        
        AddParagraph(body, $"Status: {_solution.Message}");
        AddParagraph(body, $"Czas rozwiązywania: {_solution.SolveTimeSeconds:F2} sekund");
        AddParagraph(body, $"Powtórzone spotkania: {_solution.RepeatedMeetingsCount}");
        AddParagraph(body, "");
        
        AddHeading3(body, "Konfiguracja");
        AddParagraph(body, $"Liczba uczestników: {_config.Participants.Count}");
        AddParagraph(body, $"Rozmiar stolika: {_config.TableSize}");
        AddParagraph(body, $"Liczba rund: {_config.NumberOfRounds}");
        AddParagraph(body, $"Liczba firm: {_config.Participants.Select(p => p.Company).Distinct().Count()}");
        AddParagraph(body, $"Zabronione pary: {_config.ForbiddenPairs.Count}");
        AddParagraph(body, "");
        
        AddHeading3(body, "Statystyki");
        int totalTables = _solution.Arrangement.Sum(r => r.Count);
        AddParagraph(body, $"Łączna liczba stolików: {totalTables}");
        
        var avgTableSize = _solution.Arrangement.SelectMany(r => r).Average(t => t.Count);
        AddParagraph(body, $"Średni rozmiar stolika: {avgTableSize:F1}");
        AddParagraph(body, $"Data wygenerowania: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
    }

    private Table CreateParticipantTable()
    {
        var table = new Table();
        
        var tableProperties = new TableProperties(
            new TableBorders(
                new TopBorder { Val = BorderValues.Single, Size = 12 },
                new BottomBorder { Val = BorderValues.Single, Size = 12 },
                new LeftBorder { Val = BorderValues.Single, Size = 12 },
                new RightBorder { Val = BorderValues.Single, Size = 12 },
                new InsideHorizontalBorder { Val = BorderValues.Single, Size = 6 },
                new InsideVerticalBorder { Val = BorderValues.Single, Size = 6 }
            )
        );
        table.AppendChild(tableProperties);

        // Nagłówki
        var headerRow = new TableRow();
        AddTableCell(headerRow, "Imię", true);
        AddTableCell(headerRow, "Nazwisko", true);
        AddTableCell(headerRow, "Firma", true);
        AddTableCell(headerRow, "Stanowisko", true);
        table.AppendChild(headerRow);

        return table;
    }

    private void AddTitle(Body body, string text)
    {
        var paragraph = new Paragraph(
            new ParagraphProperties(
                new ParagraphStyleId { Val = "Title" }
            ),
            new Run(new Text(text))
        );
        body.AppendChild(paragraph);
    }

    private void AddHeading2(Body body, string text)
    {
        var paragraph = new Paragraph(
            new ParagraphProperties(
                new ParagraphStyleId { Val = "Heading2" }
            ),
            new Run(new Text(text))
        );
        body.AppendChild(paragraph);
    }

    private void AddHeading3(Body body, string text)
    {
        var paragraph = new Paragraph(
            new ParagraphProperties(
                new ParagraphStyleId { Val = "Heading3" }
            ),
            new Run(new Text(text))
        );
        body.AppendChild(paragraph);
    }

    private void AddParagraph(Body body, string text)
    {
        var paragraph = new Paragraph(new Run(new Text(text)));
        body.AppendChild(paragraph);
    }

    private void AddPageBreak(Body body)
    {
        var paragraph = new Paragraph(
            new Run(
                new Break { Type = BreakValues.Page }
            )
        );
        body.AppendChild(paragraph);
    }

    private void AddTableCell(TableRow row, string text, bool isHeader = false)
    {
        var cell = new TableCell();
        
        var paragraph = new Paragraph(new Run(new Text(text)));
        
        if (isHeader)
        {
            var runProperties = new RunProperties(new Bold());
            paragraph.InsertAt(new ParagraphProperties(
                new Justification { Val = JustificationValues.Center }
            ), 0);
            paragraph.GetFirstChild<Run>()?.InsertAt(runProperties, 0);
        }
        
        cell.Append(paragraph);
        row.Append(cell);
    }

    #endregion

    #region Metody publiczne - eksport wszystkich wariantów

    public void ExportAll(string baseFileName)
    {
        var directory = Path.GetDirectoryName(baseFileName) ?? ".";
        var fileNameWithoutExt = Path.GetFileNameWithoutExtension(baseFileName);

        ExportAdminView(Path.Combine(directory, $"{fileNameWithoutExt}_admin.docx"));
        ExportByTables(Path.Combine(directory, $"{fileNameWithoutExt}_stoliki.docx"));
        ExportByRounds(Path.Combine(directory, $"{fileNameWithoutExt}_rundy.docx"));

        Console.WriteLine($"\n✓ Wszystkie warianty Word wyeksportowane do: {directory}");
    }

    #endregion
}