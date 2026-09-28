using CommunityToolkit.Mvvm.Input;
using System;
namespace BusinessMixerUI.ViewModels;

public partial class StartViewModel : ViewModelBase
{
    private readonly NavigationService _navigationService;

    public StartViewModel(NavigationService navigationService)
    {
        _navigationService = navigationService;
    }

    [RelayCommand]
    private void StartMixing()
    {
        _navigationService.NavigateToSetupInput();
    }

    [RelayCommand]
    private void Quit()
    {
        Environment.Exit(0);
    }
}