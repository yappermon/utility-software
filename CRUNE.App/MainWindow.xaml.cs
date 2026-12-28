using System.ComponentModel;
using CRUNE.App.ViewModels;
using CRUNE.App.Windows;
using CRUNE.Core.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;

namespace CRUNE.App;

public sealed partial class MainWindow : Window
{
    private readonly InputRemappingService _input = new();
    private readonly MainViewModel _viewModel;
    private readonly WindowController _windowController;
    private readonly TextBlock[] _sidebarLabels;
    private bool _sidebarExpanded = true;
    private bool _closedByExit;

    public MainWindow()
    {
        InitializeComponent();
        _viewModel = new MainViewModel(_input);
        RootLayout.DataContext = _viewModel;
        _sidebarLabels = [BrandName, BrandVersion, NavHeading, MouseNavText, KeyboardNavText, CameraNavText, SpeedNavText, ProfilesNavText];
        _windowController = new WindowController(WindowInterop.GetHandle(this));
        _windowController.ToggleRequested += ToggleEnabled;
        _windowController.RestoreRequested += ShowWindow;
        _windowController.ExitRequested += ExitApplication;
        _windowController.ErrorReported += message => _viewModel.SetStatus(message);
        _input.InputSent += sent => DispatcherQueue.TryEnqueue(() => _viewModel.ReportInputResult(sent));
        _input.Error += error => DispatcherQueue.TryEnqueue(() => _viewModel.SetStatus(error.Message));

        _ = InitializeInputAsync();

        try
        {
            _windowController.Initialize(System.IO.Path.Combine(AppContext.BaseDirectory, "Assets", "logo.ico"));
        }
        catch (Exception ex) when (ex is Win32Exception or AggregateException)
        {
            _viewModel.SetStatus(ex.Message);
        }

        _windowController.SetEnabledStatus(_viewModel.IsEnabled);
        Closed += MainWindow_Closed;
        NavigateTo(typeof(Pages.MousePage), "Mouse buttons", MouseNav);
    }

    private void NavigateTo(Type page, string title, Button navigationButton)
    {
        PageTitle.Text = title;
        foreach (var button in new[] { MouseNav, KeyboardNav, CameraNav, SpeedNav, ProfilesNav })
        {
            button.Background = (button == navigationButton)
                ? (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["ActiveNavBrush"]
                : (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["ElevatedSurfaceBrush"];
            button.BorderBrush = (button == navigationButton)
                ? (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["PrimaryBrush"]
                : (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["BorderBrush"];
        }
        ContentFrame.Navigate(page, _viewModel);
    }

    private async Task InitializeInputAsync()
    {
        await _viewModel.InitializeInputAsync(WindowInterop.GetHandle(this));
        _windowController.SetEnabledStatus(_viewModel.IsEnabled);
    }

    private void MouseNav_Click(object sender, RoutedEventArgs e) =>
        NavigateTo(typeof(Pages.MousePage), "Mouse buttons", MouseNav);

    private void KeyboardNav_Click(object sender, RoutedEventArgs e) =>
        NavigateTo(typeof(Pages.KeyboardPage), "Keyboard & macros", KeyboardNav);

    private void CameraNav_Click(object sender, RoutedEventArgs e) =>
        NavigateTo(typeof(Pages.CameraPage), "Camera flick", CameraNav);

    private void SpeedNav_Click(object sender, RoutedEventArgs e) =>
        NavigateTo(typeof(Pages.SpeedPage), "Speed & scroll", SpeedNav);

    private void ProfilesNav_Click(object sender, RoutedEventArgs e) =>
        NavigateTo(typeof(Pages.ProfilesPage), "Profiles & device", ProfilesNav);

    private void CollapseButton_Click(object sender, RoutedEventArgs e)
    {
        _sidebarExpanded = !_sidebarExpanded;
        var animation = new DoubleAnimation
        {
            From = SidebarHost.Width,
            To = _sidebarExpanded ? 238 : 104,
            Duration = TimeSpan.FromMilliseconds(190),
            EnableDependentAnimation = true
        };
        var storyboard = new Storyboard();
        Storyboard.SetTarget(animation, SidebarHost);
        Storyboard.SetTargetProperty(animation, "Width");
        storyboard.Children.Add(animation);
        if (!_sidebarExpanded)
        {
            _sidebarLabels.ToList().ForEach(label => label.Visibility = Visibility.Collapsed);
            StatusCard.Visibility = Visibility.Collapsed;
            ToolTipService.SetToolTip(CollapseButton, "Expand navigation");
        }
        else
        {
            _sidebarLabels.ToList().ForEach(label => label.Visibility = Visibility.Visible);
            StatusCard.Visibility = Visibility.Visible;
            ToolTipService.SetToolTip(CollapseButton, "Collapse navigation");
        }
        storyboard.Begin();
    }

    private async void EnabledSwitch_Toggled(object sender, RoutedEventArgs e)
    {
        await _viewModel.SetEnabledAsync(EnabledSwitch.IsOn);
        _windowController.SetEnabledStatus(_viewModel.IsEnabled);
    }

    private async void ToggleEnabled()
    {
        await _viewModel.SetEnabledAsync(!_viewModel.IsEnabled);
        _windowController.SetEnabledStatus(_viewModel.IsEnabled);
    }

    private void ShowWindow() => _windowController.Show();

    private void ExitApplication()
    {
        _closedByExit = true;
        _windowController.AllowClose = true;
        Close();
    }

    private async void MainWindow_Closed(object sender, WindowEventArgs args)
    {
        var errors = new List<Exception>();
        try
        {
            if (_viewModel.IsEnabled)
                await _viewModel.SetEnabledAsync(false);
        }
        catch (Exception ex) { errors.Add(ex); }
        try { await _input.DisposeAsync(); }
        catch (Exception ex) { errors.Add(ex); }
        try { _windowController.Dispose(); }
        catch (Exception ex) { errors.Add(ex); }

        if (errors.Count > 0)
            WindowInterop.ShowMessage(string.Join(Environment.NewLine, errors.Select(error => error.Message)),
                _closedByExit ? "CRUNE shutdown warning" : "CRUNE cleanup warning", warning: true);
    }
}
