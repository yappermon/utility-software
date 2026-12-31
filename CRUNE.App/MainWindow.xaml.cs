using System.ComponentModel;
using System.Runtime.InteropServices;
using CRUNE.App.Services;
using CRUNE.App.ViewModels;
using CRUNE.App.Windows;
using CRUNE.Core.Configuration;
using CRUNE.Core.Input;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Graphics;
using Windows.UI;
using Windows.UI.ViewManagement;

namespace CRUNE.App;

public sealed partial class MainWindow : Window
{
    private const double ExpandedSidebarWidth = 228;
    private const double CollapsedSidebarWidth = 64;
    private const string WordmarkLightSource = "ms-appx:///Assets/crune-wordmark-white.png";
    private const string WordmarkDarkSource = "ms-appx:///Assets/crune-wordmark-dark.png";

    private readonly IInputEngine _input = new InputRemappingService();
    private readonly MainViewModel _viewModel;
    private readonly ThemeService _themeService;
    private readonly WindowController _windowController;
    private readonly AccessibilitySettings _accessibilitySettings = new();
    private string? _wordmarkSource;
    private bool _highContrastSubscribed;
    private readonly (RadioButton Button, TextBlock Label, Grid Content)[] _navItems;
    private NavigationSection _currentSection = NavigationSection.Overview;
    private bool _sidebarExpanded = true;
    private bool _navigationReady;
    private bool _closedByExit;

    public MainWindow()
    {
        InitializeComponent();

        _navItems =
        [
            (OverviewNav, OverviewNavLabel, OverviewNavContent),
            (MouseNav, MouseNavLabel, MouseNavContent),
            (KeyboardNav, KeyboardNavLabel, KeyboardNavContent),
            (ProfilesNav, ProfilesNavLabel, ProfilesNavContent),
            (SettingsNav, SettingsNavLabel, SettingsNavContent)
        ];

        _windowController = new WindowController(WindowInterop.GetHandle(this));
        _viewModel = new MainViewModel(_input);
        _themeService = new ThemeService(RootLayout, _viewModel.ThemePreference);
        _themeService.EffectiveThemeChanged += OnEffectiveThemeChanged;
        TrySubscribeHighContrast();
        UpdateWordmark(_themeService.EffectiveTheme);
        _viewModel.ThemePreferenceChanged += OnThemePreferenceChanged;
        _viewModel.NavigationRequested += OnNavigationRequested;
        _viewModel.ToggleRemapRequested += ToggleEnabled;
        RootLayout.DataContext = _viewModel;

        _windowController.ToggleRequested += ToggleEnabled;
        _windowController.RestoreRequested += ShowWindow;
        _windowController.ExitRequested += ExitApplication;
        _windowController.ErrorReported += message => _viewModel.SetStatus(message);
        _input.InputSent += sent => DispatcherQueue.TryEnqueue(() => _viewModel.ReportInputResult(sent));
        _input.Error += error => DispatcherQueue.TryEnqueue(() => _viewModel.SetStatus(error.Message));
        Closed += MainWindow_Closed;
        RootLayout.SizeChanged += RootLayout_SizeChanged;

        ConfigureWindow();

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

        _navigationReady = true;
        NavigateTo(NavigationSection.Overview);
    }

    private void ConfigureWindow()
    {
        try
        {
            var displayArea = DisplayArea.GetFromWindowId(AppWindow.Id, DisplayAreaFallback.Primary);
            if (displayArea is not null)
            {
                var workArea = displayArea.WorkArea;
                var width = Math.Min(1240, workArea.Width);
                var height = Math.Min(800, workArea.Height);
                var x = workArea.X + Math.Max(0, (workArea.Width - width) / 2);
                var y = workArea.Y + Math.Max(0, (workArea.Height - height) / 2);
                AppWindow.MoveAndResize(new RectInt32(x, y, width, height));
            }
        }
        catch (Exception ex) when (ex is COMException or InvalidOperationException)
        {
            // Keep the system-provided size and position when the display area is unavailable.
        }

        try
        {
            if (AppWindowTitleBar.IsCustomizationSupported())
            {
                ExtendsContentIntoTitleBar = true;
                SetTitleBar(AppTitleBar);
                ApplyTitleBarColors();
            }
            else
            {
                UseNativeTitleBar();
                ApplyTitleBarColors();
            }
        }
        catch (Exception ex) when (ex is COMException or InvalidOperationException)
        {
            UseNativeTitleBar();
            ApplyTitleBarColors();
        }
    }

    private void OnThemePreferenceChanged(UiTheme preference) => _themeService.Apply(preference);

    private void OnEffectiveThemeChanged(ElementTheme theme)
    {
        ApplyTitleBarColors(theme);
        UpdateWordmark(theme);
    }

    private void TrySubscribeHighContrast()
    {
        try
        {
            _accessibilitySettings.HighContrastChanged += AccessibilitySettings_HighContrastChanged;
            _highContrastSubscribed = true;
        }
        catch (Exception ex) when (ex is COMException or InvalidOperationException)
        {
            // The event can be unavailable in unpackaged sessions; ThemeService still refreshes
            // the wordmark when Windows color values change.
        }
    }

    private bool IsHighContrast()
    {
        try
        {
            return _accessibilitySettings.HighContrast;
        }
        catch (Exception ex) when (ex is COMException or InvalidOperationException)
        {
            return false;
        }
    }

    private void AccessibilitySettings_HighContrastChanged(AccessibilitySettings sender, object args) =>
        DispatcherQueue.TryEnqueue(() => UpdateWordmark(_themeService.EffectiveTheme));

    private void UpdateWordmark(ElementTheme theme)
    {
        var highContrast = IsHighContrast();
        WordmarkImage.Visibility = highContrast ? Visibility.Collapsed : Visibility.Visible;
        WordmarkText.Visibility = highContrast ? Visibility.Visible : Visibility.Collapsed;
        if (highContrast)
            return;

        var source = theme == ElementTheme.Light ? WordmarkDarkSource : WordmarkLightSource;
        if (string.Equals(_wordmarkSource, source, StringComparison.Ordinal))
            return;

        WordmarkImage.Source = new BitmapImage(new Uri(source));
        _wordmarkSource = source;
    }

    private void OnNavigationRequested(string destination)
    {
        if (Enum.TryParse<NavigationSection>(destination, ignoreCase: true, out var section))
            NavigateTo(section);
    }

    private void RootLayout_SizeChanged(object sender, SizeChangedEventArgs e) =>
        UpdateFooterLayout(e.NewSize.Width);

    private void UpdateFooterLayout(double width)
    {
        FooterStatusMessage.Visibility = width >= 820 ? Visibility.Visible : Visibility.Collapsed;
        FooterShortcuts.Visibility = width >= 720 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void UseNativeTitleBar()
    {
        ExtendsContentIntoTitleBar = false;
        AppTitleBar.Visibility = Visibility.Collapsed;
        TitleBarRow.Height = new GridLength(0);
    }

    private void ApplyTitleBarColors(ElementTheme? requestedTheme = null)
    {
        var theme = requestedTheme ?? _themeService.EffectiveTheme;
        try
        {
            var titleBar = AppWindow.TitleBar;
            titleBar.BackgroundColor = ThemePalette.GetColor("TitleBarBackgroundColorBrush", theme);
            titleBar.ForegroundColor = ThemePalette.GetColor("TitleBarForegroundColorBrush", theme);
            titleBar.InactiveBackgroundColor = ThemePalette.GetColor("TitleBarBackgroundColorBrush", theme);
            titleBar.InactiveForegroundColor = ThemePalette.GetColor("TitleBarInactiveColorBrush", theme);
            titleBar.ButtonBackgroundColor = Colors.Transparent;
            titleBar.ButtonInactiveBackgroundColor = Colors.Transparent;
            titleBar.ButtonHoverBackgroundColor = ThemePalette.GetColor("TitleBarHoverColorBrush", theme);
            titleBar.ButtonPressedBackgroundColor = ThemePalette.GetColor("TitleBarPressedColorBrush", theme);
            titleBar.ButtonForegroundColor = ThemePalette.GetColor("TitleBarForegroundColorBrush", theme);
            titleBar.ButtonHoverForegroundColor = ThemePalette.GetColor("TitleBarForegroundColorBrush", theme);
            titleBar.ButtonPressedForegroundColor = ThemePalette.GetColor("TitleBarForegroundColorBrush", theme);
            titleBar.ButtonInactiveForegroundColor = ThemePalette.GetColor("TitleBarInactiveColorBrush", theme);
        }
        catch (Exception ex) when (ex is COMException or InvalidOperationException or ArgumentException)
        {
            // Keep standard caption colours if the window has already closed or the title bar is unavailable.
        }
    }

    private void NavItem_Checked(object sender, RoutedEventArgs e)
    {
        if (!_navigationReady || sender is not RadioButton { Tag: string tag } ||
            !Enum.TryParse(tag, out NavigationSection section))
            return;

        NavigateTo(section);
    }

    private void NavigateTo(NavigationSection section)
    {
        if (_currentSection == section && ContentFrame.Content is not null)
        {
            SelectNavItem(section);
            return;
        }

        _currentSection = section;
        SelectNavItem(section);
        ContentFrame.Navigate(PageTypeFor(section), _viewModel, new EntranceNavigationTransitionInfo());
    }

    private void SelectNavItem(NavigationSection section)
    {
        foreach (var item in _navItems)
            item.Button.IsChecked = string.Equals(item.Button.Tag as string, section.ToString(), StringComparison.Ordinal);
    }

    private static Type PageTypeFor(NavigationSection section) => section switch
    {
        NavigationSection.Overview => typeof(Pages.OverviewPage),
        NavigationSection.Mouse => typeof(Pages.MousePage),
        NavigationSection.Keyboard => typeof(Pages.KeyboardPage),
        NavigationSection.Profiles => typeof(Pages.ProfilesPage),
        NavigationSection.Settings => typeof(Pages.SpeedPage),
        _ => typeof(Pages.OverviewPage)
    };

    private void CollapseButton_Click(object sender, RoutedEventArgs e) =>
        SetSidebarExpanded(!_sidebarExpanded);

    private void SetSidebarExpanded(bool expanded)
    {
        _sidebarExpanded = expanded;

        foreach (var (button, label, content) in _navItems)
        {
            label.Visibility = expanded ? Visibility.Visible : Visibility.Collapsed;
            content.HorizontalAlignment = expanded ? HorizontalAlignment.Stretch : HorizontalAlignment.Center;
            button.Padding = expanded ? new Thickness(12, 0, 12, 0) : new Thickness(0);
            button.HorizontalContentAlignment = expanded ? HorizontalAlignment.Stretch : HorizontalAlignment.Center;
            ToolTipService.SetToolTip(button, expanded ? null : button.Tag as string);
        }

        WorkspaceLabel.Visibility = expanded ? Visibility.Visible : Visibility.Collapsed;

        if (expanded)
        {
            SidebarHeader.Margin = new Thickness(14, 4, 10, 0);
            Grid.SetColumn(CollapseButton, 1);
            Grid.SetColumnSpan(CollapseButton, 1);
            CollapseButton.HorizontalAlignment = HorizontalAlignment.Right;
            CollapseIcon.Glyph = "\uE76B";
        }
        else
        {
            SidebarHeader.Margin = new Thickness(0, 4, 0, 0);
            Grid.SetColumn(CollapseButton, 0);
            Grid.SetColumnSpan(CollapseButton, 2);
            CollapseButton.HorizontalAlignment = HorizontalAlignment.Center;
            CollapseIcon.Glyph = "\uE76C";
        }

        var labelText = expanded ? "Collapse sidebar" : "Expand sidebar";
        ToolTipService.SetToolTip(CollapseButton, labelText);
        AutomationProperties.SetName(CollapseButton, labelText);

        SidebarHost.Width = expanded ? ExpandedSidebarWidth : CollapsedSidebarWidth;
    }

    private async Task InitializeInputAsync()
    {
        await _viewModel.InitializeInputAsync(WindowInterop.GetHandle(this));
        _windowController.SetEnabledStatus(_viewModel.IsEnabled);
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
        try
        {
            _viewModel.ThemePreferenceChanged -= OnThemePreferenceChanged;
            _viewModel.NavigationRequested -= OnNavigationRequested;
            _viewModel.ToggleRemapRequested -= ToggleEnabled;
            _themeService.EffectiveThemeChanged -= OnEffectiveThemeChanged;
            if (_highContrastSubscribed)
            {
                try
                {
                    _accessibilitySettings.HighContrastChanged -= AccessibilitySettings_HighContrastChanged;
                }
                catch (Exception ex) when (ex is COMException or InvalidOperationException)
                {
                }
            }
            _themeService.Dispose();
        }
        catch (Exception ex) { errors.Add(ex); }
        try { _windowController.Dispose(); }
        catch (Exception ex) { errors.Add(ex); }

        if (errors.Count > 0)
            WindowInterop.ShowMessage(string.Join(Environment.NewLine, errors.Select(error => error.Message)),
                _closedByExit ? "CRUNE shutdown warning" : "CRUNE cleanup warning", warning: true);
    }
}

internal enum NavigationSection
{
    Overview,
    Mouse,
    Keyboard,
    Profiles,
    Settings
}
