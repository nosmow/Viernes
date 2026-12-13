using System.Windows;
using System.Windows.Controls;

namespace Viernes.App.Behaviors;

/// <summary>
/// Keeps a ScrollViewer pinned to the bottom while content grows, unless the user scrolled up to read.
/// </summary>
public static class AutoScroll
{
    public static readonly DependencyProperty IsEnabledProperty = DependencyProperty.RegisterAttached(
        "IsEnabled",
        typeof(bool),
        typeof(AutoScroll),
        new PropertyMetadata(false, OnIsEnabledChanged));

    public static bool GetIsEnabled(DependencyObject element) => (bool)element.GetValue(IsEnabledProperty);

    public static void SetIsEnabled(DependencyObject element, bool value) => element.SetValue(IsEnabledProperty, value);

    private static void OnIsEnabledChanged(DependencyObject element, DependencyPropertyChangedEventArgs args)
    {
        if (element is not ScrollViewer viewer)
        {
            return;
        }

        if ((bool)args.NewValue)
        {
            viewer.ScrollChanged += OnScrollChanged;
        }
        else
        {
            viewer.ScrollChanged -= OnScrollChanged;
        }
    }

    private static void OnScrollChanged(object sender, ScrollChangedEventArgs args)
    {
        var viewer = (ScrollViewer)sender;
        var grew = args.ExtentHeightChange > 0;
        var wasAtBottom = viewer.VerticalOffset + viewer.ViewportHeight >= viewer.ExtentHeight - args.ExtentHeightChange - 1;

        if (grew && wasAtBottom)
        {
            viewer.ScrollToEnd();
        }
    }
}
