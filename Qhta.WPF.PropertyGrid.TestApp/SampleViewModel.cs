using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Runtime.CompilerServices;

namespace Qhta.WPF.PropertyGrid.TestApp;

public sealed class SampleProperty : PropertyViewModel, INotifyPropertyChanged
{
  [SetsRequiredMembers]
  public SampleProperty(string name, object? initialValue, Type valueType,
      Action<string> log, bool readOnly = false, string[]? options = null,
      IPropertyViewModel[]? subProperties = null, string? format = null)
  {
    Name = name;
    DisplayName = name;
    ValueType = valueType;
    Value = initialValue;
    this.Log = log;
    Readonly = readOnly;
    Enums = options ?? Array.Empty<string>();
    SubProperties = subProperties;
    Format = format;
  }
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
    AddSample("DisplayName", "Sample object", typeof(string));
    AddSample("EmptyString", "", typeof(string));
    AddSample("NullString", null, typeof(string));
    AddSample("SignedInt32", -123, typeof(int));
    AddSample("UnsignedInt32", uint.MaxValue, typeof(uint));
    AddSample("SignedInt16", short.MinValue, typeof(short));
    AddSample("UnsignedInt16", ushort.MaxValue, typeof(ushort));
    AddSample("ByteValue", byte.MaxValue, typeof(byte));
    AddSample("IsEnabled", true, typeof(bool));
    AddSample("DisabledFlag", false, typeof(bool));
    AddSample("DisplayMode", "Normal", typeof(string), options: ["Normal", "Detailed", "Compact"]);
    AddSample("ReadOnlyText", "Cannot be edited", typeof(string), readOnly: true);
    AddSample("ReadOnlyNumber", 42, typeof(int), readOnly: true);
    Properties.Add(new SampleProperty("FormattedNumber", 42, typeof(int), WriteLog, format: "X4"));
    Properties.Add(new SampleProperty("FormattedDate", new DateTime(2024, 1, 2), typeof(DateTime), WriteLog, format: "yyyy-MM-dd"));
    Properties.Add(new SampleProperty("ReadOnlyDate", new DateTime(2024, 1, 2), typeof(DateTime), WriteLog, readOnly: true, format: "yyyy-MM-dd"));
    AddSample("UnsupportedTypeFallback", Guid.Empty, typeof(Guid));
    Properties.Add(new SampleProperty("Address", "Address details", typeof(string), WriteLog,
      readOnly: true, subProperties:
      [
        new SampleProperty("Street", "42 Sample Road", typeof(string), WriteLog),
        new SampleProperty("City", "Warsaw", typeof(string), WriteLog),
        new SampleProperty("HouseNumber", 42, typeof(int), WriteLog, format: "D4"),
        new SampleProperty("AddressMode", "Normal", typeof(string), WriteLog, options: ["Normal", "Detailed", "Compact"]),
        new SampleProperty("Country", "Poland", typeof(string), WriteLog, readOnly: true),
        new SampleProperty("Coordinates", "Location", typeof(string), WriteLog,
          readOnly: true, subProperties:
          [
            new SampleProperty("Latitude", "52.2297", typeof(string), WriteLog),
            new SampleProperty("Longitude", "21.0122", typeof(string), WriteLog)
          ])
      ]));
    AddSample("VeryLongDisplayNameForMeasuringNameColumnWidth", "Resize the window", typeof(string));
    Properties.IsLoading = false;
    OnPropertyChanged(nameof(LoadingStatus));
    WriteLog("Samples reset.");
  }

  public void Add()
  {
    addedRows++;
    AddSample($"AddedProperty{addedRows}", "New value", typeof(string));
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
        item.Value = !(bool)(item.Value ?? true);
    }
    WriteLog("Programmatic update completed.");
  }

  public void ToggleLoading()
  {
    Properties.IsLoading = !Properties.IsLoading;
    OnPropertyChanged(nameof(LoadingStatus));
    WriteLog(LoadingStatus);
  }

  private void AddSample(string name, object? value, Type valueType,
      bool readOnly = false, string[]? options = null) =>
      Properties.Add(new SampleProperty(name, value, valueType, WriteLog, readOnly, options));

  private void WriteLog(string message)
  {
    Log.Insert(0, $"{DateTime.Now:HH:mm:ss}  {message}");
    if (Log.Count > 300)
      Log.RemoveAt(Log.Count - 1);
  }

  private void OnPropertyChanged([CallerMemberName] string? name = null) =>
      PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
