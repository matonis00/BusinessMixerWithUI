using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using System.Linq;

namespace BusinessMixerUI.ViewModels;

public partial class NeededPairsViewModel : ViewModelBase
{
    private readonly NavigationService _navigationService;

    [ObservableProperty]
    private ObservableCollection<Participant> _availableParticipants = new();

    [ObservableProperty]
    private ObservableCollection<PairDisplay> _neededPairs = new();

    [ObservableProperty]
    private Participant? _selectedParticipant1;

    [ObservableProperty]
    private Participant? _selectedParticipant2;

    public string NeededPairsCountText => $"Wymagane pary ({NeededPairs.Count})";

    public NeededPairsViewModel(NavigationService navigationService)
    {
        _navigationService = navigationService;
        LoadParticipants();
        LoadExistingNeededPairs();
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

    private void LoadExistingNeededPairs()
    {
        if (_navigationService.Configuration != null)
        {
            NeededPairs.Clear();
            foreach (var (id1, id2) in _navigationService.Configuration.NeededPairs)
            {
                var p1 = _navigationService.Configuration.Participants.FirstOrDefault(p => p.Id == id1);
                var p2 = _navigationService.Configuration.Participants.FirstOrDefault(p => p.Id == id2);
                
                if (p1 != null && p2 != null)
                {
                    NeededPairs.Add(new PairDisplay(id1, id2, $"{p1.FirstName} {p1.LastName}", $"{p2.FirstName} {p2.LastName}"));
                }
            }
            
            OnPropertyChanged(nameof(NeededPairsCountText));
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
        _navigationService.Configuration?.AddNeededPairs(SelectedParticipant1.Id, SelectedParticipant2.Id);

        // Dodaj do wyświetlania
        var display = new PairDisplay(
            SelectedParticipant1.Id,
            SelectedParticipant2.Id,
            $"{SelectedParticipant1.FirstName} {SelectedParticipant1.LastName}",
            $"{SelectedParticipant2.FirstName} {SelectedParticipant2.LastName}"
        );

        if (!NeededPairs.Any(p => 
            (p.Id1 == display.Id1 && p.Id2 == display.Id2) || 
            (p.Id1 == display.Id2 && p.Id2 == display.Id1)))
        {
            NeededPairs.Add(display);
            OnPropertyChanged(nameof(NeededPairsCountText));
        }

        // Wyczyść zaznaczenie
        SelectedParticipant1 = null;
        SelectedParticipant2 = null;
    }

    [RelayCommand]
    private void RemoveRule(PairDisplay pair)
    {
        NeededPairs.Remove(pair);
        _navigationService.Configuration?.NeededPairs.Remove((pair.Id1, pair.Id2));
        OnPropertyChanged(nameof(NeededPairsCountText));
    }

    [RelayCommand]
    private void Back()
    {
        _navigationService.NavigateToForbiddenPairs();
    }

    [RelayCommand]
    private void Next()
    {
        _navigationService.NavigateToMixing();
    }
}