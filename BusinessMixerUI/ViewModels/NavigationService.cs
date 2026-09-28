namespace BusinessMixerUI.ViewModels;

public class NavigationService
{
    private readonly MainWindowViewModel _mainWindowViewModel;
    public MixerConfiguration? Configuration { get; set; }
    public MixerSolution? Solution { get; set; }

    public NavigationService(MainWindowViewModel mainWindowViewModel)
    {
        _mainWindowViewModel = mainWindowViewModel;
    }

    public void NavigateToStart()
    {
        _mainWindowViewModel.NavigateTo(new StartViewModel(this));
    }

    public void NavigateToSetupInput()
    {
        _mainWindowViewModel.NavigateTo(new SetupInputViewModel(this));
    }

    public void NavigateToSetupMixer()
    {
        _mainWindowViewModel.NavigateTo(new SetupMixerViewModel(this));
    }

    public void NavigateToForbiddenPairs()
    {
        _mainWindowViewModel.NavigateTo(new ForbiddenPairsViewModel(this));
    }

    public void NavigateToNeededPairs()
    {
        _mainWindowViewModel.NavigateTo(new NeededPairsViewModel(this));
    }

    public void NavigateToMixing()
    {
        _mainWindowViewModel.NavigateTo(new MixingViewModel(this));
    }
}