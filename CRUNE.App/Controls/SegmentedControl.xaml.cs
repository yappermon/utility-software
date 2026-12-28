using System.Collections;
using System.Reflection;
using CRUNE.App.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;

namespace CRUNE.App.Controls;

/// <summary>
/// Reusable glass segmented picker with a single animated selection pill.
/// Segments behave as radio buttons, so arrow keys move between options and
/// Space/Enter selects. Used for Appearance and the binding-selector categories.
/// </summary>
public sealed partial class SegmentedControl : UserControl
{
    public static readonly DependencyProperty ItemsSourceProperty = DependencyProperty.Register(
        nameof(ItemsSource), typeof(object), typeof(SegmentedControl), new PropertyMetadata(null, OnItemsSourceChanged));

    public static readonly DependencyProperty DisplayMemberPathProperty = DependencyProperty.Register(
        nameof(DisplayMemberPath), typeof(string), typeof(SegmentedControl), new PropertyMetadata("", OnDisplayMemberPathChanged));

    public static readonly DependencyProperty SelectedIndexProperty = DependencyProperty.Register(
        nameof(SelectedIndex), typeof(int), typeof(SegmentedControl), new PropertyMetadata(0, OnSelectedIndexChanged));

    private readonly string _groupName = "Segment_" + Guid.NewGuid().ToString("N");
    private bool _building;
    private bool _updatingChecks;
    private bool _loaded;
    private Storyboard? _indicatorStoryboard;

    public SegmentedControl()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            _loaded = true;
            UpdateIndicator(animate: false);
        };
        Unloaded += (_, _) => _loaded = false;
    }

    public event EventHandler? SelectionChanged;

    public object? ItemsSource
    {
        get => GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    public string DisplayMemberPath
    {
        get => (string)GetValue(DisplayMemberPathProperty);
        set => SetValue(DisplayMemberPathProperty, value);
    }

    public int SelectedIndex
    {
        get => (int)GetValue(SelectedIndexProperty);
        set => SetValue(SelectedIndexProperty, value);
    }

    private static void OnItemsSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((SegmentedControl)d).BuildItems();

    private static void OnDisplayMemberPathChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((SegmentedControl)d).BuildItems();

    private static void OnSelectedIndexChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((SegmentedControl)d).ApplySelectedIndex(animate: true, raiseEvent: true);

    private void BuildItems()
    {
        _building = true;
        try
        {
            ItemsHost.Children.Clear();
            ItemsHost.ColumnDefinitions.Clear();

            var labels = new List<string>();
            if (ItemsSource is IEnumerable enumerable)
            {
                foreach (var item in enumerable)
                    labels.Add(GetLabel(item));
            }

            var style = Application.Current.Resources["SegmentRadioButtonStyle"] as Style;
            for (var index = 0; index < labels.Count; index++)
            {
                ItemsHost.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                var radio = new RadioButton
                {
                    Content = labels[index],
                    Tag = index,
                    GroupName = _groupName,
                    Style = style,
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    VerticalAlignment = VerticalAlignment.Stretch,
                    MinWidth = 0,
                    IsChecked = index == SelectedIndex
                };
                AutomationProperties.SetName(radio, labels[index]);
                radio.Checked += Segment_Checked;
                Grid.SetColumn(radio, index);
                ItemsHost.Children.Add(radio);
            }
        }
        finally
        {
            _building = false;
        }

        ApplySelectedIndex(animate: false, raiseEvent: false);
    }

    private string GetLabel(object? item)
    {
        if (item is null) return "";
        if (!string.IsNullOrEmpty(DisplayMemberPath))
        {
            var property = item.GetType().GetProperty(DisplayMemberPath, BindingFlags.Public | BindingFlags.Instance);
            if (property is not null)
                return property.GetValue(item)?.ToString() ?? "";
        }
        return item.ToString() ?? "";
    }

    private void Segment_Checked(object sender, RoutedEventArgs e)
    {
        if (_building || _updatingChecks || sender is not RadioButton { Tag: int index } || index == SelectedIndex)
            return;

        SetValue(SelectedIndexProperty, index);
    }

    private void ApplySelectedIndex(bool animate, bool raiseEvent)
    {
        _updatingChecks = true;
        try
        {
            for (var index = 0; index < ItemsHost.Children.Count; index++)
            {
                if (ItemsHost.Children[index] is RadioButton radio)
                    radio.IsChecked = index == SelectedIndex;
            }
        }
        finally
        {
            _updatingChecks = false;
        }

        UpdateIndicator(animate);
        if (raiseEvent)
            SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    private void TrackHost_SizeChanged(object sender, SizeChangedEventArgs e) => UpdateIndicator(animate: false);

    private void UpdateIndicator(bool animate)
    {
        var count = ItemsHost.Children.Count;
        if (count == 0 || SelectedIndex < 0 || SelectedIndex >= count || TrackHost.ActualWidth <= 0)
        {
            _indicatorStoryboard?.Stop();
            _indicatorStoryboard = null;
            SelectedIndicator.Opacity = 0;
            return;
        }

        var segmentWidth = TrackHost.ActualWidth / count;
        SelectedIndicator.Width = segmentWidth;
        SelectedIndicator.Opacity = 1;
        var target = SelectedIndex * segmentWidth;

        _indicatorStoryboard?.Stop();
        _indicatorStoryboard = null;
        if (animate && _loaded && MotionHelper.AnimationsEnabled)
        {
            var animation = new DoubleAnimation
            {
                To = target,
                Duration = new Duration(TimeSpan.FromMilliseconds(180)),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
                EnableDependentAnimation = true
            };
            Storyboard.SetTarget(animation, IndicatorTransform);
            Storyboard.SetTargetProperty(animation, "X");
            var storyboard = new Storyboard();
            storyboard.Children.Add(animation);
            _indicatorStoryboard = storyboard;
            storyboard.Begin();
        }
        else
        {
            IndicatorTransform.X = target;
        }
    }
}
