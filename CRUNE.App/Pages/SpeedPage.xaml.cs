using CRUNE.App.Services;
using CRUNE.App.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace CRUNE.App.Pages;

public sealed partial class SpeedPage : Page
{
    private MainViewModel? _viewModel;

    public SpeedPage()
    {
        CrashDiagnostic.Stage("Settings/SpeedPage constructor entry");
        try
        {
            InitializeComponent();
            CrashDiagnostic.Stage("Settings/SpeedPage InitializeComponent completed");
        }
        catch (Exception ex)
        {
            CrashDiagnostic.Stage("Settings/SpeedPage InitializeComponent failed", ex);
            throw;
        }
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        _viewModel = (MainViewModel)e.Parameter;
        DataContext = _viewModel;
        base.OnNavigatedTo(e);
    }

    private void Reset_Click(object sender, RoutedEventArgs e) => _viewModel?.ResetWindowsSettings();
}
