using Avalonia.Platform.Storage;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;

namespace BusinessMixerUI.ViewModels;

public partial class SetupInputViewModel : ViewModelBase
{
    private readonly NavigationService _navigationService;

    [ObservableProperty]
    private string _filePath = string.Empty;

    [ObservableProperty]
    private ObservableCollection<Participant> _participants = new();

    [ObservableProperty]
    private bool _canProceed = false;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    private string? _errorMessage;

    public bool HasError => !string.IsNullOrEmpty(ErrorMessage);

    public string ParticipantsCountText => Participants.Count > 0
        ? $"Wczytano uczestników: {Participants.Count}"
        : "Brak wczytanych uczestników";

    public SetupInputViewModel(NavigationService navigationService)
    {
        _navigationService = navigationService;
    }

    [RelayCommand]
    private async Task BrowseFile()
    {
        var topLevel = Avalonia.Application.Current?.ApplicationLifetime is
            Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime desktop
            ? desktop.MainWindow
            : null;

        if (topLevel == null) return;

        var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Wybierz plik Excel",
            AllowMultiple = false,
            FileTypeFilter = new[]
            {
                new FilePickerFileType("Excel Files")
                {
                    Patterns = new[] { "*.xlsx", "*.xls" }
                }
            }
        });

        if (files.Count > 0)
        {
            FilePath = files[0].Path.LocalPath;
            ErrorMessage = null;
        }
    }

    [RelayCommand]
    private void LoadData()
    {
        if (string.IsNullOrEmpty(FilePath)) return;

        try
        {
            // Tutaj podepniesz swoje klasy do wczytywania
            // Na razie przykładowe dane:

            var config = ExcelConfigurationLoader.LoadFromExcel(FilePath, 10, 3);
            _navigationService.Configuration = config;
            Participants.Clear();
            foreach (var p in config.Participants)
            {
                Participants.Add(p);
            }

            // Przykładowe dane dla testów UI:
            /*Participants.Clear();
            for (int i = 0; i < 10; i++)
            {
                Participants.Add(new Participant(i, $"Jan{i}", $"Kowalski{i}", $"Firma_{i/3}", "Manager"));
            }*/

            CanProceed = Participants.Count > 0;
            ErrorMessage = Participants.Count > 0
                ? null
                : $"Plik „{Path.GetFileName(FilePath)}” nie zawiera żadnych uczestników.";
            OnPropertyChanged(nameof(ParticipantsCountText));
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Błąd wczytywania: {ex}");
            _navigationService.Configuration = null;
            Participants.Clear();
            CanProceed = false;
            ErrorMessage = DescribeLoadError(FilePath, ex);
            OnPropertyChanged(nameof(ParticipantsCountText));
        }
    }

    public static string DescribeLoadError(string filePath, Exception ex)
    {
        string reason = ex switch
        {
            FileNotFoundException or DirectoryNotFoundException => "plik nie istnieje lub został przeniesiony.",
            IOException => "plik jest otwarty w innym programie (np. Excel). Zamknij go i spróbuj ponownie.",
            UnauthorizedAccessException => "brak uprawnień do odczytu pliku.",
            InvalidDataException => ex.Message,
            // Brak kolumny / pusty arkusz - komunikat z ExcelConfigurationLoader
            InvalidOperationException => ex.Message,
            _ => $"nieoczekiwany błąd: {ex.Message}"
        };
        return $"Nie udało się wczytać pliku „{Path.GetFileName(filePath)}”: {reason}";
    }

    [RelayCommand]
    private void Back()
    {
        _navigationService.NavigateToStart();
    }

    [RelayCommand]
    private void Next()
    {
        if (CanProceed)
        {
            _navigationService.NavigateToSetupMixer();
        }
    }
}