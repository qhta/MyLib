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
    Log = log;
    Readonly = readOnly;
    Enums = options ?? Array.Empty<string>();
    SubProperties = subProperties;
    Format = format;
    Category = options is { Length: > 0 } ? "Other, String" :
      valueType == typeof(string) && subProperties == null ? "String" :
      valueType == typeof(int) || valueType == typeof(uint) || valueType == typeof(short) ||
      valueType == typeof(ushort) || valueType == typeof(byte) ? "Number" : "Other";
  }
}

public sealed class SampleViewModel : PropertiesCollectionViewModel, INotifyPropertyChanged
{
  private int addedRows;
  public SampleViewModel() => Reset();

  public override void Reset()
  {
    Properties.Clear();
    addedRows = 0;
    Properties.Add(new SampleProperty("DisplayName", "Sample object", typeof(string), WriteLog) { HasDefaultValue = true, DefaultValue = null });
    AddSample("EmptyString", "", typeof(string));
    AddSample("NullString", null, typeof(string));
    var length = new SampleProperty("SignedInt32", -123, typeof(int), WriteLog) { HasDefaultValue = true, DefaultValue = 42, Unit = "m", Units = ["m", "cm", "mm"] };
    length.OnUnitChange += ConvertLength;
    Properties.Add(length);
    Properties.Add(new SampleProperty("UnsignedInt32", uint.MaxValue, typeof(uint), WriteLog) { Unit = "bytes", Units = ["bytes"] });
    Properties.Add(new SampleProperty("SignedInt16", short.MinValue, typeof(short), WriteLog) { Unit = "s", Units = [] });
    AddSample("UnsignedInt16", ushort.MaxValue, typeof(ushort));
    AddSample("ByteValue", byte.MaxValue, typeof(byte));
    AddSample("IsEnabled", true, typeof(bool));
    AddSample("DisabledFlag", false, typeof(bool));
    AddSample("DisplayMode", "Normal", typeof(string), options: ["Normal", "Detailed", "Compact"]);
    Properties.Add(new SampleProperty("ReadOnlyText", "Cannot be edited", typeof(string), WriteLog, readOnly: true) { HasDefaultValue = true, DefaultValue = "Default" });
    Properties.Add(new SampleProperty("ReadOnlyNumber", 42, typeof(int), WriteLog, readOnly: true) { Unit = "kg", Units = ["kg", "lb"] });
    Properties.Add(new SampleProperty("FormattedNumber", 42, typeof(int), WriteLog, format: "X4") { Unit = "items" });
    Properties.Add(new SampleProperty("FormattedDate", new DateTime(2024, 1, 2), typeof(DateTime), WriteLog, format: "yyyy-MM-dd"));
    Properties.Add(new SampleProperty("ReadOnlyDate", new DateTime(2024, 1, 2), typeof(DateTime), WriteLog, readOnly: true, format: "yyyy-MM-dd"));
    Properties.Add(new SampleProperty("GuidValue", Guid.Empty, typeof(Guid), WriteLog, format: "B") { HasDefaultValue = true, DefaultValue = Guid.Empty });
    AddSample("ReadOnlyGuid", Guid.Empty, typeof(Guid), readOnly: true);
    AddSample("UnsupportedTypeFallback", 1.5, typeof(double));
    Properties.Add(new SampleProperty("Address", "Address details", typeof(string), WriteLog,
      readOnly: true, subProperties:
      [
        new SampleProperty("Street", "42 Sample Road", typeof(string), WriteLog) { HasDefaultValue = true, DefaultValue = "Default street" },
        new SampleProperty("City", "Warsaw", typeof(string), WriteLog),
        new SampleProperty("HouseNumber", 42, typeof(int), WriteLog, format: "D4") { Unit = "no." },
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

  private static void ConvertLength(object? sender, UnitChangeEventArgs e)
  {
    if (sender is not PropertyViewModel property || property.Value is not int current)
      throw new InvalidOperationException("Length conversion requires an integer property value.");

    static decimal MillimetresPerUnit(string? unit) => unit switch
    {
      "m" => 1000m,
      "cm" => 10m,
      "mm" => 1m,
      _ => throw new ArgumentException($"Unsupported length unit: {unit}.")
    };

    var oldFactor = MillimetresPerUnit(e.OldUnit);
    var newFactor = MillimetresPerUnit(e.NewUnit);
    int ConvertValue(int number)
    {
      var converted = number * oldFactor / newFactor;
      if (decimal.Truncate(converted) != converted)
        throw new InvalidOperationException("The converted length is not a whole number.");
      return checked((int)converted);
    }

    var convertedValue = ConvertValue(current);
    var convertedDefault = property.HasDefaultValue && property.DefaultValue is int defaultValue
      ? ConvertValue(defaultValue) : (int?)null;
    property.Value = convertedValue;
    if (convertedDefault.HasValue)
      property.DefaultValue = convertedDefault.Value;
  }

  public string LoadingStatus => Properties.IsLoading ? "Loading: on" : "Loading: off";

  public void ToggleLoading()
  {
    Properties.IsLoading = !Properties.IsLoading;
    OnPropertyChanged(nameof(LoadingStatus));
    WriteLog(LoadingStatus);
  }

  private void AddSample(string name, object? value, Type valueType,
      bool readOnly = false, string[]? options = null) =>
      Properties.Add(new SampleProperty(name, value, valueType, WriteLog, readOnly, options));

}
