using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ClosedXML.Excel;

namespace BusinessMixerUI;

public class ExcelConfigurationLoader
{
    public static MixerConfiguration LoadFromExcel(
        string filePath,
        int tableSize,
        int numberOfRounds,
        bool autoForbidSameCompany = true)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException($"Plik nie istnieje: {filePath}");
        }

        var config = new MixerConfiguration
        {
            TableSize = tableSize,
            NumberOfRounds = numberOfRounds,
            AutoForbidSameCompany = autoForbidSameCompany
        };

        using (var workbook = OpenWorkbook(filePath))
        {
            // Pobierz pierwszy arkusz
            var worksheet = workbook.Worksheet(1);

            // Znajdź zakres danych (zakładamy że są nagłówki w pierwszym wierszu)
            var range = worksheet.RangeUsed();

            if (range == null)
            {
                throw new InvalidOperationException("Arkusz jest pusty");
            }

            // Sprawdź nagłówki (wiersz 1)
            var headers = new Dictionary<string, int>();
            for (int col = 1; col <= range.ColumnCount(); col++)
            {
                var headerValue = worksheet.Cell(1, col).GetString().Trim().ToLower();
                headers[headerValue] = col;
            }

            // Walidacja kolumn
            if (!headers.ContainsKey("imię") && !headers.ContainsKey("imie"))
            {
                throw new InvalidOperationException("Brak kolumny 'Imię'");
            }
            if (!headers.ContainsKey("nazwisko"))
            {
                throw new InvalidOperationException("Brak kolumny 'Nazwisko'");
            }
            if (!headers.ContainsKey("firma"))
            {
                throw new InvalidOperationException("Brak kolumny 'Firma'");
            }
            if (!headers.ContainsKey("stanowisko"))
            {
                throw new InvalidOperationException("Brak kolumny 'Stanowisko'");
            }

            int firstNameCol = headers.ContainsKey("imię") ? headers["imię"] : headers["imie"];
            int lastNameCol = headers["nazwisko"];
            int companyCol = headers["firma"];
            int positionCol = headers["stanowisko"];
            // Wczytaj uczestników (od wiersza 2)
            int participantId = 0;
            var seenNames = new HashSet<string>();

            for (int row = 2; row <= range.RowCount(); row++)
            {
                var firstName = worksheet.Cell(row, firstNameCol).GetString().Trim();
                var lastName = worksheet.Cell(row, lastNameCol).GetString().Trim();
                var company = worksheet.Cell(row, companyCol).GetString().Trim();
                var position = worksheet.Cell(row, positionCol).GetString().Trim();

                // Pomiń puste wiersze
                if (string.IsNullOrWhiteSpace(firstName) &&
                    string.IsNullOrWhiteSpace(lastName))
                {
                    continue;
                }

                // Walidacja
                if (string.IsNullOrWhiteSpace(firstName))
                {
                    Console.WriteLine($"Ostrzeżenie: Brak imienia w wierszu {row}, pomijam");
                    continue;
                }
                if (string.IsNullOrWhiteSpace(lastName))
                {
                    Console.WriteLine($"Ostrzeżenie: Brak nazwiska w wierszu {row}, pomijam");
                    continue;
                }

                config.Participants.Add(new Participant(
                    participantId++,
                    firstName,
                    lastName,
                    company,
                    position
                ));
            }
        }

        Console.WriteLine($"Wczytano {config.Participants.Count} uczestników z pliku Excel");

        return config;
    }

    private static XLWorkbook OpenWorkbook(string filePath)
    {
        try
        {
            return new XLWorkbook(filePath);
        }
        catch (IOException)
        {
            // Np. plik otwarty w Excelu - obsługiwane wyżej
            throw;
        }
        catch (Exception ex)
        {
            throw new InvalidDataException(
                "Plik nie jest poprawnym plikiem Excel (.xlsx). Obsługiwany jest tylko format .xlsx.", ex);
        }
    }

    public static void SaveTemplateToExcel(string filePath, int sampleRows = 10)
    {
        using (var workbook = new XLWorkbook())
        {
            var worksheet = workbook.Worksheets.Add("Uczestnicy");

            // Nagłówki
            worksheet.Cell(1, 1).Value = "Imię";
            worksheet.Cell(1, 2).Value = "Nazwisko";
            worksheet.Cell(1, 3).Value = "Firma";
            worksheet.Cell(1, 4).Value = "Stanowisko";

            // Formatowanie nagłówków
            var headerRange = worksheet.Range(1, 1, 1, 4);
            headerRange.Style.Font.Bold = true;
            headerRange.Style.Fill.BackgroundColor = XLColor.LightGray;
            headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            // Przykładowe dane
            string[] sampleFirstNames = { "Adam", "Anna", "Bartek", "Barbara", "Celina", "Czesław",
                "Danuta", "Damian", "Ewa", "Edward", "Filip", "Filipina", "Grzegorz", "Gabriela",
                "Henryk", "Hanna", "Irena", "Igor", "Joanna", "Jacek", "Kamila", "Krzysztof",
                "Lidia", "Łukasz", "Maria", "Marek", "Natalia", "Norbert", "Olga", "Oskar",
                "Paulina", "Piotr", "Robert", "Renata", "Stefan", "Sylwia", "Tomasz", "Teresa",
                "Urszula", "Wojciech", "Wiktoria", "Zbigniew", "Zofia", "Aleksandra", "Andrzej",
                "Beata", "Bogdan", "Dorota", "Dariusz", "Elżbieta" };

            string[] sampleLastNames = { "Nowak", "Kowalski", "Wiśniewski", "Wójcik", "Kowalczyk",
                "Kamiński", "Lewandowski", "Zieliński", "Szymański", "Woźniak", "Dąbrowski",
                "Kozłowski", "Jankowski", "Mazur", "Kwiatkowski", "Krawczyk", "Piotrowski",
                "Grabowski", "Nowakowski", "Pawłowski", "Michalski", "Adamczyk", "Dudek",
                "Stępień", "Jaworski", "Górski", "Malinowski", "Rutkowski", "Witkowski" };


            string[] samplePositions = { "Dyrektor", "Sprzedawca", "Kierownik", "Pracownik" };

            // Generowanie firm - 50 firm (150/3 = 50, aby średnio 3 osoby były z jednej firmy)
            // Ale chcemy 2/6, więc potrzebujemy około 50 firm
            var sampleCompanies = new List<string>();
            for (int i = 1; i <= 100; i++)
            {
                sampleCompanies.Add($"Firma_{i:D3}");
            }


            int companyIndex = 0;
            for (int i = 0; i < sampleRows; i++)
            {
                worksheet.Cell(i + 2, 1).Value = sampleFirstNames[i % sampleFirstNames.Length];
                worksheet.Cell(i + 2, 2).Value = sampleLastNames[i % sampleLastNames.Length];
                worksheet.Cell(i + 2, 3).Value = sampleCompanies[companyIndex];
                worksheet.Cell(i + 2, 4).Value = samplePositions[i % samplePositions.Length];

                if ((i + 1) % 2 == 0)
                {
                    companyIndex++;
                    if (companyIndex >= sampleCompanies.Count)
                    {
                        companyIndex = 0;
                    }
                }
            }

            worksheet.Columns().AdjustToContents();

            workbook.SaveAs(filePath);
        }

        Console.WriteLine($"Szablon zapisany do: {filePath}");
    }

    public static void SaveConfigurationToExcel(
        MixerConfiguration config,
        string filePath,
        bool includeMetadata = true)
    {
        using (var workbook = new XLWorkbook())
        {
            var worksheet = workbook.Worksheets.Add("Uczestnicy");

            int currentRow = 1;

            // Opcjonalnie: Dodaj metadane na górze
            if (includeMetadata)
            {
                worksheet.Cell(currentRow, 1).Value = "Rozmiar stolika:";
                worksheet.Cell(currentRow, 2).Value = config.TableSize;
                currentRow++;

                worksheet.Cell(currentRow, 1).Value = "Liczba rund:";
                worksheet.Cell(currentRow, 2).Value = config.NumberOfRounds;
                currentRow++;

                worksheet.Cell(currentRow, 1).Value = "Auto-blokada tej samej firmy:";
                worksheet.Cell(currentRow, 2).Value = config.AutoForbidSameCompany ? "TAK" : "NIE";
                currentRow++;

                currentRow++; // Pusta linia
            }

            // Nagłówki
            worksheet.Cell(currentRow, 1).Value = "ID";
            worksheet.Cell(currentRow, 2).Value = "Imię";
            worksheet.Cell(currentRow, 3).Value = "Nazwisko";
            worksheet.Cell(currentRow, 4).Value = "Firma";
            worksheet.Cell(currentRow, 5).Value = "Stanowisko";

            var headerRange = worksheet.Range(currentRow, 1, currentRow, 5);
            headerRange.Style.Font.Bold = true;
            headerRange.Style.Fill.BackgroundColor = XLColor.LightGray;
            headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            currentRow++;

            // Dane uczestników
            foreach (var participant in config.Participants.OrderBy(p => p.Id))
            {
                string firstName = participant.FirstName;
                string lastName = participant.LastName;

                worksheet.Cell(currentRow, 1).Value = participant.Id;
                worksheet.Cell(currentRow, 2).Value = firstName;
                worksheet.Cell(currentRow, 3).Value = lastName;
                worksheet.Cell(currentRow, 4).Value = participant.Company;
                worksheet.Cell(currentRow, 5).Value = participant.Position;
                currentRow++;
            }

            // Dostosuj szerokość kolumn
            worksheet.Columns().AdjustToContents();

            workbook.SaveAs(filePath);
        }

        Console.WriteLine($"Konfiguracja zapisana do Excela: {filePath}");
    }
}