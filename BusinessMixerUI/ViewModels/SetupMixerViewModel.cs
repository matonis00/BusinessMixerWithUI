using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;

namespace BusinessMixerUI.ViewModels;

public partial class SetupMixerViewModel : ViewModelBase
{
    private readonly NavigationService _navigationService;

    [ObservableProperty]
    private int _numberOfRounds = 3;

    [ObservableProperty]
    private int _tableSize = 10;

    [ObservableProperty]
    private bool _avoidSameFirms = true;

    public string RequiredTablesText => $"{CalculateRequiredTables()} stolików";

    public string TablesCalculationText
    {
        get
        {
            int participants = GetParticipantsCount();
            int tables = CalculateRequiredTables();
            return $"({participants} uczestników ÷ {TableSize} osób na stolik = {tables} stolików)";
        }
    }

    public string RoundsInfoText => $"Każdy uczestnik spotka się z innymi osobami przez {NumberOfRounds} rund";

    public SetupMixerViewModel(NavigationService navigationService)
    {
        _navigationService = navigationService;
    }

    partial void OnNumberOfRoundsChanged(int value)
    {
        OnPropertyChanged(nameof(RoundsInfoText));
    }

    partial void OnTableSizeChanged(int value)
    {
        OnPropertyChanged(nameof(RequiredTablesText));
        OnPropertyChanged(nameof(TablesCalculationText));
    }

    private int GetParticipantsCount()
    {
        // Tutaj pobierzesz liczbę uczestników z konfiguracji
        return _navigationService.Configuration?.Participants.Count ?? 100;
    }

    private int CalculateRequiredTables()
    {
        int participants = GetParticipantsCount();
        if (TableSize <= 0) return 0;
        return (int)Math.Ceiling((double)participants / TableSize);
    }

    [RelayCommand]
    private void Back()
    {
        _navigationService.NavigateToSetupInput();
    }

    [RelayCommand]
    private void Next()
    {
        // Tutaj zapiszesz konfigurację do NavigationService
        if (_navigationService.Configuration != null)
        {
            _navigationService.Configuration.TableSize = TableSize;
            _navigationService.Configuration.NumberOfRounds = NumberOfRounds;
            _navigationService.Configuration.AutoForbidSameCompany = AvoidSameFirms;

            // Jedyne miejsce generowania par z tej samej firmy
            if (AvoidSameFirms)
                _navigationService.Configuration.GenerateForbiddenPairsFromCompanies();
            else
                _navigationService.Configuration.RemoveForbiddenPairsFromCompanies();
        }

        _navigationService.NavigateToForbiddenPairs();
    }
}