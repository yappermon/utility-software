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
        InitializeComponent();
        Loaded += (_, _) => UpdateResponsiveLayout(SettingsRoot.ActualWidth);
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        _viewModel = (MainViewModel)e.Parameter;
        DataContext = _viewModel;
        base.OnNavigatedTo(e);
    }

    private void SettingsRoot_SizeChanged(object sender, SizeChangedEventArgs e) =>
        UpdateResponsiveLayout(e.NewSize.Width);

    private void UpdateResponsiveLayout(double width)
    {
        var stacked = width < 560;

        if (stacked)
        {
            Grid.SetColumn(PointerSpeedCard, 0);
            Grid.SetColumnSpan(PointerSpeedCard, 2);
            Grid.SetRow(PointerSpeedCard, 0);
            Grid.SetColumn(ScrollSpeedCard, 0);
            Grid.SetColumnSpan(ScrollSpeedCard, 2);
            Grid.SetRow(ScrollSpeedCard, 1);

            Grid.SetColumn(KeyboardInfoCard, 0);
            Grid.SetColumnSpan(KeyboardInfoCard, 2);
            Grid.SetRow(KeyboardInfoCard, 0);
            Grid.SetColumn(VendorCard, 0);
            Grid.SetColumnSpan(VendorCard, 2);
            Grid.SetRow(VendorCard, 1);
            Grid.SetRow(PathCard, 2);
        }
        else
        {
            Grid.SetColumn(PointerSpeedCard, 0);
            Grid.SetColumnSpan(PointerSpeedCard, 1);
            Grid.SetRow(PointerSpeedCard, 0);
            Grid.SetColumn(ScrollSpeedCard, 1);
            Grid.SetColumnSpan(ScrollSpeedCard, 1);
            Grid.SetRow(ScrollSpeedCard, 0);

            Grid.SetColumn(KeyboardInfoCard, 0);
            Grid.SetColumnSpan(KeyboardInfoCard, 1);
            Grid.SetRow(KeyboardInfoCard, 0);
            Grid.SetColumn(VendorCard, 1);
            Grid.SetColumnSpan(VendorCard, 1);
            Grid.SetRow(VendorCard, 0);
            Grid.SetRow(PathCard, 1);
        }

        PointerHeaderGrid.RowSpacing = stacked ? 8 : 0;
        Grid.SetRow(PointerHeaderText, 0);
        Grid.SetColumn(PointerHeaderText, 1);
        Grid.SetColumnSpan(PointerHeaderText, stacked ? 2 : 1);
        Grid.SetRow(PointerHeaderBadge, stacked ? 1 : 0);
        Grid.SetColumn(PointerHeaderBadge, stacked ? 1 : 2);
        PointerHeaderBadge.HorizontalAlignment = stacked ? HorizontalAlignment.Left : HorizontalAlignment.Right;

        ResetPointerGrid.RowSpacing = stacked ? 8 : 0;
        Grid.SetRow(ResetPointerHelp, 0);
        Grid.SetColumn(ResetPointerHelp, 0);
        Grid.SetColumnSpan(ResetPointerHelp, stacked ? 2 : 1);
        Grid.SetRow(ResetPointerButton, stacked ? 1 : 0);
        Grid.SetColumn(ResetPointerButton, stacked ? 0 : 1);
        ResetPointerButton.HorizontalAlignment = stacked ? HorizontalAlignment.Left : HorizontalAlignment.Right;
    }

    private void Reset_Click(object sender, RoutedEventArgs e) => _viewModel?.ResetWindowsSettings();

    private void OpenKreo_Click(object sender, RoutedEventArgs e) => _viewModel?.OpenKreoSoftware();
}
