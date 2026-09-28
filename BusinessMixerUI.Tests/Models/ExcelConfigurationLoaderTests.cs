using System;
using System.IO;
using System.Linq;
using Xunit;

namespace BusinessMixerUI.Tests.Models;

public class ExcelConfigurationLoaderTests
{
    private static readonly string[] Headers = { "Imię", "Nazwisko", "Firma", "Stanowisko" };

    [Fact]
    public void LoadFromExcel_ValidFile_LoadsParticipantsWithSequentialIds()
    {
        using var file = TempFile.Excel(
            Headers,
            new[] { "Anna", "Nowak", "Firma A", "Dyrektor" },
            new[] { "  Jan ", " Kowalski ", " Firma B ", " Kierownik " },
            new[] { "Ewa", "Wiśniewska", "", "" });

        var config = ExcelConfigurationLoader.LoadFromExcel(file.Path, 5, 3, autoForbidSameCompany: false);

        Assert.Equal(5, config.TableSize);
        Assert.Equal(3, config.NumberOfRounds);
        Assert.False(config.AutoForbidSameCompany);
        Assert.Equal(new[] { 0, 1, 2 }, config.Participants.Select(p => p.Id));

        var jan = config.Participants[1];
        Assert.Equal("Jan", jan.FirstName);
        Assert.Equal("Kowalski", jan.LastName);
        Assert.Equal("Firma B", jan.Company);
        Assert.Equal("Kierownik", jan.Position);

        Assert.Equal("", config.Participants[2].Company);
    }

    [Fact]
    public void LoadFromExcel_HeadersWithoutDiacriticsInAnyOrderAndCase_AreRecognised()
    {
        using var file = TempFile.Excel(
            new[] { "STANOWISKO", "firma", "Nazwisko", "Imie" },
            new[] { "Kierownik", "Firma A", "Nowak", "Anna" });

        var config = ExcelConfigurationLoader.LoadFromExcel(file.Path, 5, 3);

        var anna = Assert.Single(config.Participants);
        Assert.Equal("Anna", anna.FirstName);
        Assert.Equal("Nowak", anna.LastName);
        Assert.Equal("Firma A", anna.Company);
        Assert.Equal("Kierownik", anna.Position);
    }

    [Theory]
    [InlineData("Imię", "Imię")]
    [InlineData("Nazwisko", "Nazwisko")]
    [InlineData("Firma", "Firma")]
    [InlineData("Stanowisko", "Stanowisko")]
    public void LoadFromExcel_MissingColumn_ThrowsNamingTheColumn(string removedHeader, string expectedInMessage)
    {
        var headers = Headers.Where(h => h != removedHeader).ToArray();
        using var file = TempFile.Excel(headers, headers.Select(_ => "x").ToArray());

        var ex = Assert.Throws<InvalidOperationException>(() => ExcelConfigurationLoader.LoadFromExcel(file.Path, 5, 3));

        Assert.Contains(expectedInMessage, ex.Message);
    }

    [Fact]
    public void LoadFromExcel_EmptySheet_Throws()
    {
        using var file = TempFile.Excel();

        var ex = Assert.Throws<InvalidOperationException>(() => ExcelConfigurationLoader.LoadFromExcel(file.Path, 5, 3));

        Assert.Contains("pusty", ex.Message);
    }

    [Fact]
    public void LoadFromExcel_HeadersOnly_ReturnsNoParticipants()
    {
        using var file = TempFile.Excel(Headers);

        var config = ExcelConfigurationLoader.LoadFromExcel(file.Path, 5, 3);

        Assert.Empty(config.Participants);
    }

    [Fact]
    public void LoadFromExcel_EmptyRowsBetweenData_AreSkippedAndIdsStaySequential()
    {
        using var file = TempFile.Excel(
            Headers,
            new[] { "Anna", "Nowak", "A", "X" },
            null,
            new[] { "", "", "Firma bez osoby", "X" },
            new[] { "Jan", "Kowalski", "B", "Y" });

        var config = ExcelConfigurationLoader.LoadFromExcel(file.Path, 5, 3);

        Assert.Equal(new[] { "Anna", "Jan" }, config.Participants.Select(p => p.FirstName));
        Assert.Equal(new[] { 0, 1 }, config.Participants.Select(p => p.Id));
    }

    [Fact]
    public void LoadFromExcel_RowWithoutFirstOrLastName_IsSkipped()
    {
        using var file = TempFile.Excel(
            Headers,
            new[] { "", "Nowak", "A", "X" },
            new[] { "Jan", "", "B", "Y" },
            new[] { "Ewa", "Zielińska", "C", "Z" });

        var config = ExcelConfigurationLoader.LoadFromExcel(file.Path, 5, 3);

        var ewa = Assert.Single(config.Participants);
        Assert.Equal("Ewa", ewa.FirstName);
        Assert.Equal(0, ewa.Id);
    }

    [Fact]
    public void LoadFromExcel_MissingFile_ThrowsFileNotFound()
    {
        var path = Path.Combine(Path.GetTempPath(), $"bm_missing_{Guid.NewGuid():N}.xlsx");

        Assert.Throws<FileNotFoundException>(() => ExcelConfigurationLoader.LoadFromExcel(path, 5, 3));
    }

    [Fact]
    public void LoadFromExcel_FileThatIsNotExcel_ThrowsInvalidData()
    {
        using var file = TempFile.WithExtension(".xlsx");
        File.WriteAllText(file.Path, "Imię;Nazwisko;Firma;Stanowisko\nAnna;Nowak;A;X");

        var ex = Assert.Throws<InvalidDataException>(() => ExcelConfigurationLoader.LoadFromExcel(file.Path, 5, 3));

        Assert.Contains(".xlsx", ex.Message);
    }
}
