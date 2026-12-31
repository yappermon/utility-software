using CRUNE.App.Services;
using CRUNE.App.ViewModels;
using CRUNE.Core.Configuration;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Navigation;

namespace CRUNE.App.Pages;

public sealed partial class MousePage : Page
{
    private const double AngleStep = 30;
    private const double CountsStep = 25;
    private Storyboard? _advancedStoryboard;
    private MouseBindingViewModel? _selectedBinding;
    private bool _syncingFlickSlider;

    public MousePage()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            UpdateResponsiveLayout(MouseRoot.ActualWidth);
            PlayPageEntrance();
        };
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        DataContext = (MainViewModel)e.Parameter;
        base.OnNavigatedTo(e);
    }

    private void MouseRoot_SizeChanged(object sender, SizeChangedEventArgs e) =>
        UpdateResponsiveLayout(e.NewSize.Width);

    private void PlayPageEntrance()
    {
        if (!MotionHelper.AnimationsEnabled)
        {
            MouseContent.Opacity = 1;
            MouseContentTransform.Y = 0;
            return;
        }

        MouseContent.Opacity = 0;
        MouseContentTransform.Y = 10;
        LiquidMotion.AnimateOpacity(MouseContent, 1, 200);
        LiquidMotion.AnimateTranslateY(MouseContentTransform, 0, 200);
    }

    private void UpdateResponsiveLayout(double width)
    {
        var stacked = width < 640;
        if (stacked)
        {
            Grid.SetRow(ButtonListHost, 0);
            Grid.SetColumn(ButtonListHost, 0);
            Grid.SetColumnSpan(ButtonListHost, 2);
            Grid.SetRow(ActionPickerHost, 1);
            Grid.SetColumn(ActionPickerHost, 0);
            Grid.SetColumnSpan(ActionPickerHost, 2);
        }
        else
        {
            Grid.SetRow(ButtonListHost, 0);
            Grid.SetColumn(ButtonListHost, 0);
            Grid.SetColumnSpan(ButtonListHost, 1);
            Grid.SetRow(ActionPickerHost, 0);
            Grid.SetColumn(ActionPickerHost, 1);
            Grid.SetColumnSpan(ActionPickerHost, 1);
        }

        var timingStacked = width < 560;
        if (timingStacked)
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

    private void MouseRowChoice_Loaded(object sender, RoutedEventArgs e)
    {
        if (_selectedBinding is null && sender is RadioButton { DataContext: MouseBindingViewModel binding } radio)
            radio.IsChecked = true;
    }

    private void MouseRowChoice_Checked(object sender, RoutedEventArgs e)
    {
        if (sender is RadioButton { IsChecked: true, DataContext: MouseBindingViewModel binding } &&
            !ReferenceEquals(_selectedBinding, binding))
        {
            _selectedBinding = binding;
            MouseActionPicker.SelectedBinding = binding;
        }
    }

    private void MouseRow_PointerEntered(object sender, PointerRoutedEventArgs e) =>
        SetRowHover(sender as FrameworkElement, hovered: true);

    private void MouseRow_PointerExited(object sender, PointerRoutedEventArgs e) =>
        SetRowHover(sender as FrameworkElement, hovered: false);

    private static void SetRowHover(FrameworkElement? surface, bool hovered)
    {
        if (surface is null)
            return;

        if (surface.RenderTransform is ScaleTransform transform)
            LiquidMotion.AnimateScale(transform, hovered ? 1.012 : 1.0, hovered ? 180 : 150);
        if (LiquidMotion.FindDescendant<Border>(surface, "MouseRowHoverOverlay") is { } overlay)
            LiquidMotion.AnimateOpacity(overlay, hovered ? 1 : 0, hovered ? 180 : 150);
    }

    private void AdvancedToggle_PointerEntered(object sender, PointerRoutedEventArgs e)
    {
        LiquidMotion.AnimateScale(AdvancedToggleScale, 1.006, 180);
        if (LiquidMotion.FindDescendant<Border>(AdvancedToggle, "HoverOverlay") is { } overlay)
            LiquidMotion.AnimateOpacity(overlay, 1, 180);
    }

    private void AdvancedToggle_PointerExited(object sender, PointerRoutedEventArgs e)
    {
        LiquidMotion.AnimateScale(AdvancedToggleScale, 1.0, 150);
        if (LiquidMotion.FindDescendant<Border>(AdvancedToggle, "HoverOverlay") is { } overlay)
            LiquidMotion.AnimateOpacity(overlay, 0, 150);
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
