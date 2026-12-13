using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace WinHello.App.Converters;

/// <summary>Maps a log level name to a console colour.</summary>
public sealed class LogLevelToBrushConverter : IValueConverter
{
    private static readonly Brush Error = new SolidColorBrush(Color.FromRgb(0xF0, 0x61, 0x6D));
    private static readonly Brush Warning = new SolidColorBrush(Color.FromRgb(0xF0, 0xB4, 0x29));
    private static readonly Brush Debug = new SolidColorBrush(Color.FromRgb(0x6B, 0x77, 0x86));
    private static readonly Brush Info = new SolidColorBrush(Color.FromRgb(0xB8, 0xC4, 0xD2));

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value?.ToString() switch
        {
            "Error" => Error,
            "Warning" => Warning,
            "Debug" => Debug,
            _ => Info,
        };

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>Inverts a boolean, used to disable controls while a page is busy.</summary>
public sealed class InverseBooleanConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is bool flag && !flag;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is bool flag && !flag;
}
