# Qhta.WPF.PropertyGrid

A WPF `DataGrid` for displaying and editing a collection of property view models. It supports nested properties, typed editors, formatting and validation, sorting, category filtering, and optional reset-to-default controls. The project targets `net8.0-windows`, `net9.0-windows`, and `net10.0-windows`.

## Getting started

Reference the project or assembly from a WPF application and merge its resource dictionary, for example in `App.xaml`:

```xml
<Application.Resources>
  <ResourceDictionary>
    <ResourceDictionary.MergedDictionaries>
      <ResourceDictionary Source="/Qhta.WPF.PropertyGrid;component/PropertyGrid.xaml" />
    </ResourceDictionary.MergedDictionaries>
  </ResourceDictionary>
</Application.Resources>
```

Create a `PropertiesCollectionViewModel` and populate its `Properties`. Each item implements `IPropertyViewModel`; the supplied `PropertyViewModel` provides conversion, change notifications and logging. For example:

```csharp
using Qhta.WPF.PropertyGrid;

var model = new PropertiesCollectionViewModel();
model.Properties.Add(new PropertyViewModel
{
    Name = "Count",
    ValueType = typeof(int),
    Value = 3,
    Category = "Number",
    HasDefaultValue = true,
    DefaultValue = 0,
    Log = model.WriteLog
});
// Assign model as the containing view's DataContext.
```

Bind the grid's **DataContext to the collection**, rather than directly setting `ItemsSource`: the grid binds its own `ItemsSource` to its data context when its template is applied.

```xml
<pg:PropertyGrid xmlns:pg="clr-namespace:Qhta.WPF.PropertyGrid;assembly=Qhta.WPF.PropertyGrid"
                 DataContext="{Binding Properties}"
                 IsSortable="{Binding DataContext.IsSortable, RelativeSource={RelativeSource AncestorType={x:Type Window}}}"
                 EnableDefaultValue="True" />
```

This example assumes the containing window's `DataContext` is the model. See the [test application](../../Qhta.WPF.PropertyGrid.TestApp/docs/Readme.md) for a working integration.

## Property models and editors

`Name` identifies a property and `DisplayName` supplies its displayed name; the provided implementation defaults the latter to `Name`. `ValueType` determines conversion and editor selection. Built-in templates cover strings, `DateTime`, `Guid`, `int`, `uint`, `short`, `ushort`, `byte`, and `bool`. An item with `IsEnum` uses its string `Enums` as choices. Read-only and unsupported types use a read-only display; composite values use a display template and expandable nested rows. Integer editors size to their type's range and font, and expand for longer displayed text.

`IPropertyViewModel.Value` exposes a getter, but editable implementations must also expose a public setter for the grid's two-way WPF bindings. `PropertyViewModel` converts input to `ValueType`, validates string enum choices, notifies value changes and logs rejected input. Text edits are committed when the editor loses focus; conversion exceptions appear as validation errors. The optional `Format` controls text display. The provided model also parses GUID text and hexadecimal `int` values with an `X` format and formatted `DateTime` values using the specified format. Custom models must parse the text formats they accept.

For read-only items, choices or nested properties, derive from `PropertyViewModel` and initialize its protected setters (`Readonly`, `Enums`, and `SubProperties`), or implement `IPropertyViewModel`. A non-null `SubProperties` array makes the supplied model composite. Expand nested rows using the triangle or the left and right arrow keys on the name cell.

Set `Unit` to the current unit and optionally `Units` to an array of available units. With zero or one choice (including a null array), the grid displays `Unit` as text; with multiple choices it displays a selector bound to `Unit`. The text display is enclosed in square brackets; the brackets are not part of the unit value. The selector is displayed without brackets. Supply a current unit that appears in the choices and expose a public `Unit` setter in custom models that allow selection. Read-only properties display a disabled selector. `PropertyViewModel.OnUnitChange` fires before a different unit is committed, for UI and programmatic changes, with nullable `OldUnit` and `NewUnit`. An application handler can convert `Value` and any unit-dependent `DefaultValue`; without a handler no conversion occurs. A handler can reject a change by throwing before mutating values: the unit remains unchanged and WPF displays a validation error. Handlers should validate all conversion results before making changes; the event does not roll back changes made by handlers. See the test application for an example. Replace the `Units` array to notify the UI of changes rather than mutating its elements in place.

`PropertyTemplateSelector` looks up resources named `DataTemplate.Property.<type>ValueTemplate`, with special names for enum, unsigned integers, and date values; it falls back to the read-only template when a type has no matching editor. Templates can be customized through WPF resources or a custom selector.

## Sorting, filtering and defaults

- Set `PropertyGrid.IsSortable` to sort the collection view by `DisplayName`. Clearing it restores the underlying collection order. `PropertiesCollectionViewModel.IsSortable` provides the same operation for its collection; bind the grid setting to it as shown above to keep the controls in sync. Sorting and category filtering use WPF's default collection view, which may also affect other controls using that view.
- Set `PropertiesCollectionViewModel.CategoryFilter` to one category name. `Category` can contain comma-separated names; matching trims names and ignores case. A null, empty or whitespace filter shows all items.
- Set `EnableDefaultValue` on the grid to show the reset column, including on nested grids. An item displays a reset indicator only when `HasDefaultValue` is true; this flag allows `null` to be a valid default. The indicator is black when the value differs and white when it equals the default. Read-only properties cannot be reset. Reset uses the value binding, so rejected values produce validation errors.

## Localization

Grid-owned text uses neutral English resources and a Polish satellite assembly. Set `CultureInfo.CurrentUICulture` before loading the grid resource dictionary and before the reset command is initialized. Existing XAML resources and the static command do not automatically update after a culture change. Deploy the culture-specific `Qhta.WPF.PropertyGrid.resources.dll` under its culture-named directory (for example, `pl`).

To add a translation, copy `PropertyGridStrings.resx` to `PropertyGridStrings.<culture>.resx`, translate the values while preserving resource names and format placeholders, and rebuild. The application is responsible for translating its property and category names, enum choices, and application-provided exceptions.
