using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;

namespace Qhta.WPF.PropertyGrid;

/// <summary>Provides an observable, editable implementation of a property view model.</summary>
public class PropertyViewModel : IPropertyViewModel, INotifyPropertyChanged
{
  /// <inheritdoc />
  public virtual required Type ValueType { get; set; }

  /// <inheritdoc />
  public virtual required string Name { get; set; }

  /// <summary>Gets or sets the displayed name; defaults to <see cref="Name"/> until set.</summary>
  public virtual string DisplayName
  {
    get => displayName ?? Name;
    set
    {
      if (displayName != value)
      {
        displayName = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(DisplayName)));
      }
    }
  }
  private string? displayName;

  /// <inheritdoc />
  public virtual string? Tooltip
  {
    get => tooltip;
    set
    {
      if (tooltip != value)
      {
        tooltip = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Tooltip)));
      }
    }
  }
  private string? tooltip;

  /// <inheritdoc />
  public virtual string Category
  {
    get => category;
    set
    {
      if (category != value)
      {
        category = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Category)));
      }
    }
  }
  private string category = string.Empty;

  /// <inheritdoc />
  public virtual bool HasDefaultValue
  {
    get => hasDefaultValue;
    set
    {
      if (hasDefaultValue != value)
      {
        hasDefaultValue = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(HasDefaultValue)));
      }
    }
  }
  private bool hasDefaultValue;

  /// <inheritdoc />
  public virtual object? DefaultValue
  {
    get => defaultValue;
    set
    {
      if (!Equals(defaultValue, value))
      {
        defaultValue = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(DefaultValue)));
      }
    }
  }
  private object? defaultValue;

  /// <inheritdoc />
  public virtual string? Format
  {
    get => format;
    set
    {
      if (format != value)
      {
        format = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Format)));
      }
    }
  }
  private string? format;

  /// <inheritdoc />
  public virtual bool IsLongText
  {
    get => isLongText;
    set
    {
      if (isLongText != value)
      {
        isLongText = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsLongText)));
      }
    }
  }
  private bool isLongText;

  /// <inheritdoc />
  public virtual int DisplayLength
  {
    get => displayLength;
    set
    {
      if (displayLength != value)
      {
        displayLength = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(DisplayLength)));
      }
    }
  }
  private int displayLength;

  /// <inheritdoc />
  public virtual PropertyAction Action
  {
    get => action;
    set
    {
      if (action != value)
      {
        action = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Action)));
      }
    }
  }
  private PropertyAction action;

  /// <inheritdoc />
  public virtual bool IsNullable => false;

  /// <inheritdoc />
  public virtual bool Readonly { get; protected set; }

  /// <summary>Gets whether <see cref="Enums"/> contains any options.</summary>
  public virtual bool IsEnum => Enums != null && Enums.Length > 0;

  /// <inheritdoc />
  public virtual string[]? Enums { get; protected set; }

  /// <inheritdoc />
  public virtual bool IsEditableSelection => false;

  /// <inheritdoc />
  public virtual IReadOnlyDictionary<string, string>? SelectionDisplayNames => null;

  /// <summary>Gets the character that stands for an underscore in selection keys (e.g. '-' for "en_US" and "en-US"), or null if underscores are not replaced.</summary>
  public virtual char? SelectionUnderscoreReplacement => null;

  /// <summary>Gets the strings displayed in a selection list: the display names when available, otherwise <see cref="Enums"/>.</summary>
  /// <remarks>A current value that is not one of the options is added to the list, so it is always shown in the combo box.</remarks>
  public string[]? SelectionDisplays
  {
    get
    {
      if (Enums == null)
        return null;
      var displays = SelectionDisplayNames is { } names
        ? Enums.Select(key => names.TryGetValue(key, out var display) ? display : key)
          .OrderBy(display => display, StringComparer.CurrentCultureIgnoreCase).ToList()
        : Enums.ToList();
      var current = SelectionText;
      if (!string.IsNullOrEmpty(current) && !displays.Contains(current, StringComparer.CurrentCultureIgnoreCase))
        displays.Insert(0, current);
      return displays.ToArray();
    }
  }

  /// <summary>Gets or sets the displayed text of the selection; it is mapped to and from the value using <see cref="SelectionDisplayNames"/>.</summary>
  public string? SelectionText
  {
    get
    {
      var text = Value as string;
      if (text == null || SelectionDisplayNames is not { } names)
        return text;
      if (names.TryGetValue(text, out var display))
        return display;
      var key = names.Keys.FirstOrDefault(item => SameKey(item, text));
      return key != null ? names[key] : text;
    }
    set
    {
      // A null comes from the combo box clearing its selection (e.g. when the list is reloaded), not from the user.
      if (value == null && SelectionDisplayNames != null)
        return;
      if (value != null && SelectionDisplayNames is { } names)
      {
        var pair = names.FirstOrDefault(item => string.Equals(item.Value, value, StringComparison.CurrentCultureIgnoreCase));
        if (pair.Key != null)
          value = pair.Key;
        else if (Enums?.FirstOrDefault(key => SameKey(key, value)) is { } matchedKey)
          value = matchedKey;
      }
      Value = value;
      NotifyPropertyChanged(nameof(SelectionText));
    }
  }

  // Selection keys are compared ignoring case; when an underscore replacement is specified, '_' and that character are treated as the same.
  private bool SameKey(string key, string text)
  {
    if (SelectionUnderscoreReplacement is { } replacement)
    {
      key = key.Replace('_', replacement);
      text = text.Replace('_', replacement);
    }
    return string.Equals(key, text, StringComparison.OrdinalIgnoreCase);
  }

  /// <summary>Occurs before a changed unit is committed, allowing the value to be converted.</summary>
  /// <remarks>Handlers can set <see cref="Value"/> and may reject the change by throwing an exception.</remarks>
  public event EventHandler<UnitChangeEventArgs>? OnUnitChange;

  /// <inheritdoc />
  public virtual string? Unit
  {
    get => unit;
    set
    {
      if (unit != value)
      {
        OnUnitChange?.Invoke(this, new UnitChangeEventArgs(unit, value));
        unit = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Unit)));
      }
    }
  }
  private string? unit;

  /// <inheritdoc />
  public virtual string[]? Units
  {
    get => units;
    set
    {
      if (units != value)
      {
        units = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Units)));
      }
    }
  }
  private string[]? units;

  /// <summary>Gets whether <see cref="SubProperties"/> is non-null.</summary>
  public virtual bool IsComposite => SubProperties != null;

  /// <inheritdoc />
  public virtual IPropertyViewModel[]? SubProperties { get; protected set; }

  /// <inheritdoc />
  public virtual bool IsLoading
  {
    get => isLoading;
    set
    {
      if (isLoading != value)
      {
        isLoading = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsLoading)));
      }
    }
  }
  private bool isLoading;


  /// <summary>Gets or sets the current value, converting input to <see cref="ValueType"/>.</summary>
  /// <remarks>Formatted hexadecimal integers and exact dates are parsed using <see cref="Format"/>. Invalid input is logged and rethrown.</remarks>
  /// <exception cref="InvalidOperationException">The property is read-only.</exception>
  public virtual object? Value
  {
    get => value;
    set
    {
      if (Readonly)
        throw new InvalidOperationException(string.Format(CultureInfo.CurrentCulture, PropertyGridStrings.ReadOnlyError, Name));

      object? converted;
      try
      {
        converted = value is string input && ValueType == typeof(int) &&
          Format is { Length: > 0 } numberFormat &&
          (numberFormat[0] == 'X' || numberFormat[0] == 'x') &&
          numberFormat.Skip(1).All(char.IsAsciiDigit)
            ? int.Parse(input, NumberStyles.HexNumber, CultureInfo.CurrentCulture)
            : value is string dateText && ValueType == typeof(DateTime) && !string.IsNullOrEmpty(Format)
              ? DateTime.ParseExact(dateText, Format, CultureInfo.CurrentCulture)
              : ValueType == typeof(Guid) && value is string guidText
                ? Guid.Parse(guidText)
                : ValueType == typeof(Guid) && value is Guid guid
                  ? guid
                  : value == null ? null : Convert.ChangeType(value, ValueType, CultureInfo.CurrentCulture);
        if (IsEnum && !IsEditableSelection && converted is string text && !Enums?.Contains(text) == true)
          throw new ArgumentException(string.Format(CultureInfo.CurrentCulture, PropertyGridStrings.EnumError, string.Join(", ", Enums!)));
      }
      catch (Exception ex) when (ex is FormatException or OverflowException or InvalidCastException or ArgumentException)
      {
        Log(string.Format(CultureInfo.CurrentCulture, PropertyGridStrings.RejectedLog, Name, ex.Message));
        throw;
      }

      if (!Equals(this.value, converted))
      {
        var previous = this.value;
        this.value = converted;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Value)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SelectionText)));
        Log(string.Format(CultureInfo.CurrentCulture, PropertyGridStrings.ChangedLog, Name,
          previous ?? PropertyGridStrings.NullValue, converted ?? PropertyGridStrings.NullValue));
      }
    }
  }
  /// <summary>Stores the current value for derived view models.</summary>
  protected object? value;

  /// <summary>Gets or sets the callback for value changes and rejected input.</summary>
  public virtual Action<string> Log { get; set; } = _ => { };

  /// <summary>Notifies bindings that a property has changed.</summary>
  /// <param name="propertyName">The name of the changed property.</param>
  protected void NotifyPropertyChanged(string propertyName) =>
    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

  /// <inheritdoc />
  public event PropertyChangedEventHandler? PropertyChanged;
}

