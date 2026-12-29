using CRUNE.App.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace CRUNE.App.Pages;

public sealed partial class OverviewPage : Page
{
    private MainViewModel? _viewModel;

    public OverviewPage()
    {
        InitializeComponent();
        Loaded += (_, _) => UpdateResponsiveLayout(OverviewRoot.ActualWidth);
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        _viewModel = (MainViewModel)e.Parameter;
        DataContext = _viewModel;
        base.OnNavigatedTo(e);
    }

    private void OverviewRoot_SizeChanged(object sender, SizeChangedEventArgs e) =>
        UpdateResponsiveLayout(e.NewSize.Width);

    private void UpdateResponsiveLayout(double width)
    {
        var stacked = width < 560;

        if (stacked)
        {
            Grid.SetRow(ProfileStatusCard, 0);
            Grid.SetColumn(ProfileStatusCard, 0);
            Grid.SetColumnSpan(ProfileStatusCard, 2);
            Grid.SetRow(RemapStatusCard, 1);
            Grid.SetColumn(RemapStatusCard, 0);
            Grid.SetColumnSpan(RemapStatusCard, 2);

            Grid.SetRow(MouseSummaryCard, 0);
            Grid.SetColumn(MouseSummaryCard, 0);
            Grid.SetColumnSpan(MouseSummaryCard, 2);
            Grid.SetRow(KeyboardSummaryCard, 1);
            Grid.SetColumn(KeyboardSummaryCard, 0);
            Grid.SetColumnSpan(KeyboardSummaryCard, 2);
        }
        else
        {
            Grid.SetRow(ProfileStatusCard, 0);
            Grid.SetColumn(ProfileStatusCard, 0);
            Grid.SetColumnSpan(ProfileStatusCard, 1);
            Grid.SetRow(RemapStatusCard, 0);
            Grid.SetColumn(RemapStatusCard, 1);
            Grid.SetColumnSpan(RemapStatusCard, 1);

            Grid.SetRow(MouseSummaryCard, 0);
            Grid.SetColumn(MouseSummaryCard, 0);
            Grid.SetColumnSpan(MouseSummaryCard, 1);
            Grid.SetRow(KeyboardSummaryCard, 0);
            Grid.SetColumn(KeyboardSummaryCard, 1);
            Grid.SetColumnSpan(KeyboardSummaryCard, 1);
        }
    }

    private void OverviewRemapSwitch_Toggled(object sender, RoutedEventArgs e)
    {
        if (_viewModel is null || sender is not ToggleSwitch toggle)
            return;
        if (toggle.IsOn == _viewModel.RemapEnabled)
            return;
        _viewModel.RequestToggleEnabled();
    }

    private void NavigateMouse_Click(object sender, RoutedEventArgs e) =>
        _viewModel?.RequestNavigation("Mouse");

    private void NavigateKeyboard_Click(object sender, RoutedEventArgs e) =>
        _viewModel?.RequestNavigation("Keyboard");

    private void NavigateProfiles_Click(object sender, RoutedEventArgs e) =>
        _viewModel?.RequestNavigation("Profiles");
}
