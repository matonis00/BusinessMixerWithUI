using BusinessMixerUI.ViewModels;

namespace BusinessMixerUI.Tests.ViewModels;

internal static class TestNavigation
{
    public static NavigationService WithConfiguration(MixerConfiguration config)
    {
        return new NavigationService(new MainWindowViewModel()) { Configuration = config };
    }
}
