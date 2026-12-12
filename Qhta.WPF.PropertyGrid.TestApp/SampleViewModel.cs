using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;

namespace Qhta.WPF.PropertyGrid.TestApp;

public sealed class SampleProperty : IPropertyViewModel, INotifyPropertyChanged
{
  private object? value;
  private readonly Type valueType;
  private readonly Action<string> log;

  public SampleProperty(string name, string typeName, object? initialValue, Type valueType,
      Action<string> log, bool readOnly = false, string[]? options = null,
      IPropertyViewModel[]? subProperties = null)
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
  }

  public string Name { get; }
  public string DisplayName { get; }
  public string TypeName { get; }
  public bool Readonly { get; }
  public string[] Enums { get; }
  public bool IsComposite => SubProperties != null;
  public IPropertyViewModel[]? SubProperties { get; }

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
        converted = value == null ? null : Convert.ChangeType(value, valueType, CultureInfo.CurrentCulture);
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
    AddSample("UnsupportedTypeFallback", "DateTime", new DateTime(2024, 1, 2), typeof(DateTime));
    AddSample("EmptyTypeFallback", "", "No template name", typeof(string));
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
