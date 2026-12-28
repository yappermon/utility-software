using CRUNE.Core.Configuration;
using Microsoft.UI.Xaml;
using Windows.UI;
using Windows.UI.ViewManagement;

namespace CRUNE.App.Services;

/// <summary>
/// Applies the Light/Dark/System preference to the window root and follows live
/// Windows theme changes while System is selected.
/// </summary>
public sealed class ThemeService : IDisposable
{
    private readonly UISettings _uiSettings = new();
    private readonly FrameworkElement _root;
    private UiTheme _preference;
    private bool _disposed;
    private bool _updateQueued;

    public ThemeService(FrameworkElement root, UiTheme initialPreference)
    {
        CrashDiagnostic.Stage($"ThemeService constructor entry preference={initialPreference}");
        _root = root;
        _preference = initialPreference;
        _root.ActualThemeChanged += Root_ActualThemeChanged;
        _uiSettings.ColorValuesChanged += UiSettings_ColorValuesChanged;
        try
        {
            Apply(initialPreference);
            CrashDiagnostic.Stage($"ThemeService constructor completed preference={initialPreference}");
        }
        catch (Exception ex)
        {
            CrashDiagnostic.Stage("ThemeService constructor failed", ex);
            throw;
        }
    }

    public event Action<ElementTheme>? EffectiveThemeChanged;

    public UiTheme Preference => _preference;

    public ElementTheme EffectiveTheme { get; private set; } = ElementTheme.Dark;

    public void Apply(UiTheme preference)
    {
        CrashDiagnostic.Stage($"ThemeService.Apply entry preference={preference}");
        try
        {
            _preference = preference;
        var effective = preference switch
        {
            UiTheme.Light => ElementTheme.Light,
            UiTheme.Dark => ElementTheme.Dark,
            _ => IsSystemLightTheme() ? ElementTheme.Light : ElementTheme.Dark
        };

        if (_root.RequestedTheme != effective)
            _root.RequestedTheme = effective;

            EffectiveTheme = effective;
            EffectiveThemeChanged?.Invoke(effective);
            CrashDiagnostic.Stage($"ThemeService.Apply completed effective={effective}");
        }
        catch (Exception ex)
        {
            CrashDiagnostic.Stage($"ThemeService.Apply failed preference={preference}", ex);
            throw;
        }
    }

    private bool IsSystemLightTheme()
    {
        try
        {
            var background = _uiSettings.GetColorValue(UIColorType.Background);
            return ((5 * background.R) + (2 * background.G) + background.B) > (8 * 128);
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.Runtime.InteropServices.COMException)
        {
            return false;
        }
    }

    private void Root_ActualThemeChanged(FrameworkElement sender, object args)
    {
        EffectiveTheme = sender.ActualTheme == ElementTheme.Light ? ElementTheme.Light : ElementTheme.Dark;
        EffectiveThemeChanged?.Invoke(EffectiveTheme);
    }

    private void UiSettings_ColorValuesChanged(UISettings sender, object args)
    {
        if (_disposed || _preference != UiTheme.System || _updateQueued)
            return;

        _updateQueued = true;
        if (!_root.DispatcherQueue.TryEnqueue(() =>
            {
                _updateQueued = false;
                if (!_disposed && _preference == UiTheme.System)
                    Apply(UiTheme.System);
            }))
            _updateQueued = false;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _uiSettings.ColorValuesChanged -= UiSettings_ColorValuesChanged;
        _root.ActualThemeChanged -= Root_ActualThemeChanged;
    }
}
