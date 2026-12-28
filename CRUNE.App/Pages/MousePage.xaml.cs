using CRUNE.App.Services;
using CRUNE.App.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Navigation;

namespace CRUNE.App.Pages;

public sealed partial class MousePage : Page
{
    private Storyboard? _advancedStoryboard;

    public MousePage() => InitializeComponent();

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        DataContext = (MainViewModel)e.Parameter;
        base.OnNavigatedTo(e);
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
