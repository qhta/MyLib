using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;

namespace Qhta.WPF.PropertyGrid.TestApp;

public sealed class SampleProperty : IPropertyViewModel, INotifyPropertyChanged
{
  private object? value;
  private bool isLoading;
  private string? format;
  private readonly Type valueType;
  private readonly Action<string> log;

  public SampleProperty(string name, string typeName, object? initialValue, Type valueType,
      Action<string> log, bool readOnly = false, string[]? options = null,
      IPropertyViewModel[]? subProperties = null, string? format = null)
  {
    Name = name;
    DisplayName = name;
    TypeName = typeName;
    value = initialValue;
    this.valueType = valueType;
    this.log = log;
    Readonly = readOnly;
    Enums = options ?? Array.Empty<string>();
    SubProperties = subProperties;
    Format = format;
  }

  public string Name { get; }
  public string DisplayName { get; }
  public string TypeName { get; }
  public string? Format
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
  public bool Readonly { get; }
  public string[] Enums { get; }
  public bool IsComposite => SubProperties != null;
  public IPropertyViewModel[]? SubProperties { get; }

  public bool IsLoading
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

  public object Value
  {
    get => value!;
    set
    {
      if (Readonly)
        throw new InvalidOperationException($"{Name} is read-only.");

      object? converted;
      try
      {
        converted = value is string input && valueType == typeof(int) &&
          Format is { Length: > 0 } numberFormat &&
          (numberFormat[0] == 'X' || numberFormat[0] == 'x') &&
          numberFormat.Skip(1).All(char.IsAsciiDigit)
            ? int.Parse(input, NumberStyles.HexNumber, CultureInfo.CurrentCulture)
            : value is string dateText && valueType == typeof(DateTime) && !string.IsNullOrEmpty(Format)
              ? DateTime.ParseExact(dateText, Format, CultureInfo.CurrentCulture)
              : value == null ? null : Convert.ChangeType(value, valueType, CultureInfo.CurrentCulture);
        if (TypeName == "Enum" && converted is string text && !Enums.Contains(text))
          throw new ArgumentException($"Choose one of: {string.Join(", ", Enums)}.");
      }
      catch (Exception ex) when (ex is FormatException or OverflowException or InvalidCastException or ArgumentException)
      {
        log($"Rejected {Name}: {ex.Message}");
        throw;
      }

      if (!Equals(this.value, converted))
      {
        var previous = this.value;
        this.value = converted;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Value)));
        log($"{Name}: {previous ?? "(null)"} -> {converted ?? "(null)"}");
      }
    }
  }

  public event PropertyChangedEventHandler? PropertyChanged;
}

public sealed class SampleViewModel : IPropertiesHostViewModel, INotifyPropertyChanged
{
  private int addedRows;

  public PropertiesCollection Properties { get; } = new();
  public ObservableCollection<string> Log { get; } = new();
  public string LoadingStatus => Properties.IsLoading ? "Loading: on" : "Loading: off";
  public event PropertyChangedEventHandler? PropertyChanged;

  public SampleViewModel() => Reset();

  public void Reset()
  {
    Properties.Clear();
    addedRows = 0;
    AddSample("DisplayName", "String", "Sample object", typeof(string));
    AddSample("EmptyString", "String", "", typeof(string));
    AddSample("NullString", "String", null, typeof(string));
    AddSample("SignedInt32", "Int32", -123, typeof(int));
    AddSample("UnsignedInt32", "Uint32", uint.MaxValue, typeof(uint));
    AddSample("SignedInt16", "Int16", short.MinValue, typeof(short));
    AddSample("UnsignedInt16", "Uint16", ushort.MaxValue, typeof(ushort));
    AddSample("ByteValue", "Byte", byte.MaxValue, typeof(byte));
    AddSample("IsEnabled", "Boolean", true, typeof(bool));
    AddSample("DisabledFlag", "Boolean", false, typeof(bool));
    AddSample("DisplayMode", "Enum", "Normal", typeof(string), options: ["Normal", "Detailed", "Compact"]);
    AddSample("ReadOnlyText", "String", "Cannot be edited", typeof(string), readOnly: true);
    AddSample("ReadOnlyNumber", "Int32", 42, typeof(int), readOnly: true);
    Properties.Add(new SampleProperty("FormattedNumber", "Int32", 42, typeof(int), WriteLog, format: "X4"));
    Properties.Add(new SampleProperty("FormattedDate", "DateTime", new DateTime(2024, 1, 2), typeof(DateTime), WriteLog, format: "yyyy-MM-dd"));
    Properties.Add(new SampleProperty("ReadOnlyDate", "DateTime", new DateTime(2024, 1, 2), typeof(DateTime), WriteLog, readOnly: true, format: "yyyy-MM-dd"));
    AddSample("UnsupportedTypeFallback", "Guid", Guid.Empty, typeof(Guid));
    AddSample("EmptyTypeFallback", "", "No template name", typeof(string));
    Properties.Add(new SampleProperty("Address", "Address", "Address details", typeof(string), WriteLog,
      readOnly: true, subProperties:
      [
        new SampleProperty("Street", "String", "42 Sample Road", typeof(string), WriteLog),
        new SampleProperty("City", "String", "Warsaw", typeof(string), WriteLog),
        new SampleProperty("HouseNumber", "Int32", 42, typeof(int), WriteLog, format: "D4"),
        new SampleProperty("AddressMode", "Enum", "Normal", typeof(string), WriteLog, options: ["Normal", "Detailed", "Compact"]),
        new SampleProperty("Country", "String", "Poland", typeof(string), WriteLog, readOnly: true),
        new SampleProperty("Coordinates", "Coordinates", "Location", typeof(string), WriteLog,
          readOnly: true, subProperties:
          [
            new SampleProperty("Latitude", "String", "52.2297", typeof(string), WriteLog),
            new SampleProperty("Longitude", "String", "21.0122", typeof(string), WriteLog)
          ])
      ]));
    AddSample("VeryLongDisplayNameForMeasuringNameColumnWidth", "String", "Resize the window", typeof(string));
    Properties.IsLoading = false;
    OnPropertyChanged(nameof(LoadingStatus));
    WriteLog("Samples reset.");
  }

  public void Add()
  {
    addedRows++;
    AddSample($"AddedProperty{addedRows}", "String", "New value", typeof(string));
    WriteLog("Added a property.");
  }

  public void Remove(SampleProperty? item)
  {
    if (item == null)
    {
      WriteLog("Select a property in the PropertyGrid before removing it.");
      return;
    }
    if (Properties.Remove(item))
      WriteLog($"Removed {item.Name}.");
  }

  public void ChangeValues()
  {
    foreach (var item in Properties.OfType<SampleProperty>())
    {
      if (item.Name == "DisplayName")
        item.Value = "Changed at " + DateTime.Now.ToString("HH:mm:ss", CultureInfo.CurrentCulture);
      else if (item.Name == "IsEnabled")
        item.Value = !(bool)item.Value;
    }
    WriteLog("Programmatic update completed.");
  }

  public void ToggleLoading()
  {
    Properties.IsLoading = !Properties.IsLoading;
    OnPropertyChanged(nameof(LoadingStatus));
    WriteLog(LoadingStatus);
  }

  private void AddSample(string name, string typeName, object? value, Type valueType,
      bool readOnly = false, string[]? options = null) =>
      Properties.Add(new SampleProperty(name, typeName, value, valueType, WriteLog, readOnly, options));

  private void WriteLog(string message)
  {
    Log.Insert(0, $"{DateTime.Now:HH:mm:ss}  {message}");
    if (Log.Count > 300)
      Log.RemoveAt(Log.Count - 1);
  }

  private void OnPropertyChanged([CallerMemberName] string? name = null) =>
      PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
