using System;
using System.Globalization;
using System.Windows.Data;

namespace Qhta.WPF.PropertyGrid;

/// <summary>Keeps the selected unit synchronized with the available choices without clearing the model.</summary>
public sealed class UnitSelectionConverter : IMultiValueConverter
{
  /// <inheritdoc />
  public object? Convert(object[] values, Type targetType, object? parameter, CultureInfo culture) => values[0];

  /// <inheritdoc />
  public object[] ConvertBack(object? value, Type[] targetTypes, object? parameter, CultureInfo culture) =>
    [value ?? Binding.DoNothing, Binding.DoNothing];
}
