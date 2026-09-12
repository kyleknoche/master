using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

namespace MouthbreatherStudio.Wpf.Workspaces.Catalog;

/// <summary>Converts a tree depth into a left indentation margin.</summary>
public sealed class DepthMarginConverter : IValueConverter
{
    /// <summary>Converts an integer depth to a WPF margin.</summary>
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var depth = value is int number ? number : 0;
        return new Thickness(depth * 18, 0, 0, 0);
    }

    /// <summary>Reverse conversion is unsupported.</summary>
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Binding.DoNothing;
}

/// <summary>Converts a color string into a WPF brush.</summary>
public sealed class ColorStringBrushConverter : IValueConverter
{
    /// <summary>Converts a color string, falling back to a white brush.</summary>
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var color = value as string;
        if (string.IsNullOrWhiteSpace(color))
        {
            return Brushes.White;
        }

        return (Brush)new BrushConverter().ConvertFromString(color)!;
    }

    /// <summary>Reverse conversion is unsupported.</summary>
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Binding.DoNothing;
}

/// <summary>Shows a panel when its tab value matches the converter parameter.</summary>
public sealed class BottomTabVisibilityConverter : IValueConverter
{
    /// <summary>Converts tab equality into visible or collapsed state.</summary>
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value?.ToString() == parameter?.ToString() ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>Reverse conversion is unsupported.</summary>
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Binding.DoNothing;
}

/// <summary>Converts a boolean expansion state into the lower-panel height.</summary>
public sealed class BoolToPanelHeightConverter : IValueConverter
{
    /// <summary>Returns expanded or collapsed panel height.</summary>
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is true ? new GridLength(178) : new GridLength(28);
    }

    /// <summary>Reverse conversion is unsupported.</summary>
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Binding.DoNothing;
}
