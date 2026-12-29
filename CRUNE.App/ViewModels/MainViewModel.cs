using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using CRUNE.Core.Configuration;
using CRUNE.Core.Input;
using CRUNE.Core.Windows;
using Windows.System;

namespace CRUNE.App.ViewModels;

public sealed class MainViewModel : INotifyPropertyChanged
{
    private readonly IniConfigurationStore _store;
    private readonly UiSettingsStore _uiSettingsStore;
    private readonly InputRemappingService _input;
    private readonly SemaphoreSlim _enabledGate = new(1, 1);
    private BindConfig _config;
    private UiTheme _theme;
    private string? _startupConfigNotice;
    private string _status = "Ready";
    private string _keyboardSearch = "";
    private bool _capturingKey;
    private double _mouseSpeed = 10;
    private double _scrollSpeed = 3;
    private double _flickAngle;
    private double _flickCounts;
    private double _clickDelay;
    private double _fireDelay;
    private bool _enhancePointerPrecision;

    public MainViewModel(InputRemappingService input, IniConfigurationStore? store = null, UiSettingsStore? uiSettingsStore = null)
    {
        _input = input;
        _store = store ?? new IniConfigurationStore();
        _uiSettingsStore = uiSettingsStore ?? new UiSettingsStore();
        _theme = _uiSettingsStore.Load();
        try
        {
            var result = _store.Load();
            _config = result.Config;
            if (result.Warnings.Count > 0)
            {
                _startupConfigNotice = "Some invalid settings were skipped: " + string.Join("; ", result.Warnings.Take(3));
                Status = _startupConfigNotice;
            }
        }
        catch (InvalidOperationException ex)
        {
            _config = new BindConfig();
            _startupConfigNotice = ex.Message + " Default settings are active until this is corrected.";
            Status = _startupConfigNotice;
        }

        _flickAngle = _config.FlickAngleDegrees;
        _flickCounts = _config.FlickMouseCountsPer360;
        _clickDelay = _config.Current.ClickDelayMs;
        _fireDelay = _config.Current.FireDelayMs;
        MouseBindings = new ObservableCollection<MouseBindingViewModel>(
        [
            new(this, MouseButtonId.XButton1, "Side Button 1"),
            new(this, MouseButtonId.XButton2, "Side Button 2"),
            new(this, MouseButtonId.Middle, "Middle Button"),
            new(this, MouseButtonId.Right, "Right Button"),
            new(this, MouseButtonId.Left, "Left Button")
        ]);
        KeyboardBindings = [];
        OverviewKeyboardBindings = [];
        ProfileSlots = new ObservableCollection<ProfileSlotViewModel>(
            Enumerable.Range(0, 4).Select(index => new ProfileSlotViewModel(this, index)));

        ToggleEnabledCommand = new RelayCommand(_ => _ = SetEnabledAsync(!IsEnabled));
        BeginKeyCaptureCommand = new RelayCommand(_ => IsCapturingKey = true);
        ResetProfileCommand = new RelayCommand(_ => ResetActiveProfile());
        CreateProfileCommand = new RelayCommand(parameter => CreateProfile(parameter as string ?? ""));
        RefreshProfileItems();
        RefreshKeyboardBindings();
        ReadSystemSettings();
        _input.UpdateConfiguration(_config);
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    public event Action<UiTheme>? ThemePreferenceChanged;
    public event Action<string>? NavigationRequested;
    public event Action? ToggleRemapRequested;
    public ObservableCollection<MouseBindingViewModel> MouseBindings { get; }
    public ObservableCollection<KeyboardBindingViewModel> KeyboardBindings { get; }
    public ObservableCollection<KeyboardBindingViewModel> OverviewKeyboardBindings { get; }
    public ObservableCollection<ProfileSlotViewModel> ProfileSlots { get; }
    public IReadOnlyList<ActionInfo> AvailableActions => ActionCatalog.All;
    public ICommand ToggleEnabledCommand { get; }
    public ICommand BeginKeyCaptureCommand { get; }
    public ICommand ResetProfileCommand { get; }
    public ICommand CreateProfileCommand { get; }
    public int ActiveProfileIndex => _config.ActiveProfileIndex;
    public string ActiveProfileName => _config.Current.Name;
    public string ActiveProfileSlotText => $"Slot {_config.ActiveProfileIndex + 1} of 4";
    public string SavedProfileCountText
    {
        get
        {
            var count = _config.Profiles.Count(profile =>
                !profile.Name.StartsWith("Empty Profile ", StringComparison.Ordinal));
            return $"{count} of 4 slots in use";
        }
    }
    public bool HasKeyboardBindings => KeyboardBindings.Count > 0;
    public bool HasOverviewKeyboardBindings => OverviewKeyboardBindings.Count > 0;
    public bool HasAnyKeyboardBindings => _config.Current.KeyboardBindings.Count > 0;
    public int KeyboardBindingCount => _config.Current.KeyboardBindings.Count;
    public string KeyboardBindingCountText => KeyboardBindingCount == 1 ? "1 binding" : $"{KeyboardBindingCount} bindings";
    public string KeyboardEmptyTitle => HasAnyKeyboardBindings ? "No matching bindings" : "No keyboard bindings yet";
    public string KeyboardEmptyMessage => HasAnyKeyboardBindings
        ? "Try a different key name, action, or category in the search box."
        : "Choose Add key binding, then press the key you want to remap.";
    public string SettingsPath => _store.Path;
    public UiTheme ThemePreference => _theme;
    public IReadOnlyList<string> ThemeOptions { get; } = new[] { "System", "Light", "Dark" };
    public string ThemeSettingsPath => _uiSettingsStore.Path;
    public string ThemeSummary => _theme switch
    {
        UiTheme.Light => "Light appearance is active.",
        UiTheme.Dark => "Dark appearance is active.",
        _ => "Following the Windows app theme. Changes apply live."
    };

    /// <summary>0 = System, 1 = Light, 2 = Dark. Bound to the Appearance segmented picker.</summary>
    public int ThemeIndex
    {
        get => (int)_theme;
        set
        {
            var theme = value switch
            {
                1 => UiTheme.Light,
                2 => UiTheme.Dark,
                _ => UiTheme.System
            };
            if (_theme == theme) return;
            _theme = theme;
            OnPropertyChanged();
            OnPropertyChanged(nameof(ThemePreference));
            OnPropertyChanged(nameof(ThemeSummary));
            if (!_uiSettingsStore.TrySave(theme))
                Status = "Theme applied for this session, but ui-settings.json could not be saved.";
            ThemePreferenceChanged?.Invoke(theme);
        }
    }

    public string Status
    {
        get => _status;
        private set
        {
            if (_status == value) return;
            _status = value;
            OnPropertyChanged();
        }
    }

    public bool IsEnabled => _config.Enabled;
    public bool RemapEnabled => _config.Enabled;
    public string RemapStateText => IsEnabled ? "Active" : "Paused";
    public string RemapStateDescription => IsEnabled
        ? "Input hooks are active for the selected profile."
        : "Remapping is paused. Use the switch or press F8 to resume.";

    public void RequestNavigation(string destination) => NavigationRequested?.Invoke(destination);

    public void RequestToggleEnabled() => ToggleRemapRequested?.Invoke();

    public bool IsCapturingKey
    {
        get => _capturingKey;
        set
        {
            if (_capturingKey == value) return;
            _capturingKey = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(KeyCaptureText));
        }
    }

    public string KeyCaptureText => IsCapturingKey ? "Press a key to bind (Esc cancels)." : "F8 and F9 are reserved for CRUNE.";

    public string KeyboardSearch
    {
        get => _keyboardSearch;
        set
        {
            if (_keyboardSearch == value) return;
            _keyboardSearch = value;
            OnPropertyChanged();
            RefreshKeyboardBindings();
        }
    }

    public double FlickAngle
    {
        get => _flickAngle;
        set
        {
            var normalized = BindConfig.NormalizeAngle((int)Math.Round(value / 30) * 30);
            if (_config.FlickAngleDegrees == normalized) return;
            _flickAngle = normalized;
            _config.FlickAngleDegrees = normalized;
            OnPropertyChanged();
            SaveConfiguration();
        }
    }

    public double FlickCounts
    {
        get => _flickCounts;
        set
        {
            var normalized = Math.Clamp((int)Math.Round(value / 25) * 25, 1, 10000);
            if (_config.FlickMouseCountsPer360 == normalized) return;
            _flickCounts = normalized;
            _config.FlickMouseCountsPer360 = normalized;
            OnPropertyChanged();
            SaveConfiguration();
        }
    }

    public double ClickDelay
    {
        get => _clickDelay;
        set
        {
            var normalized = Math.Clamp((int)Math.Round(value), 1, 200);
            if (_config.Current.ClickDelayMs == normalized) return;
            _clickDelay = normalized;
            _config.Current.ClickDelayMs = normalized;
            OnPropertyChanged();
            SaveConfiguration();
            RefreshInputConfiguration();
        }
    }

    public double FireDelay
    {
        get => _fireDelay;
        set
        {
            var normalized = Math.Clamp((int)Math.Round(value), 1, 200);
            if (_config.Current.FireDelayMs == normalized) return;
            _fireDelay = normalized;
            _config.Current.FireDelayMs = normalized;
            OnPropertyChanged();
            SaveConfiguration();
            RefreshInputConfiguration();
        }
    }

    public double MouseSpeed
    {
        get => _mouseSpeed;
        set
        {
            var normalized = Math.Clamp((int)Math.Round(value), 1, 20);
            if ((int)_mouseSpeed == normalized) return;
            try
            {
                WindowsSystemSettings.WriteMouseSpeed(normalized);
                _mouseSpeed = normalized;
                OnPropertyChanged();
                Status = "Windows pointer speed updated.";
            }
            catch (System.ComponentModel.Win32Exception ex)
            {
                Status = ex.Message;
                OnPropertyChanged(nameof(MouseSpeed));
            }
        }
    }

    public double ScrollSpeed
    {
        get => _scrollSpeed;
        set
        {
            var normalized = Math.Clamp((int)Math.Round(value), 1, 10);
            if ((int)_scrollSpeed == normalized) return;
            try
            {
                WindowsSystemSettings.WriteScrollLines(normalized);
                _scrollSpeed = normalized;
                OnPropertyChanged();
                Status = "Windows scroll speed updated.";
            }
            catch (System.ComponentModel.Win32Exception ex)
            {
                Status = ex.Message;
                OnPropertyChanged(nameof(ScrollSpeed));
            }
        }
    }

    public bool EnhancePointerPrecision
    {
        get => _enhancePointerPrecision;
        set
        {
            if (_enhancePointerPrecision == value) return;
            try
            {
                WindowsSystemSettings.WriteEnhancePointerPrecision(value);
                _enhancePointerPrecision = value;
                OnPropertyChanged();
                Status = "Windows pointer precision updated.";
            }
            catch (System.ComponentModel.Win32Exception ex)
            {
                Status = ex.Message;
                OnPropertyChanged();
            }
        }
    }

    public async Task InitializeInputAsync(nint windowHandle)
    {
        _input.SetApplicationWindow(windowHandle);
        await _enabledGate.WaitAsync();
        try
        {
            if (!_config.Enabled)
                return;
            try
            {
                await _input.StartAsync();
                if (_startupConfigNotice is null)
                    Status = "Input hooks ready.";
            }
            catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or AggregateException)
            {
                _config.Enabled = false;
                _input.UpdateConfiguration(_config);
                SaveConfiguration();
                Status = ex.Message;
                NotifyRemapState();
            }
        }
        finally
        {
            _enabledGate.Release();
        }
    }

    public async Task SetEnabledAsync(bool enabled)
    {
        await _enabledGate.WaitAsync();
        try
        {
            if (_config.Enabled == enabled)
                return;
            if (enabled)
            {
                _config.Enabled = true;
                _input.UpdateConfiguration(_config);
                try
                {
                    await _input.StartAsync();
                    Status = "Input hooks ready.";
                }
                catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or AggregateException)
                {
                    _config.Enabled = false;
                    _input.UpdateConfiguration(_config);
                    Status = ex.Message;
                }
            }
            else
            {
                _config.Enabled = false;
                _input.UpdateConfiguration(_config);
                try
                {
                    await _input.StopAsync();
                    Status = "Remapping paused. Press F8 to resume.";
                }
                catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or AggregateException)
                {
                    Status = ex.Message;
                }
            }

            SaveConfiguration();
            NotifyRemapState();
        }
        finally
        {
            _enabledGate.Release();
        }
    }

    public void HandleKeyCapture(VirtualKey key)
    {
        if (!IsCapturingKey) return;
        IsCapturingKey = false;
        if (key == VirtualKey.Escape)
        {
            Status = "Key binding canceled.";
            return;
        }
        if (key is VirtualKey.F8 or VirtualKey.F9)
        {
            Status = "F8 and F9 are reserved for CRUNE.";
            return;
        }
        var virtualKey = (int)key;
        _config.Current.KeyboardBindings[virtualKey] = BindAction.Default;
        SaveConfiguration();
        RefreshKeyboardBindings();
        Status = $"{key} added. Choose an action from its menu.";
    }

    public void ChangeAction(MouseButtonId button, BindAction action)
    {
        _config.Current.Bindings[button] = action;
        SaveConfiguration();
        RefreshInputConfiguration();
    }

    public void ChangeAction(int virtualKey, BindAction action)
    {
        if (action == BindAction.Default)
            _config.Current.KeyboardBindings.Remove(virtualKey);
        else
            _config.Current.KeyboardBindings[virtualKey] = action;
        SaveConfiguration();
        RefreshKeyboardBindings();
        RefreshInputConfiguration();
    }

    public void SelectProfile(int index)
    {
        if (index is < 0 or >= 4 || index == _config.ActiveProfileIndex) return;
        _config.ActiveProfileIndex = index;
        _clickDelay = _config.Current.ClickDelayMs;
        _fireDelay = _config.Current.FireDelayMs;
        OnPropertyChanged(nameof(ActiveProfileName));
        OnPropertyChanged(nameof(ActiveProfileIndex));
        OnPropertyChanged(nameof(ActiveProfileSlotText));
        OnPropertyChanged(nameof(ClickDelay));
        OnPropertyChanged(nameof(FireDelay));
        RefreshProfileItems();
        RefreshKeyboardBindings();
        RefreshMouseBindings();
        SaveConfiguration();
        RefreshInputConfiguration();
    }

    public void ResetActiveProfile()
    {
        var profile = _config.Current;
        foreach (var button in Enum.GetValues<MouseButtonId>())
            profile.Bindings[button] = BindAction.Default;
        profile.KeyboardBindings.Clear();
        profile.ClickDelayMs = 15;
        profile.FireDelayMs = 16;
        _clickDelay = profile.ClickDelayMs;
        _fireDelay = profile.FireDelayMs;
        OnPropertyChanged(nameof(ClickDelay));
        OnPropertyChanged(nameof(FireDelay));
        RefreshKeyboardBindings();
        RefreshMouseBindings();
        SaveConfiguration();
        RefreshInputConfiguration();
        Status = "Active profile reset.";
    }

    public bool CreateProfile(string name)
    {
        var cleanName = name.Trim();
        if (cleanName.Length == 0)
        {
            Status = "Enter a name for the new profile.";
            return false;
        }
        var slot = Array.FindIndex(_config.Profiles, profile => profile.Name.StartsWith("Empty Profile ", StringComparison.Ordinal));
        if (slot < 0)
        {
            Status = "All four V7-compatible profile slots are in use. Remove one before creating another.";
            return false;
        }

        var profile = new MouseProfile(cleanName);
        foreach (var button in Enum.GetValues<MouseButtonId>())
            profile.Bindings[button] = BindAction.Default;
        _config.Profiles[slot] = profile;
        _config.ActiveProfileIndex = slot;
        _clickDelay = profile.ClickDelayMs;
        _fireDelay = profile.FireDelayMs;
        OnPropertyChanged(nameof(ActiveProfileIndex));
        OnPropertyChanged(nameof(ActiveProfileName));
        OnPropertyChanged(nameof(ActiveProfileSlotText));
        OnPropertyChanged(nameof(ClickDelay));
        OnPropertyChanged(nameof(FireDelay));
        RefreshProfileItems();
        RefreshKeyboardBindings();
        RefreshMouseBindings();
        SaveConfiguration();
        RefreshInputConfiguration();
        Status = $"Created profile “{cleanName}”.";
        return true;
    }

    public void RemoveProfile(int index)
    {
        if (index is < 0 or >= 4) return;
        var empty = new MouseProfile($"Empty Profile {index + 1}");
        foreach (var button in Enum.GetValues<MouseButtonId>())
            empty.Bindings[button] = BindAction.Default;
        _config.Profiles[index] = empty;
        if (_config.ActiveProfileIndex == index)
            _config.ActiveProfileIndex = 0;
        _clickDelay = _config.Current.ClickDelayMs;
        _fireDelay = _config.Current.FireDelayMs;
        OnPropertyChanged(nameof(ActiveProfileName));
        OnPropertyChanged(nameof(ActiveProfileIndex));
        OnPropertyChanged(nameof(ActiveProfileSlotText));
        OnPropertyChanged(nameof(ClickDelay));
        OnPropertyChanged(nameof(FireDelay));
        RefreshProfileItems();
        RefreshMouseBindings();
        RefreshKeyboardBindings();
        SaveConfiguration();
        RefreshInputConfiguration();
        Status = "Profile removed. Its slot is available for a new profile.";
    }

    public void ResetWindowsSettings()
    {
        try
        {
            WindowsSystemSettings.WriteMouseSpeed(10);
            WindowsSystemSettings.WriteScrollLines(3);
            WindowsSystemSettings.WriteEnhancePointerPrecision(false);
            _mouseSpeed = 10;
            _scrollSpeed = 3;
            _enhancePointerPrecision = false;
            OnPropertyChanged(nameof(MouseSpeed));
            OnPropertyChanged(nameof(ScrollSpeed));
            OnPropertyChanged(nameof(EnhancePointerPrecision));
            Status = "Pointer and scroll values reset to standard Windows defaults.";
        }
        catch (System.ComponentModel.Win32Exception ex)
        {
            Status = ex.Message;
            ReadSystemSettings();
        }
    }

    public void ReportInputResult(bool sent) =>
        Status = sent ? "Input sent." : "Windows rejected simulated input. Check elevation and target-app input mode.";

    public void SetStatus(string message) => Status = message;

    public void OpenKreoSoftware()
    {
        const string executable = @"C:\Program Files (x86)\Kreo Harpy Gaming Mouse\DevDock.exe";
        if (!File.Exists(executable))
        {
            Status = $"Optional Kreo software was not found at {executable}";
            return;
        }
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(executable)
            {
                UseShellExecute = true
            });
            Status = "Opened the optional Kreo Harpy software.";
        }
        catch (System.ComponentModel.Win32Exception ex)
        {
            Status = $"Could not open Kreo software: {ex.Message}";
        }
    }

    private void ReadSystemSettings()
    {
        try
        {
            _mouseSpeed = WindowsSystemSettings.ReadMouseSpeed();
            _scrollSpeed = WindowsSystemSettings.ReadScrollLines();
            _enhancePointerPrecision = WindowsSystemSettings.ReadEnhancePointerPrecision();
        }
        catch (System.ComponentModel.Win32Exception ex)
        {
            Status = $"Could not read Windows pointer settings: {ex.Message}";
        }
    }

    private void RefreshProfileItems()
    {
        foreach (var profile in ProfileSlots)
            profile.Refresh();
        OnPropertyChanged(nameof(ActiveProfileName));
        OnPropertyChanged(nameof(ActiveProfileSlotText));
        OnPropertyChanged(nameof(SavedProfileCountText));
    }

    private void RefreshMouseBindings()
    {
        foreach (var binding in MouseBindings)
            binding.Refresh();
    }

    private void RefreshKeyboardBindings()
    {
        KeyboardBindings.Clear();
        OverviewKeyboardBindings.Clear();
        var query = KeyboardSearch.Trim();
        foreach (var (key, action) in _config.Current.KeyboardBindings.OrderBy(entry => entry.Key))
        {
            var name = Enum.IsDefined(typeof(VirtualKey), key) ? ((VirtualKey)key).ToString() : $"VK {key}";
            var info = ActionCatalog.Get(action);
            var item = new KeyboardBindingViewModel(this, key, name, action);
            OverviewKeyboardBindings.Add(item);
            if (query.Length > 0 &&
                !name.Contains(query, StringComparison.OrdinalIgnoreCase) &&
                !info.Title.Contains(query, StringComparison.OrdinalIgnoreCase) &&
                !info.Category.Contains(query, StringComparison.OrdinalIgnoreCase))
                continue;
            KeyboardBindings.Add(item);
        }

        OnPropertyChanged(nameof(HasKeyboardBindings));
        OnPropertyChanged(nameof(HasOverviewKeyboardBindings));
        OnPropertyChanged(nameof(HasAnyKeyboardBindings));
        OnPropertyChanged(nameof(KeyboardBindingCount));
        OnPropertyChanged(nameof(KeyboardBindingCountText));
        OnPropertyChanged(nameof(KeyboardEmptyTitle));
        OnPropertyChanged(nameof(KeyboardEmptyMessage));
    }

    private void NotifyRemapState()
    {
        OnPropertyChanged(nameof(IsEnabled));
        OnPropertyChanged(nameof(RemapEnabled));
        OnPropertyChanged(nameof(RemapStateText));
        OnPropertyChanged(nameof(RemapStateDescription));
    }

    private void RefreshInputConfiguration() => _input.UpdateConfiguration(_config);

    internal BindAction MouseAction(MouseButtonId button) =>
        _config.Current.Bindings.TryGetValue(button, out var action) ? action : BindAction.Default;

    internal string ProfileName(int index) => _config.Profiles[index].Name;

    private void SaveConfiguration()
    {
        try
        {
            _store.Save(_config);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            Status = $"Could not save settings: {ex.Message}";
        }
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}

public sealed class MouseBindingViewModel : INotifyPropertyChanged
{
    private readonly MainViewModel _owner;
    private BindAction _action;

    public MouseBindingViewModel(MainViewModel owner, MouseButtonId button, string name)
    {
        _owner = owner;
        Button = button;
        Name = name;
        BadgeText = button switch
        {
            MouseButtonId.Left => "L",
            MouseButtonId.Right => "R",
            MouseButtonId.Middle => "M",
            MouseButtonId.XButton1 => "S1",
            MouseButtonId.XButton2 => "S2",
            _ => "?"
        };
        _action = owner.MouseAction(button);
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    public MouseButtonId Button { get; }
    public string Name { get; }
    public string BadgeText { get; }
    public IReadOnlyList<ActionInfo> Actions => ActionCatalog.All;
    public string ActionTitle => ActionCatalog.Get(_action).Title;
    public string ActionCategory => ActionCatalog.Get(_action).Category;
    public string ActionTag => ActionCatalog.Get(_action).Tag;
    public string ActionMeta => $"{ActionCategory} · {ActionTag}";
    public bool IsDefault => _action == BindAction.Default;
    public BindAction Action
    {
        get => _action;
        set
        {
            if (_action == value) return;
            _action = value;
            OnPropertyChanged();
            NotifyActionDetails();
            _owner.ChangeAction(Button, value);
        }
    }

    public void Refresh()
    {
        _action = _owner.MouseAction(Button);
        OnPropertyChanged(nameof(Action));
        NotifyActionDetails();
    }

    private void NotifyActionDetails()
    {
        OnPropertyChanged(nameof(ActionTitle));
        OnPropertyChanged(nameof(ActionCategory));
        OnPropertyChanged(nameof(ActionTag));
        OnPropertyChanged(nameof(ActionMeta));
        OnPropertyChanged(nameof(IsDefault));
    }

    private void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public sealed class KeyboardBindingViewModel : INotifyPropertyChanged
{
    private readonly MainViewModel _owner;
    private readonly ICommand _removeCommand;
    private BindAction _action;

    public KeyboardBindingViewModel(MainViewModel owner, int virtualKey, string keyName, BindAction action)
    {
        _owner = owner;
        VirtualKey = virtualKey;
        KeyName = keyName;
        _action = action;
        _removeCommand = new RelayCommand(_ => _owner.ChangeAction(VirtualKey, BindAction.Default));
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    public int VirtualKey { get; }
    public string KeyName { get; }
    public IReadOnlyList<ActionInfo> Actions => ActionCatalog.All;
    public string ActionTitle => ActionCatalog.Get(_action).Title;
    public string ActionCategory => ActionCatalog.Get(_action).Category;
    public string ActionTag => ActionCatalog.Get(_action).Tag;
    public string ActionMeta => $"{ActionCategory} · {ActionTag}";
    public bool IsDefault => _action == BindAction.Default;
    public BindAction Action
    {
        get => _action;
        set
        {
            if (_action == value) return;
            _action = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(ActionTitle));
            OnPropertyChanged(nameof(ActionCategory));
            OnPropertyChanged(nameof(ActionTag));
            OnPropertyChanged(nameof(ActionMeta));
            OnPropertyChanged(nameof(IsDefault));
            _owner.ChangeAction(VirtualKey, value);
        }
    }

    public ICommand RemoveCommand => _removeCommand;

    private void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public sealed class ProfileSlotViewModel(MainViewModel owner, int index) : INotifyPropertyChanged
{
    private readonly ICommand _selectCommand = new RelayCommand(_ => owner.SelectProfile(index));
    public event PropertyChangedEventHandler? PropertyChanged;
    public int Index { get; } = index;
    public string Name { get; private set; } = "";
    public bool IsActive { get; private set; }
    public bool IsEmpty { get; private set; }
    public bool IsSaved => !IsActive && !IsEmpty;
    public bool CanRemove => !IsEmpty;
    public bool CanUse => !IsEmpty && !IsActive;
    public string SlotLabel => $"SLOT {Index + 1}";
    public string StatusLabel => IsEmpty ? "EMPTY SLOT" : IsActive ? "ACTIVE" : "SAVED";
    public string Hint => IsEmpty
        ? "Available for a new profile."
        : IsActive ? "Currently active in this session."
        : "Saved map ready to switch.";
    public ICommand SelectCommand => _selectCommand;

    public void Refresh()
    {
        Name = owner.ProfileName(Index);
        IsActive = owner.ActiveProfileIndex == Index;
        IsEmpty = Name.StartsWith("Empty Profile ", StringComparison.Ordinal);
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Name)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsActive)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsEmpty)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSaved)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CanRemove)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CanUse)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(StatusLabel)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Hint)));
    }
}
