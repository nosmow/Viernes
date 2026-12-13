using System.Globalization;
using System.Windows;
using System.Windows.Data;
using Viernes.Application.Diagnostics;

namespace Viernes.App.Presentation;

/// <summary>
/// Colors a requirement check: green when passed, amber below the recommendation, red when failed.
/// </summary>
public sealed class CheckStatusToBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var key = value switch
        {
            CheckStatus.Passed => "SuccessBrush",
            CheckStatus.Warning => "WarningBrush",
            _ => "DangerBrush",
        };

        return System.Windows.Application.Current.FindResource(key);
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
