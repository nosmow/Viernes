using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace Viernes.App.Views;

/// <summary>
/// Settings shown over the main window instead of in a side column: status, settings, voice, actions and about.
/// Expects the <see cref="ViewModels.MainViewModel"/> as data context. Keyboard focus moves into it on open
/// and Tab stays inside it; <see cref="Closed"/> lets the window take the focus back.
/// </summary>
public partial class SettingsOverlay
{
    /// <summary>Below this width the section list moves on top and the margins shrink.</summary>
    private const double CompactWidth = 760;

    private static readonly DependencyPropertyKey IsCompactKey = DependencyProperty.RegisterReadOnly(
        nameof(IsCompact), typeof(bool), typeof(SettingsOverlay), new PropertyMetadata(false));

    public static readonly DependencyProperty IsCompactProperty = IsCompactKey.DependencyProperty;

    public SettingsOverlay()
    {
        InitializeComponent();
        SizeChanged += (_, e) => SetValue(IsCompactKey, e.NewSize.Width < CompactWidth);
        Root.IsVisibleChanged += (_, e) =>
        {
            if (e.NewValue is true)
            {
                // Once the card is laid out, so the selected section can take the focus.
                Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
                    Keyboard.Focus(Sections.SelectedItem as TabItem ?? (IInputElement)CloseButton));
            }
            else
            {
                Closed?.Invoke(this, EventArgs.Empty);
            }
        };
    }

    /// <summary>True when the window is too narrow for the side section list.</summary>
    public bool IsCompact => (bool)GetValue(IsCompactProperty);

    /// <summary>Raised when the overlay hides.</summary>
    public event EventHandler? Closed;
}
