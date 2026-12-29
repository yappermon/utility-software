using CRUNE.App.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Navigation;

namespace CRUNE.App.Pages;

public sealed partial class KeyboardPage : Page
{
    private MainViewModel? _viewModel;

    public KeyboardPage()
    {
        InitializeComponent();
        Loaded += (_, _) => UpdateResponsiveLayout(KeyboardRoot.ActualWidth);
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        _viewModel = (MainViewModel)e.Parameter;
        DataContext = _viewModel;
        base.OnNavigatedTo(e);
    }

    private void KeyboardRoot_SizeChanged(object sender, SizeChangedEventArgs e) =>
        UpdateResponsiveLayout(e.NewSize.Width);

    private void UpdateResponsiveLayout(double width)
    {
        var stacked = width < 560;

        CaptureHeaderGrid.RowSpacing = stacked ? 12 : 0;
        Grid.SetRow(CaptureTextPanel, 0);
        Grid.SetColumn(CaptureTextPanel, 1);
        Grid.SetColumnSpan(CaptureTextPanel, stacked ? 2 : 1);
        Grid.SetRow(AddKeyButton, stacked ? 1 : 0);
        Grid.SetColumn(AddKeyButton, stacked ? 0 : 2);
        Grid.SetColumnSpan(AddKeyButton, stacked ? 3 : 1);
        AddKeyButton.HorizontalAlignment = stacked ? HorizontalAlignment.Stretch : HorizontalAlignment.Right;

        SavedHeaderGrid.RowSpacing = stacked ? 8 : 0;
        Grid.SetRow(SavedHeaderText, 0);
        Grid.SetColumn(SavedHeaderText, 1);
        Grid.SetColumnSpan(SavedHeaderText, stacked ? 2 : 1);
        Grid.SetRow(SavedCountBadge, stacked ? 1 : 0);
        Grid.SetColumn(SavedCountBadge, stacked ? 1 : 2);
        SavedCountBadge.HorizontalAlignment = stacked ? HorizontalAlignment.Left : HorizontalAlignment.Right;
    }

    private void KeyboardRowGrid_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (sender is not Grid grid)
            return;
        var compact = e.NewSize.Width < 500;
        var selector = grid.Children.OfType<FrameworkElement>().FirstOrDefault(child => child.Name == "KeyboardRowSelector");
        if (selector is null)
            return;

        grid.RowSpacing = compact ? 10 : 0;
        Grid.SetRow(selector, compact ? 1 : 0);
        Grid.SetColumn(selector, compact ? 0 : 1);
        Grid.SetColumnSpan(selector, compact ? 3 : 1);
    }

    private void AddKey_Click(object sender, RoutedEventArgs e)
    {
        if (_viewModel is null) return;
        _viewModel.IsCapturingKey = true;
        Focus(FocusState.Programmatic);
    }

    private void Page_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (_viewModel?.IsCapturingKey != true)
            return;
        e.Handled = true;
        _viewModel.HandleKeyCapture(e.Key);
    }
}
