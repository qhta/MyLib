using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace Qhta.WPF.PropertyGrid
{
  /// <summary>Converts between row-details visibility and an expander's checked state.</summary>
  public sealed class DetailsVisibilityConverter : IValueConverter
  {
    /// <inheritdoc />
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
      value is Visibility visibility && visibility == Visibility.Visible;

    /// <inheritdoc />
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
      value is true ? Visibility.Visible : Visibility.Collapsed;
  }
}
