using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace Qhta.WPF.PropertyGrid;

/// <summary>Compares a property's current and default values for equality.</summary>
public sealed class DefaultValueEqualsConverter : IMultiValueConverter
{
  /// <inheritdoc />
  public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture) =>
    values.Length == 2 && values[0] != DependencyProperty.UnsetValue && values[1] != DependencyProperty.UnsetValue &&
    values[0] != Binding.DoNothing && values[1] != Binding.DoNothing && Equals(values[0], values[1]);

  /// <summary>Reverse conversion is not supported.</summary>
  /// <inheritdoc />
  /// <exception cref="NotSupportedException">Always thrown.</exception>
  public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) =>
    throw new NotSupportedException();
}
