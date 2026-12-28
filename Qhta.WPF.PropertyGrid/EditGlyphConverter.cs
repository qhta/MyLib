using System;
using System.Collections;
using System.Globalization;
using System.Windows.Data;

namespace Qhta.WPF.PropertyGrid;

/// <summary>Converts a property value to the glyph of the edit button: a black nib for a non-empty value and a white nib for an empty one.</summary>
public sealed class EditGlyphConverter : IValueConverter
{
  /// <summary>The glyph of a black nib, shown when the value is not empty.</summary>
  public const string BlackNib = "\u2712";

  /// <summary>The glyph of a white nib, shown when the value is empty.</summary>
  public const string WhiteNib = "\u2711";

  /// <summary>Gets whether a value is null, an empty string, or an empty collection.</summary>
  public static bool IsEmpty(object? value) => value switch
  {
    null => true,
    string text => text.Length == 0,
    ICollection collection => collection.Count == 0,
    IEnumerable sequence => IsEmptySequence(sequence),
    _ => false
  };

  private static bool IsEmptySequence(IEnumerable sequence)
  {
    var enumerator = sequence.GetEnumerator();
    try
    {
      return !enumerator.MoveNext();
    }
    finally
    {
      (enumerator as IDisposable)?.Dispose();
    }
  }

  /// <inheritdoc />
  public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
    IsEmpty(value) ? WhiteNib : BlackNib;

  /// <summary>Reverse conversion is not supported.</summary>
  /// <inheritdoc />
  /// <exception cref="NotSupportedException">Always thrown.</exception>
  public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
    throw new NotSupportedException();
}
