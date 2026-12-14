using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Viernes.App.Presentation;

namespace Viernes.App.ViewModels;

/// <summary>
/// Theme and font of the interface. Each change applies at once and is saved; the top bar button and the
/// "Apariencia" section share this state.
/// </summary>
public sealed partial class AppearanceViewModel : ObservableObject
{
    private readonly ThemeManager themes;
    private bool isLightTheme;
    private bool isSystemFont;

    public AppearanceViewModel(ThemeManager themes)
    {
        ArgumentNullException.ThrowIfNull(themes);
        this.themes = themes;
        isLightTheme = themes.Current == AppTheme.Light;
        isSystemFont = themes.CurrentFont == AppFont.System;
    }

    /// <summary>True while the light theme is in use.</summary>
    public bool IsLightTheme
    {
        get => isLightTheme;
        set
        {
            if (SetProperty(ref isLightTheme, value))
            {
                OnPropertyChanged(nameof(IsDarkTheme));
                _ = themes.SwitchToAsync(value ? AppTheme.Light : AppTheme.Dark);
            }
        }
    }

    /// <summary>Inverse of <see cref="IsLightTheme"/>, for the "Oscuro" radio button.</summary>
    public bool IsDarkTheme
    {
        get => !IsLightTheme;
        set => IsLightTheme = !value;
    }

    /// <summary>True while the Windows font is in use instead of the terminal font.</summary>
    public bool IsSystemFont
    {
        get => isSystemFont;
        set
        {
            if (SetProperty(ref isSystemFont, value))
            {
                OnPropertyChanged(nameof(IsTerminalFont));
                _ = themes.SwitchFontAsync(value ? AppFont.System : AppFont.Terminal);
            }
        }
    }

    /// <summary>Inverse of <see cref="IsSystemFont"/>, for the "Terminal" radio button.</summary>
    public bool IsTerminalFont
    {
        get => !IsSystemFont;
        set => IsSystemFont = !value;
    }

    [RelayCommand]
    private void ToggleTheme() => IsLightTheme = !IsLightTheme;
}
