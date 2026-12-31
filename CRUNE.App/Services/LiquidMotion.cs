using System.Runtime.CompilerServices;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;

namespace CRUNE.App.Services;

/// <summary>
/// Short, interruptible hover and page motion for the liquid-glass trial. Every animation
/// checks the Windows animation preference and applies its end state immediately when off.
/// </summary>
public static class LiquidMotion
{
    private static readonly ConditionalWeakTable<DependencyObject, Dictionary<string, Storyboard>> Storyboards = new();

    public static void AnimateScale(ScaleTransform transform, double target, double durationMs = 180)
    {
        if (!MotionHelper.AnimationsEnabled)
        {
            transform.ScaleX = target;
            transform.ScaleY = target;
            return;
        }

        Animate(transform, "ScaleX", target, durationMs);
        Animate(transform, "ScaleY", target, durationMs);
    }

    public static void AnimateOpacity(UIElement element, double target, double durationMs = 180)
    {
        if (!MotionHelper.AnimationsEnabled)
        {
            element.Opacity = target;
            return;
        }

        Animate(element, "Opacity", target, durationMs);
    }

    public static void AnimateTranslateY(TranslateTransform transform, double target, double durationMs = 180)
    {
        if (!MotionHelper.AnimationsEnabled)
        {
            transform.Y = target;
            return;
        }

        Animate(transform, "Y", target, durationMs);
    }

    public static T? FindDescendant<T>(DependencyObject root, string name) where T : FrameworkElement
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var index = 0; index < count; index++)
        {
            var child = VisualTreeHelper.GetChild(root, index);
            if (child is T match && match.Name == name)
                return match;
            if (FindDescendant<T>(child, name) is { } nested)
                return nested;
        }

        return null;
    }

    private static void Animate(DependencyObject target, string property, double to, double durationMs)
    {
        var current = ReadValue(target, property);
        var storyboards = Storyboards.GetOrCreateValue(target);
        if (storyboards.TryGetValue(property, out var previous))
        {
            previous.Stop();
            SetValue(target, property, current);
        }

        var animation = new DoubleAnimation
        {
            From = current,
            To = to,
            Duration = new Duration(TimeSpan.FromMilliseconds(durationMs)),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
            EnableDependentAnimation = true
        };
        Storyboard.SetTarget(animation, target);
        Storyboard.SetTargetProperty(animation, property);

        var storyboard = new Storyboard();
        storyboard.Children.Add(animation);
        storyboards[property] = storyboard;
        storyboard.Begin();
    }

    private static double ReadValue(DependencyObject target, string property) => (target, property) switch
    {
        (ScaleTransform transform, "ScaleX") => transform.ScaleX,
        (ScaleTransform transform, "ScaleY") => transform.ScaleY,
        (UIElement element, "Opacity") => element.Opacity,
        (TranslateTransform transform, "Y") => transform.Y,
        _ => 0
    };

    private static void SetValue(DependencyObject target, string property, double value)
    {
        switch (target, property)
        {
            case (ScaleTransform transform, "ScaleX"):
                transform.ScaleX = value;
                break;
            case (ScaleTransform transform, "ScaleY"):
                transform.ScaleY = value;
                break;
            case (UIElement element, "Opacity"):
                element.Opacity = value;
                break;
            case (TranslateTransform transform, "Y"):
                transform.Y = value;
                break;
        }
    }
}
