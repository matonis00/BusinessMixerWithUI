using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using System.Linq;

namespace BusinessMixerUI.ViewModels;

public partial class ForbiddenPairsViewModel : ViewModelBase
{
    private readonly NavigationService _navigationService;

    [ObservableProperty]
    private ObservableCollection<Participant> _availableParticipants = new();

    [ObservableProperty]
    private ObservableCollection<PairDisplay> _forbiddenPairs = new();

    [ObservableProperty]
    private Participant? _selectedParticipant1;

    [ObservableProperty]
    private Participant? _selectedParticipant2;

    public string ForbiddenPairsCountText => $"Zakazane pary ({ForbiddenPairs.Count})";

    public ForbiddenPairsViewModel(NavigationService navigationService)
    {
        _navigationService = navigationService;
        LoadParticipants();
        LoadExistingForbiddenPairs();
    }

    private void LoadParticipants()
    {
        if (_navigationService.Configuration?.Participants != null)
        {
            AvailableParticipants.Clear();
            foreach (var p in _navigationService.Configuration.Participants.OrderBy(x => $"{x.LastName} {x.FirstName}"))
            {
                AvailableParticipants.Add(p);
            }
        }
    }

    private void LoadExistingForbiddenPairs()
    {
        // Wczytaj istniejące zakazane pary (np. z tej samej firmy)
        if (_navigationService.Configuration != null)
        {
            _navigationService.Configuration.GenerateForbiddenPairsFromCompanies();
            
            ForbiddenPairs.Clear();
            foreach (var (id1, id2) in _navigationService.Configuration.ForbiddenPairs)
            {
                var p1 = _navigationService.Configuration.Participants.FirstOrDefault(p => p.Id == id1);
                var p2 = _navigationService.Configuration.Participants.FirstOrDefault(p => p.Id == id2);
                
                if (p1 != null && p2 != null)
                {
                    ForbiddenPairs.Add(new PairDisplay(id1, id2, $"{p1.FirstName} {p1.LastName}", $"{p2.FirstName} {p2.LastName}"));
                }
            }
            
            OnPropertyChanged(nameof(ForbiddenPairsCountText));
        }
    }

    [RelayCommand]
    private void AddRule()
    {
        if (SelectedParticipant1 == null || SelectedParticipant2 == null)
            return;

        if (SelectedParticipant1.Id == SelectedParticipant2.Id)
            return; // Nie można dodać pary tej samej osoby

        // Dodaj do konfiguracji
        _navigationService.Configuration?.AddForbiddenPair(SelectedParticipant1.Id, SelectedParticipant2.Id);

        // Dodaj do wyświetlania
        var display = new PairDisplay(
            SelectedParticipant1.Id,
            SelectedParticipant2.Id,
            $"{SelectedParticipant1.FirstName} {SelectedParticipant1.LastName}",
            $"{SelectedParticipant2.FirstName} {SelectedParticipant2.LastName}"
        );

        if (!ForbiddenPairs.Any(p => 
            (p.Id1 == display.Id1 && p.Id2 == display.Id2) || 
            (p.Id1 == display.Id2 && p.Id2 == display.Id1)))
        {
            ForbiddenPairs.Add(display);
            OnPropertyChanged(nameof(ForbiddenPairsCountText));
        }

        // Wyczyść zaznaczenie
        SelectedParticipant1 = null;
        SelectedParticipant2 = null;
    }

    [RelayCommand]
    private void RemoveRule(PairDisplay pair)
    {
        ForbiddenPairs.Remove(pair);
        _navigationService.Configuration?.ForbiddenPairs.Remove((pair.Id1, pair.Id2));
        OnPropertyChanged(nameof(ForbiddenPairsCountText));
    }

    [RelayCommand]
    private void Back()
    {
        _navigationService.NavigateToSetupMixer();
    }

    [RelayCommand]
    private void Next()
    {
        _navigationService.NavigateToNeededPairs();
    }
}

public class PairDisplay
{
    public int Id1 { get; }
    public int Id2 { get; }
    public string Person1Display { get; }
    public string Person2Display { get; }

    public PairDisplay(int id1, int id2, string person1, string person2)
    {
        Id1 = id1;
        Id2 = id2;
        Person1Display = person1;
        Person2Display = person2;
    }
}