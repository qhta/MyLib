using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;

namespace Qhta.WPF.PropertyGrid;

public class PropertyViewModel : IPropertyViewModel, INotifyPropertyChanged
{
  public virtual required Type ValueType { get; set; }

  public virtual required string Name { get; set; }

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

  public virtual bool Readonly { get; protected set; }

  public virtual bool IsEnum => Enums != null && Enums.Length > 0;

  public virtual string[]? Enums { get; protected set; }

  public virtual bool IsComposite => SubProperties != null;
  
  public virtual IPropertyViewModel[]? SubProperties { get; protected set; }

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
              : value == null ? null : Convert.ChangeType(value, ValueType, CultureInfo.CurrentCulture);
        if (IsEnum && converted is string text && !Enums?.Contains(text) == true)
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
        Log(string.Format(CultureInfo.CurrentCulture, PropertyGridStrings.ChangedLog, Name,
          previous ?? PropertyGridStrings.NullValue, converted ?? PropertyGridStrings.NullValue));
      }
    }
  }
  protected object? value;

  public virtual Action<string> Log { get; set; } = _ => { };

  public event PropertyChangedEventHandler? PropertyChanged;
}

