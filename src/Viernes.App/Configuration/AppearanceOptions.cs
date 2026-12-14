using Viernes.App.Presentation;

namespace Viernes.App.Configuration;

/// <summary>
/// Look of the interface, bound from the "Appearance" section. Theme and font are saved when the user switches them.
/// </summary>
public sealed class AppearanceOptions
{
    public const string SectionName = "Appearance";

    public const string ThemeKey = nameof(Theme);

    public const string FontKey = nameof(Font);

    public AppTheme Theme { get; set; } = AppTheme.Dark;

    public AppFont Font { get; set; } = AppFont.Terminal;

    public IReadOnlyList<string> Validate()
    {
        var errors = new List<string>();

        if (!Enum.IsDefined(Theme))
        {
            errors.Add($"{ThemeKey} must be {AppTheme.Dark} or {AppTheme.Light}.");
        }

        if (!Enum.IsDefined(Font))
        {
            errors.Add($"{FontKey} must be {AppFont.Terminal} or {AppFont.System}.");
        }

        return errors;
    }
}
