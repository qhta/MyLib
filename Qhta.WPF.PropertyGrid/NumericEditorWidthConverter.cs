using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;

namespace Qhta.WPF.PropertyGrid;

/// <summary>Measures a numeric field for its type's range and current displayed text.</summary>
public sealed class NumericEditorWidthConverter : IMultiValueConverter
{
  /// <inheritdoc />
  public object Convert(object[] values, Type targetType, object? parameter, CultureInfo culture)
  {
    if (values.Length < 3 || values[0] is not Type type || values[1] is not FrameworkElement element)
      return DependencyProperty.UnsetValue;

    // An explicit DisplayLength is applied as MinWidth, so the field is auto-sized and can grow with its content.
    if (values[^1] is int chars && chars > 0)
      return DependencyProperty.UnsetValue;

    var (digits, signed, fractional, exponent) = Type.GetTypeCode(Nullable.GetUnderlyingType(type) ?? type) switch
    {
      TypeCode.SByte => (3, true, false, false),
      TypeCode.Byte => (3, false, false, false),
      TypeCode.Int16 => (5, true, false, false),
      TypeCode.UInt16 => (5, false, false, false),
      TypeCode.Int32 => (10, true, false, false),
      TypeCode.UInt32 => (10, false, false, false),
      TypeCode.Int64 => (19, true, false, false),
      TypeCode.UInt64 => (20, false, false, false),
      TypeCode.Single => (9, true, true, true),
      TypeCode.Double => (17, true, true, true),
      TypeCode.Decimal => (29, true, true, false),
      _ => (0, false, false, false)
    };
    if (digits == 0)
      return DependencyProperty.UnsetValue;

    var (fontFamily, fontStyle, fontWeight, fontStretch, fontSize, padding, border, text) = element switch
    {
      TextBox editor => (editor.FontFamily, editor.FontStyle, editor.FontWeight, editor.FontStretch,
        editor.FontSize, editor.Padding, editor.BorderThickness, editor.Text),
      TextBlock display => (display.FontFamily, display.FontStyle, display.FontWeight, display.FontStretch,
        display.FontSize, display.Padding, new Thickness(), display.Text),
      _ => throw new ArgumentException($"Unsupported numeric field: {element.GetType()}.")
    };
    var typeface = new Typeface(fontFamily, fontStyle, fontWeight, fontStretch);
    var pixelsPerDip = VisualTreeHelper.GetDpi(element).PixelsPerDip;
    var textCulture = element.Language.GetSpecificCulture();
    double Measure(string value) => new FormattedText(value, textCulture, element.FlowDirection, typeface,
      fontSize, Brushes.Black, pixelsPerDip).WidthIncludingTrailingWhitespace;

    var widestDigit = '0';
    var widestWidth = 0d;
    foreach (var character in "0123456789ABCDEFabcdef")
    {
      var width = Measure(character.ToString());
      if (width > widestWidth)
      {
        widestDigit = character;
        widestWidth = width;
      }
    }

    var sample = (signed ? textCulture.NumberFormat.NegativeSign : string.Empty) + new string(widestDigit, digits);
    if (fractional)
      sample += textCulture.NumberFormat.NumberDecimalSeparator;
    if (exponent)
      sample += "E" + textCulture.NumberFormat.NegativeSign + new string(widestDigit, 3);
    var textWidth = Math.Max(Measure(sample), Measure(text ?? string.Empty));
    return Math.Ceiling(textWidth + padding.Left + padding.Right + border.Left + border.Right + 8);
  }

  /// <inheritdoc />
  public object[] ConvertBack(object value, Type[] targetTypes, object? parameter, CultureInfo culture) =>
    throw new NotSupportedException();
}
