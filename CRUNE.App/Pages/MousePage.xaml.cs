using CRUNE.App.Services;
using CRUNE.App.ViewModels;
using CRUNE.Core.Configuration;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Navigation;

namespace CRUNE.App.Pages;

public sealed partial class MousePage : Page
{
    private const double AngleStep = 30;
    private const double CountsStep = 25;
    private Storyboard? _advancedStoryboard;
    private bool _syncingFlickSlider;

    public MousePage()
    {
        InitializeComponent();
        Loaded += (_, _) => UpdateResponsiveLayout(MouseRoot.ActualWidth);
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        DataContext = (MainViewModel)e.Parameter;
        base.OnNavigatedTo(e);
    }

    private void MouseRoot_SizeChanged(object sender, SizeChangedEventArgs e) =>
        UpdateResponsiveLayout(e.NewSize.Width);

    private void UpdateResponsiveLayout(double width)
    {
        var stacked = width < 560;
        if (stacked)
        {
            Grid.SetColumn(ClickDelayCard, 0);
            Grid.SetColumnSpan(ClickDelayCard, 2);
            Grid.SetRow(ClickDelayCard, 0);
            Grid.SetColumn(FireDelayCard, 0);
            Grid.SetColumnSpan(FireDelayCard, 2);
            Grid.SetRow(FireDelayCard, 1);
        }
        else
        {
            Grid.SetColumn(ClickDelayCard, 0);
            Grid.SetColumnSpan(ClickDelayCard, 1);
            Grid.SetRow(ClickDelayCard, 0);
            Grid.SetColumn(FireDelayCard, 1);
            Grid.SetColumnSpan(FireDelayCard, 1);
            Grid.SetRow(FireDelayCard, 0);
        }
    }

    private void MouseRowGrid_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (sender is not Grid grid)
            return;
        var compact = e.NewSize.Width < 500;
        var namePanel = grid.Children.OfType<FrameworkElement>().FirstOrDefault(child => child.Name == "MouseNamePanel");
        var selector = grid.Children.OfType<FrameworkElement>().FirstOrDefault(child => child.Name == "MouseRowSelector");
        if (namePanel is null || selector is null)
            return;

        grid.RowSpacing = compact ? 10 : 0;
        Grid.SetRow(namePanel, 0);
        Grid.SetColumn(namePanel, 1);
        Grid.SetColumnSpan(namePanel, compact ? 2 : 1);
        Grid.SetRow(selector, compact ? 1 : 0);
        Grid.SetColumn(selector, compact ? 0 : 2);
        Grid.SetColumnSpan(selector, compact ? 3 : 1);
    }

    private void FlickAngleSlider_ValueChanged(object sender, RangeBaseValueChangedEventArgs e) =>
        SnapFlickSlider(sender as Slider, BindConfig.NormalizeAngle((int)Math.Round(e.NewValue / AngleStep) * (int)AngleStep));

    private void FlickCountsSlider_ValueChanged(object sender, RangeBaseValueChangedEventArgs e)
    {
        var normalized = Math.Clamp((int)Math.Round(e.NewValue / CountsStep) * (int)CountsStep, 1, 10000);
        SnapFlickSlider(sender as Slider, normalized);
    }

    private void SnapFlickSlider(Slider? slider, double normalized)
    {
        if (slider is null || _syncingFlickSlider || Math.Abs(slider.Value - normalized) < 0.001)
            return;

        _syncingFlickSlider = true;
        try
        {
            slider.Value = normalized;
        }
        finally
        {
            _syncingFlickSlider = false;
        }
    }

    private void AdvancedToggle_Click(object sender, RoutedEventArgs e)
    {
        _advancedStoryboard?.Stop();
        _advancedStoryboard = null;

        var expanded = AdvancedToggle.IsChecked == true;
        AdvancedChevron.Glyph = expanded ? "\uE70E" : "\uE70D";
        if (!expanded)
        {
            AdvancedPanel.Visibility = Visibility.Collapsed;
            AdvancedPanel.Opacity = 1;
            AdvancedPanel.RenderTransform = null;
            return;
        }

        AdvancedPanel.Visibility = Visibility.Visible;
        AdvancedPanel.Opacity = 1;
        AdvancedPanel.RenderTransform = null;
        if (!MotionHelper.AnimationsEnabled)
            return;

        var translate = new TranslateTransform { Y = -6 };
        AdvancedPanel.RenderTransform = translate;
        AdvancedPanel.Opacity = 0;

        var duration = new Duration(TimeSpan.FromMilliseconds(180));
        var easing = new CubicEase { EasingMode = EasingMode.EaseOut };
        var fade = new DoubleAnimation
        {
            To = 1,
            Duration = duration,
            EasingFunction = easing,
            EnableDependentAnimation = true
        };
        Storyboard.SetTarget(fade, AdvancedPanel);
        Storyboard.SetTargetProperty(fade, "Opacity");

        var slide = new DoubleAnimation
        {
            To = 0,
            Duration = duration,
            EasingFunction = easing,
            EnableDependentAnimation = true
        };
        Storyboard.SetTarget(slide, translate);
        Storyboard.SetTargetProperty(slide, "Y");

        var storyboard = new Storyboard();
        storyboard.Children.Add(fade);
        storyboard.Children.Add(slide);
        _advancedStoryboard = storyboard;
        storyboard.Begin();
    }
}
