using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace Qhta.WPF.PropertyGrid
{
  public sealed class DetailsVisibilityConverter : IValueConverter
  {
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
      value is Visibility visibility && visibility == Visibility.Visible;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
      value is true ? Visibility.Visible : Visibility.Collapsed;
  }
}
