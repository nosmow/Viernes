namespace Viernes.Application.Automation;

/// <summary>
/// Windows applications allowed when settings.json lists none. File Explorer can be opened but never closed,
/// because its process also draws the taskbar and desktop.
/// </summary>
internal static class DefaultApplications
{
    public static readonly IReadOnlyList<AllowedApplicationOptions> All =
    [
        new() { Name = "Bloc de notas", Aliases = ["notepad", "bloc"], Target = "notepad.exe", ProcessNames = ["Notepad"] },
        new() { Name = "Calculadora", Aliases = ["calculator", "calc"], Target = "calc.exe", ProcessNames = ["CalculatorApp"] },
        new() { Name = "Paint", Aliases = ["mspaint"], Target = "mspaint.exe", ProcessNames = ["mspaint"] },
        new() { Name = "Explorador de archivos", Aliases = ["explorador", "explorer", "mis archivos", "archivos"], Target = "explorer.exe" },
        new() { Name = "Configuración", Aliases = ["configuración de windows", "ajustes", "settings"], Target = "ms-settings:", ProcessNames = ["SystemSettings"] },
    ];
}
