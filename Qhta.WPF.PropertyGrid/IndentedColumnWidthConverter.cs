using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace Qhta.WPF.PropertyGrid
{
  internal sealed class IndentedColumnWidthConverter : IValueConverter
  {
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
      value is DataGridLength width && parameter is double indent
        ? new DataGridLength(Math.Max(0, width.DisplayValue - indent))
        : DependencyProperty.UnsetValue;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
      Binding.DoNothing;
  }
}
