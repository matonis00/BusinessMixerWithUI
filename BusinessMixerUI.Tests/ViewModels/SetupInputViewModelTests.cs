using System;
using System.IO;
using BusinessMixerUI.ViewModels;
using Xunit;

namespace BusinessMixerUI.Tests.ViewModels;

public class SetupInputViewModelTests
{
    [Fact]
    public void LoadData_MissingFile_ShowsErrorWithFileName()
    {
        var navigation = TestNavigation.WithConfiguration(TestConfigs.Create(2, 2, 1));
        var vm = new SetupInputViewModel(navigation)
        {
            FilePath = Path.Combine(Path.GetTempPath(), $"bm_missing_{Guid.NewGuid():N}.xlsx")
        };

        vm.LoadDataCommand.Execute(null);

        Assert.True(vm.HasError);
        Assert.Contains(Path.GetFileName(vm.FilePath), vm.ErrorMessage);
        Assert.Contains("nie istnieje", vm.ErrorMessage);
        Assert.False(vm.CanProceed);
        Assert.Null(navigation.Configuration);
    }

    [Fact]
    public void LoadData_MissingColumn_ShowsWhichColumn()
    {
        using var file = TempFile.Excel(new[] { "Imię", "Nazwisko", "Firma" }, new[] { "Anna", "Nowak", "A" });
        var vm = new SetupInputViewModel(TestNavigation.WithConfiguration(TestConfigs.Create(2, 2, 1)))
        {
            FilePath = file.Path
        };

        vm.LoadDataCommand.Execute(null);

        Assert.Contains("Stanowisko", vm.ErrorMessage);
        Assert.Empty(vm.Participants);
    }

    [Fact]
    public void LoadData_ValidFileAfterError_ClearsError()
    {
        using var file = TempFile.Excel(
            new[] { "Imię", "Nazwisko", "Firma", "Stanowisko" },
            new[] { "Anna", "Nowak", "A", "X" });
        var navigation = new NavigationService(new MainWindowViewModel());
        var vm = new SetupInputViewModel(navigation) { FilePath = file.Path + ".missing" };
        vm.LoadDataCommand.Execute(null);
        Assert.True(vm.HasError);

        vm.FilePath = file.Path;
        vm.LoadDataCommand.Execute(null);

        Assert.False(vm.HasError);
        Assert.True(vm.CanProceed);
        Assert.Single(navigation.Configuration!.Participants);
    }

    [Fact]
    public void DescribeLoadError_FileLocked_SuggestsClosingExcel()
    {
        var message = SetupInputViewModel.DescribeLoadError(@"C:\dane\lista.xlsx", new IOException("locked"));

        Assert.Contains("„lista.xlsx”", message);
        Assert.Contains("otwarty w innym programie", message);
    }
}
