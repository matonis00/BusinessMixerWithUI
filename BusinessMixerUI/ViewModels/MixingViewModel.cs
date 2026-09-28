using Avalonia.Platform.Storage;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace BusinessMixerUI.ViewModels;

public partial class MixingViewModel : ViewModelBase
{
    private readonly NavigationService _navigationService;

    [ObservableProperty]
    private bool _hasResult = false;

    [ObservableProperty]
    private bool _isSuccess = false;

    [ObservableProperty]
    private bool _canMix = true;

    [ObservableProperty]
    private bool _isCalculating = false;

    [ObservableProperty]
    private bool _isExporting = false;

    [ObservableProperty]
    private string _mixButtonText = "▶ Uruchom miksowanie";

    [ObservableProperty]
    private string _exportStatus = "";

    [ObservableProperty]
    private string _statusText = "";

    [ObservableProperty]
    private string _statusMessage = "";

    [ObservableProperty]
    private string _statusBackgroundColor = "#3498DB";

    [ObservableProperty]
    private string _solveTime = "";

    [ObservableProperty]
    private string _participantsCount = "";

    [ObservableProperty]
    private string _roundsCount = "";

    [ObservableProperty]
    private string _tablesPerRound = "";

    [ObservableProperty]
    private string _repeatedMeetings = "";

    [ObservableProperty]
    private string _totalPossibleMeetings = "";

    [ObservableProperty]
    private string _uniqueMeetings = "";

    [ObservableProperty]
    private string _coveragePercentage = "";

    [ObservableProperty]
    private string _arrangementPreview = "";

    public MixingViewModel(NavigationService navigationService)
    {
        _navigationService = navigationService;
    }

    // IncludeCancelCommand generuje MixCancelCommand (aktywny tylko w trakcie Mix)
    [RelayCommand(IncludeCancelCommand = true)]
    private async Task Mix(CancellationToken cancellationToken)
    {
        if (_navigationService.Configuration == null)
            return;

        CanMix = false;
        IsCalculating = true;
        MixButtonText = "⏳ Trwa miksowanie...";
        HasResult = false;

        try
        {
            var adaptiveSolver = new AdaptiveMixerSolver(_navigationService.Configuration);
            var solution = await Task.Run(() => adaptiveSolver.SolveWithRelaxation(
                timeLimitPerAttempt: 300,
                maxAttempts: 4,
                cancellationToken: cancellationToken
            ));

            _navigationService.Solution = solution;
            DisplayResult(solution);
        }
        catch (OperationCanceledException)
        {
            // Wynik anulowanego liczenia jest zawsze odrzucany
            _navigationService.Solution = null;
            StatusText = "⏹ Anulowano";
            StatusMessage = "Miksowanie zostało przerwane. Żaden wynik nie został zapisany - uruchom miksowanie ponownie.";
            StatusBackgroundColor = "#7F8C8D";
            IsSuccess = false;
            HasResult = true;
        }
        catch (Exception ex)
        {
            StatusText = "❌ Błąd";
            StatusMessage = ex.Message;
            StatusBackgroundColor = "#E74C3C";
            IsSuccess = false;
            HasResult = true;
        }
        finally
        {
            IsCalculating = false;
            CanMix = true;
            MixButtonText = "🔄 Miksuj ponownie";
        }
    }

    private void DisplayResult(MixerSolution solution)
    {
        HasResult = true;
        IsSuccess = solution.Success;

        if (solution.Success)
        {
            StatusText = "✓ Sukces!";
            StatusMessage = solution.Message;
            StatusBackgroundColor = "#27AE60";

            var config = _navigationService.Configuration!;
            int participantsCount = config.Participants.Count;

            SolveTime = $"{solution.SolveTimeSeconds:F2}s";
            ParticipantsCount = participantsCount.ToString();
            RoundsCount = solution.Arrangement.Count.ToString();
            RepeatedMeetings = solution.RepeatedMeetingsCount.ToString();

            // Oblicz średnią liczbę stolików na rundę
            double avgTables = solution.Arrangement.Average(r => r.Count);
            TablesPerRound = $"{avgTables:F1}";

            // Oblicz statystyki spotkań
            int totalPossibleMeetings = participantsCount * (participantsCount - 1) / 2;
            TotalPossibleMeetings = totalPossibleMeetings.ToString();

            // Policz unikalne spotkania
            var uniqueMeetingsSet = new System.Collections.Generic.HashSet<(int, int)>();
            foreach (var round in solution.Arrangement)
            {
                foreach (var table in round)
                {
                    for (int i = 0; i < table.Count; i++)
                    {
                        for (int j = i + 1; j < table.Count; j++)
                        {
                            int p1 = Math.Min(table[i], table[j]);
                            int p2 = Math.Max(table[i], table[j]);
                            uniqueMeetingsSet.Add((p1, p2));
                        }
                    }
                }
            }

            int uniqueMeetingsCount = uniqueMeetingsSet.Count;
            UniqueMeetings = uniqueMeetingsCount.ToString();

            double coverage = (double)uniqueMeetingsCount / totalPossibleMeetings * 100;
            CoveragePercentage = $"{coverage:F1}%";

            // Wygeneruj podgląd
            var sb = new StringBuilder();
            int previewRounds = Math.Min(2, solution.Arrangement.Count);

            for (int r = 0; r < previewRounds; r++)
            {
                sb.AppendLine($"═══ Runda {r + 1} ═══");
                for (int t = 0; t < solution.Arrangement[r].Count; t++)
                {
                    sb.Append($"Stolik {t + 1} ({solution.Arrangement[r][t].Count} osób): ");
                    var participants = solution.Arrangement[r][t]
                        .Select(id => config.Participants.FirstOrDefault(p => p.Id == id))
                        .Where(p => p != null)
                        .Select(p => $"{p!.FirstName} {p.LastName}");
                    sb.AppendLine(string.Join(", ", participants));
                }
                sb.AppendLine();
            }

            if (solution.Arrangement.Count > previewRounds)
            {
                sb.AppendLine($"... oraz {solution.Arrangement.Count - previewRounds} pozostałych rund");
            }

            ArrangementPreview = sb.ToString();
        }
        else
        {
            StatusText = "❌ Brak rozwiązania";
            StatusMessage = solution.Message;
            StatusBackgroundColor = "#E74C3C";
        }
    }

    [RelayCommand]
    private async Task ExportToExcel()
    {
        if (_navigationService.Solution == null || _navigationService.Configuration == null)
            return;

        var topLevel = Avalonia.Application.Current?.ApplicationLifetime is
            Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime desktop
            ? desktop.MainWindow
            : null;

        if (topLevel == null) return;

        // Wybór folderu zamiast pliku
        var folder = await topLevel.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = "Wybierz folder do zapisu plików Excel",
            AllowMultiple = false
        });

        if (folder.Count > 0)
        {
            IsExporting = true;
            ExportStatus = "Eksportowanie do Excel...";

            try
            {
                string folderPath = folder[0].Path.LocalPath;
                string baseFileName = System.IO.Path.Combine(folderPath, "mixer_solution");

                await Task.Run(() =>
                {
                    var exporter = new ExcelSolutionExporter(_navigationService.Configuration, _navigationService.Solution);
                    exporter.ExportAll(baseFileName);
                });

                ExportStatus = "✓ Eksport zakończony pomyślnie!\nZapisano 3 pliki w wybranym folderze.";
                await Task.Delay(3000);
                ExportStatus = "";
            }
            catch (Exception ex)
            {
                ExportStatus = $"❌ Błąd eksportu: {ex.Message}";
                await Task.Delay(5000);
                ExportStatus = "";
            }
            finally
            {
                IsExporting = false;
            }
        }
    }

    [RelayCommand]
    private async Task ExportToWord()
    {
        if (_navigationService.Solution == null || _navigationService.Configuration == null)
            return;

        var topLevel = Avalonia.Application.Current?.ApplicationLifetime is
            Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime desktop
            ? desktop.MainWindow
            : null;

        if (topLevel == null) return;

        // Wybór folderu
        var folder = await topLevel.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = "Wybierz folder do zapisu plików Word",
            AllowMultiple = false
        });

        if (folder.Count > 0)
        {
            IsExporting = true;
            ExportStatus = "Eksportowanie do Word...";

            try
            {
                string folderPath = folder[0].Path.LocalPath;
                string baseFileName = System.IO.Path.Combine(folderPath, "mixer_solution");

                await Task.Run(() =>
                {
                    var exporter = new WordSolutionExporter(_navigationService.Configuration, _navigationService.Solution);
                    exporter.ExportAll(baseFileName);
                });

                ExportStatus = "✓ Eksport zakończony pomyślnie!\nZapisano 3 pliki w wybranym folderze.";
                await Task.Delay(3000);
                ExportStatus = "";
            }
            catch (Exception ex)
            {
                ExportStatus = $"❌ Błąd eksportu: {ex.Message}";
                await Task.Delay(5000);
                ExportStatus = "";
            }
            finally
            {
                IsExporting = false;
            }
        }
    }

    [RelayCommand]
    private async Task ExportToJson()
    {
        if (_navigationService.Solution == null)
            return;

        var topLevel = Avalonia.Application.Current?.ApplicationLifetime is
            Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime desktop
            ? desktop.MainWindow
            : null;

        if (topLevel == null) return;

        var file = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Zapisz rozwiązanie",
            SuggestedFileName = "mixer_solution.json",
            FileTypeChoices = new[]
            {
                new FilePickerFileType("JSON Files")
                {
                    Patterns = new[] { "*.json" }
                }
            }
        });

        if (file != null)
        {
            IsExporting = true;
            ExportStatus = "Eksportowanie do JSON...";

            try
            {
                await Task.Run(() =>
                {
                    _navigationService.Solution.SaveToJson(file.Path.LocalPath);
                });

                ExportStatus = "✓ Eksport zakończony pomyślnie!";
                await Task.Delay(2000);
                ExportStatus = "";
            }
            catch (Exception ex)
            {
                ExportStatus = $"❌ Błąd eksportu: {ex.Message}";
                await Task.Delay(5000);
                ExportStatus = "";
            }
            finally
            {
                IsExporting = false;
            }
        }
    }

    [RelayCommand]
    private void Back()
    {
        _navigationService.NavigateToNeededPairs();
    }

    [RelayCommand]
    private void Quit()
    {
        Environment.Exit(0);
    }
}