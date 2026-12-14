using System.Text.Json.Nodes;
using System.Windows;
using Microsoft.Extensions.Logging;
using Viernes.App.Configuration;
using Viernes.App.Interop;
using Viernes.Infrastructure.Configuration;

namespace Viernes.App.Presentation;

/// <summary>
/// Switches the theme (dark or light) and the font (terminal or system) while the app runs, by replacing dictionaries
/// in the application resources (every color, font and text size is a DynamicResource), and saves each choice.
/// </summary>
public sealed class ThemeManager
{
    // Positions in App.xaml's merged dictionaries.
    private const int FluentIndex = 0;
    private const int PaletteIndex = 1;
    private const int FontsIndex = 2;

    private readonly UserSettingsStore store;
    private readonly ILogger<ThemeManager> logger;

    public ThemeManager(AppearanceOptions options, UserSettingsStore store, ILogger<ThemeManager> logger)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(logger);
        this.store = store;
        this.logger = logger;
        Current = options.Theme;
        CurrentFont = options.Font;
    }

    /// <summary>Raised after a theme or font is applied, for what is drawn from code (such as the face) to be read again.</summary>
    public static event EventHandler? Changed;

    public AppTheme Current { get; private set; }

    public AppFont CurrentFont { get; private set; }

    /// <summary>Applies the saved choices; App.xaml starts dark with the terminal font, so only other choices change anything.</summary>
    public void ApplySaved()
    {
        if (Current != AppTheme.Dark)
        {
            ApplyTheme(Current);
        }

        if (CurrentFont != AppFont.Terminal)
        {
            ApplyFont(CurrentFont);
        }
    }

    /// <summary>Applies <paramref name="theme"/> and saves it. A failed save only means the next start uses the old theme.</summary>
    public async Task SwitchToAsync(AppTheme theme)
    {
        if (theme == Current)
        {
            return;
        }

        Current = theme;
        ApplyTheme(theme);
        await SaveAsync(AppearanceOptions.ThemeKey, theme.ToString());
    }

    /// <summary>Applies <paramref name="font"/> and saves it. A failed save only means the next start uses the old font.</summary>
    public async Task SwitchFontAsync(AppFont font)
    {
        if (font == CurrentFont)
        {
            return;
        }

        CurrentFont = font;
        ApplyFont(font);
        await SaveAsync(AppearanceOptions.FontKey, font.ToString());
    }

    private static void ApplyTheme(AppTheme theme)
    {
        var application = System.Windows.Application.Current;
        var dictionaries = application.Resources.MergedDictionaries;
        dictionaries[FluentIndex] = Load($"pack://application:,,,/PresentationFramework.Fluent;component/Themes/Fluent.{theme}.xaml");
        dictionaries[PaletteIndex] = Load($"pack://application:,,,/Viernes.App;component/Resources/Palette.{theme}.xaml");

        foreach (Window window in application.Windows)
        {
            ThemedTitleBar.Apply(window);
        }

        Changed?.Invoke(null, EventArgs.Empty);
    }

    private static void ApplyFont(AppFont font)
    {
        var dictionaries = System.Windows.Application.Current.Resources.MergedDictionaries;
        dictionaries[FontsIndex] = Load($"pack://application:,,,/Viernes.App;component/Resources/Fonts.{font}.xaml");
        Changed?.Invoke(null, EventArgs.Empty);
    }

    private static ResourceDictionary Load(string uri) => new() { Source = new Uri(uri, UriKind.Absolute) };

    private async Task SaveAsync(string key, string value)
    {
        try
        {
            var values = new Dictionary<string, JsonNode?> { [key] = value };
            await store.SaveSectionValuesAsync(AppearanceOptions.SectionName, values, CancellationToken.None);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(exception, "The appearance choice {Key}={Value} could not be saved", key, value);
        }
    }
}
