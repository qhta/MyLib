using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;

namespace Qhta.WPF.PropertyGrid;

/// <summary>Computes a text editor width from a number of characters, the editor's font, padding and border.</summary>
public sealed class TextEditorWidthConverter : IMultiValueConverter
{
  /// <inheritdoc />
  public object Convert(object[] values, Type targetType, object? parameter, CultureInfo culture)
  {
    if (values.Length < 2 || values[0] is not int chars || chars <= 0 || values[1] is not FrameworkElement element)
      return DependencyProperty.UnsetValue;

    var (padding, border, fontFamily, fontStyle, fontWeight, fontStretch, fontSize) = element switch
    {
      Control control => (control.Padding, control.BorderThickness, control.FontFamily, control.FontStyle,
        control.FontWeight, control.FontStretch, control.FontSize),
      TextBlock block => (block.Padding, new Thickness(), block.FontFamily, block.FontStyle, block.FontWeight,
        block.FontStretch, block.FontSize),
      _ => throw new ArgumentException($"Unsupported field: {element.GetType()}.")
    };
    var typeface = new Typeface(fontFamily, fontStyle, fontWeight, fontStretch);
    var pixelsPerDip = VisualTreeHelper.GetDpi(element).PixelsPerDip;
    var textCulture = element.Language.GetSpecificCulture();
    var charWidth = new FormattedText("0", textCulture, element.FlowDirection, typeface, fontSize,

      Brushes.Black, pixelsPerDip).WidthIncludingTrailingWhitespace;
    return Math.Ceiling(charWidth * chars + padding.Left + padding.Right + border.Left + border.Right + 2);
  }

  /// <inheritdoc />
  public object[] ConvertBack(object value, Type[] targetTypes, object? parameter, CultureInfo culture) =>
    throw new NotSupportedException();
}
