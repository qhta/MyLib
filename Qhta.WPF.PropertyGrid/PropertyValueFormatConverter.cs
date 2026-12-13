using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace Qhta.WPF.PropertyGrid
{
  /// <summary>Formats a property value using its format string and binding culture.</summary>
  public sealed class PropertyValueFormatConverter : IMultiValueConverter
  {
    /// <inheritdoc />
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
      if (values.Length < 2 || values[0] == DependencyProperty.UnsetValue || values[1] == DependencyProperty.UnsetValue)
        return DependencyProperty.UnsetValue;

      var value = values[0];
      var format = values[1] as string;
      return value is IFormattable formattable
        ? formattable.ToString(format, culture) ?? string.Empty
        : System.Convert.ToString(value, culture) ?? string.Empty;
    }

    /// <inheritdoc />
    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) =>
      new[] { value, Binding.DoNothing };
  }
}
