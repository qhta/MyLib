# Qhta.WPF.PropertyGrid.TestApp

A Windows WPF sample and smoke-test application for [Qhta.WPF.PropertyGrid](../../Qhta.WPF.PropertyGrid/docs/Readme.md). It targets `net10.0-windows` and references the property-grid project directly.

## Run the sample

With the .NET 10 SDK and Windows Desktop runtime installed, run from the repository root:

```powershell
dotnet run --project .\Qhta.WPF.PropertyGrid.TestApp\Qhta.WPF.PropertyGrid.TestApp.csproj
```

The window contains the property grid, an underlying-values table, and a change log. Text edits commit when the editor loses focus. Try invalid text or out-of-range numbers to see validation errors; `FormattedNumber` accepts hexadecimal input and `FormattedDate` uses `yyyy-MM-dd`, and `GuidValue` demonstrates a formatted GUID editor. `SignedInt32` uses an `OnUnitChange` handler to convert its value and default between metres, centimetres and millimetres. Because this sample uses integers, conversions that are fractional or overflow are rejected. Other numeric samples show fixed and read-only units. Expand `Address` and `Coordinates` using their triangles or the left/right arrow keys on their name cells. The sample also includes read-only values, string choices, an unsupported type and null values.

The toolbar provides:

- **Reset samples**, **Add row**, **Remove selected**, and **Change values** to modify the collection and values.
- **Toggle sorting** to switch between display-name order and original collection order.
- **Category** to show all properties or filter by `Number`, `String`, or `Other`. The underlying-values table uses the same default collection view.
- **Toggle defaults** to show or hide reset indicators. The sample includes a null default and a read-only property with a default; nested properties also demonstrate defaults.
- **Toggle loading** to change the collection's loading flag, and **Clear log** to clear the change log.

`SampleViewModel` creates the sample data and handles the toolbar operations. `SampleProperty` derives from `PropertyViewModel` to configure read-only items, choices and subproperties. `MainWindow.xaml` binds the grid to the model's `Properties` and binds sorting to the model.

## Smoke checks

The application also runs automated WPF smoke checks in a fresh application process. From the repository root:

```powershell
dotnet run --project .\Qhta.WPF.PropertyGrid.TestApp\Qhta.WPF.PropertyGrid.TestApp.csproj -- --self-test
dotnet run --project .\Qhta.WPF.PropertyGrid.TestApp\Qhta.WPF.PropertyGrid.TestApp.csproj -- --localization-test=pl-PL
dotnet run --project .\Qhta.WPF.PropertyGrid.TestApp\Qhta.WPF.PropertyGrid.TestApp.csproj -- --localization-test=fr-FR
```

The self-test uses `en-US` and checks editors, validation, nesting, sorting, filtering, defaults and other grid behavior. The localization checks verify Polish resources and English fallback for French. Each mode opens the window, runs checks after the UI becomes idle, and exits with code 0 on success or 1 on failure. These checks require an interactive Windows desktop session.
