using System.Collections;
using CRUNE.App.Services;
using CRUNE.Core.Configuration;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.System;

namespace CRUNE.App.Controls;

/// <summary>
/// Reusable glass binding picker used by both Mouse and Keyboard rows. The closed control is a
/// glass pill; opening it shows category segments and action segments grouped by category.
/// Selecting an option updates SelectedAction immediately (TwoWay bindable) and never touches
/// the underlying binding logic.
/// </summary>
public sealed partial class BindingSelector : UserControl
{
    public static readonly DependencyProperty ItemsSourceProperty = DependencyProperty.Register(
        nameof(ItemsSource), typeof(object), typeof(BindingSelector), new PropertyMetadata(null, OnItemsSourceChanged));

    public static readonly DependencyProperty SelectedActionProperty = DependencyProperty.Register(
        nameof(SelectedAction), typeof(BindAction), typeof(BindingSelector), new PropertyMetadata(BindAction.Default, OnSelectedActionChanged));

    private readonly string _optionGroupName = "BindOption_" + Guid.NewGuid().ToString("N");
    private IReadOnlyList<ActionInfo> _actions = ActionCatalog.All;
    private List<string> _categories = [];
    private DataTemplate? _optionTemplate;
    private Style? _chipStyle;
    private bool _buildingOptions;
    private bool _isLoaded;
    private BindAction? _lastDisplayedAction;
    private Storyboard? _pulseStoryboard;

    public BindingSelector()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            _isLoaded = true;
            _lastDisplayedAction = SelectedAction;
        };
        Unloaded += (_, _) => _isLoaded = false;
        UpdateDisplay(animate: false);
    }

    public object? ItemsSource
    {
        get => GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    public BindAction SelectedAction
    {
        get => (BindAction)GetValue(SelectedActionProperty);
        set => SetValue(SelectedActionProperty, value);
    }

    private static void OnItemsSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((BindingSelector)d).LoadActions();

    private static void OnSelectedActionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((BindingSelector)d).UpdateDisplay(animate: true);

    private void LoadActions()
    {
        if (ItemsSource is IEnumerable items)
        {
            var list = items.OfType<ActionInfo>().ToList();
            _actions = list.Count > 0 ? list : ActionCatalog.All;
        }
        else
        {
            _actions = ActionCatalog.All;
        }

        _categories = _actions.Select(action => action.Category).Distinct().ToList();
        UpdateDisplay(animate: false);
    }

    private void UpdateDisplay(bool animate)
    {
        var info = _actions.FirstOrDefault(action => action.Action == SelectedAction)
                   ?? ActionCatalog.Get(SelectedAction);
        ActionTitle.Text = info.Title;
        CategoryLabel.Text = info.Category;
        TagLabel.Text = info.Tag;
        AutomationProperties.SetName(SelectorButton, $"Assigned action: {info.Title}");
        ToolTipService.SetToolTip(SelectorButton, $"Change assigned action (currently {info.Title})");

        if (animate && _isLoaded && _lastDisplayedAction != SelectedAction)
            PlaySelectionPulse();
        _lastDisplayedAction = SelectedAction;
    }

    private void PlaySelectionPulse()
    {
        _pulseStoryboard?.Stop();
        _pulseStoryboard = null;
        if (!MotionHelper.AnimationsEnabled)
        {
            AccentMark.Opacity = 1;
            AccentScale.ScaleY = 1;
            return;
        }

        var duration = new Duration(TimeSpan.FromMilliseconds(180));
        var fade = new DoubleAnimation
        {
            From = 0.3,
            To = 1,
            Duration = duration,
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
            EnableDependentAnimation = true
        };
        Storyboard.SetTarget(fade, AccentMark);
        Storyboard.SetTargetProperty(fade, "Opacity");

        var scale = new DoubleAnimation
        {
            From = 0.5,
            To = 1,
            Duration = duration,
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
            EnableDependentAnimation = true
        };
        Storyboard.SetTarget(scale, AccentScale);
        Storyboard.SetTargetProperty(scale, "ScaleY");

        var storyboard = new Storyboard();
        storyboard.Children.Add(fade);
        storyboard.Children.Add(scale);
        _pulseStoryboard = storyboard;
        storyboard.Begin();
    }

    private void ActionsFlyout_Opening(object sender, object e)
    {
        if (ActionsFlyout.Content is FrameworkElement content)
            content.RequestedTheme = ActualTheme;

        _optionTemplate ??= Resources["ActionOptionTemplate"] as DataTemplate;
        _chipStyle ??= Application.Current.Resources["ActionChipStyle"] as Style;

        var current = ActionCatalog.Get(SelectedAction);
        var index = _categories.IndexOf(current.Category);
        if (index < 0) index = 0;

        CategoryTabs.ItemsSource = _categories;
        if (CategoryTabs.SelectedIndex != index)
            CategoryTabs.SelectedIndex = index;
        else
            RebuildOptions(index);
    }

    private void ActionsFlyout_Opened(object sender, object e)
    {
        // Start keyboard navigation on the current option so arrows move through
        // actions, Enter/Space assigns and closes, and Esc light-dismisses.
        var target = OptionsHost.Children.OfType<RadioButton>().FirstOrDefault(option => option.IsChecked == true)
                     ?? OptionsHost.Children.OfType<RadioButton>().FirstOrDefault();
        target?.Focus(FocusState.Programmatic);
    }

    private void ActionsFlyout_Closed(object sender, object e)
    {
        // Release generated option buttons once the flyout is dismissed.
        OptionsHost.Children.Clear();
        OptionsHost.RowDefinitions.Clear();
    }

    private void CategoryTabs_SelectionChanged(object? sender, EventArgs e)
    {
        var index = CategoryTabs.SelectedIndex;
        if (index >= 0 && index < _categories.Count)
            RebuildOptions(index);
    }

    private void RebuildOptions(int categoryIndex)
    {
        if (_optionTemplate is null || _chipStyle is null)
            return;

        _buildingOptions = true;
        try
        {
            OptionsHost.Children.Clear();
            OptionsHost.RowDefinitions.Clear();
            OptionsHost.ColumnDefinitions.Clear();
            OptionsHost.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            OptionsHost.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var category = _categories[categoryIndex];
            var items = _actions.Where(action => action.Category == category).ToList();
            var rowCount = (items.Count + 1) / 2;
            for (var row = 0; row < rowCount; row++)
                OptionsHost.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            for (var index = 0; index < items.Count; index++)
            {
                var info = items[index];
                var radio = new RadioButton
                {
                    Content = info,
                    ContentTemplate = _optionTemplate,
                    Style = _chipStyle,
                    GroupName = _optionGroupName + "_" + categoryIndex,
                    Tag = info,
                    IsChecked = info.Action == SelectedAction,
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    VerticalAlignment = VerticalAlignment.Stretch,
                    MinWidth = 0
                };
                AutomationProperties.SetName(radio, info.Title);
                AutomationProperties.SetHelpText(radio, info.Description);
                ToolTipService.SetToolTip(radio, info.Description);
                radio.Checked += Option_Checked;
                radio.Click += Option_Click;
                radio.KeyDown += Option_KeyDown;

                Grid.SetRow(radio, index / 2);
                Grid.SetColumn(radio, index % 2);
                OptionsHost.Children.Add(radio);
            }
        }
        finally
        {
            _buildingOptions = false;
        }
    }

    private void Option_Checked(object sender, RoutedEventArgs e)
    {
        if (_buildingOptions || sender is not RadioButton { Tag: ActionInfo info })
            return;
        if (SelectedAction != info.Action)
            SetValue(SelectedActionProperty, info.Action);
    }

    private void Option_Click(object sender, RoutedEventArgs e)
    {
        if (sender is RadioButton { Tag: ActionInfo info } && SelectedAction != info.Action)
            SetValue(SelectedActionProperty, info.Action);
        ActionsFlyout.Hide();
    }

    private void Option_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (sender is not RadioButton { Tag: ActionInfo info })
            return;

        if (e.Key is VirtualKey.Enter or VirtualKey.Space)
        {
            if (SelectedAction != info.Action)
                SetValue(SelectedActionProperty, info.Action);
            ActionsFlyout.Hide();
            e.Handled = true;
        }
        else if (e.Key == VirtualKey.Escape)
        {
            ActionsFlyout.Hide();
            e.Handled = true;
        }
    }
}
