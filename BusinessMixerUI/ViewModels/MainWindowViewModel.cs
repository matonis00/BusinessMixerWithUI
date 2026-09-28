using CommunityToolkit.Mvvm.ComponentModel;
namespace BusinessMixerUI.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
    [ObservableProperty]
    private ViewModelBase _currentViewModel;

    private readonly NavigationService _navigationService;

    public MainWindowViewModel()
    {
        _navigationService = new NavigationService(this);
        _currentViewModel = new StartViewModel(_navigationService);
    }

    public void NavigateTo(ViewModelBase viewModel)
    {
        CurrentViewModel = viewModel;
    }
}