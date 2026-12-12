using System.Globalization;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;

namespace Qhta.WPF.PropertyGrid.TestApp;

internal static class SmokeChecks
{
  public static void Run(MainWindow window)
  {
    var grid = (PropertyGrid?)window.FindName("GridUnderTest");
    var model = window.Model;
    window.UpdateLayout();
    if (grid==null)
      throw new InvalidOperationException("Grid was not found.");
    Check(grid.Items.Count == model.Properties.Count, "Grid did not display every sample.");
    Check(grid.Columns.Count == 2, "Grid must have name and value columns.");
    if (grid.NameColumn != null)
    { 
      Check(grid.NameColumn.ActualWidth > 0, "Name column was not sized.");

      foreach (var property in model.Properties)
      {
        var suffix = property.IsComposite ? "Composite" :
          property.Readonly || property.TypeName is "" or "DateTime" ? "Readonly" : property.TypeName;
        if (grid.TemplateSelector !=null)
        {
          var expected = grid.FindResource($"DataTemplate.Property.{suffix}ValueTemplate");
          var actual = grid.TemplateSelector.SelectTemplate(property, grid);
          Check(ReferenceEquals(expected, actual), $"Wrong template selected for {property.Name}.");
        }
      }
    }
    var stringProperty = Find(model, "DisplayName");
    IPropertyViewModel loadingProperty = stringProperty;
    var loadingNotifications = 0;
    stringProperty.PropertyChanged += (_, e) =>
    {
      if (e.PropertyName == nameof(IPropertyViewModel.IsLoading))
        loadingNotifications++;
    };
    Check(!loadingProperty.IsLoading, "Property loading state should initially be false.");
    stringProperty.IsLoading = true;
    stringProperty.IsLoading = true;
    Check(loadingProperty.IsLoading && loadingNotifications == 1, "Property loading state or notification is incorrect.");
    stringProperty.IsLoading = false;
    Check(!loadingProperty.IsLoading && loadingNotifications == 2, "Property loading state did not reset.");
    var textBox = Descendants<TextBox>(grid).FirstOrDefault(x => ReferenceEquals(x.DataContext, stringProperty));
    Check(textBox != null, "The string editor was not rendered.");
    textBox!.Text = "Changed through the editor";
    textBox.GetMultiBindingExpression(TextBox.TextProperty)!.UpdateSource();
    Check(Equals(stringProperty.Value, "Changed through the editor"), "String edit was not committed.");

    var intProperty = Find(model, "SignedInt32");
    var intEditor = Descendants<TextBox>(grid).FirstOrDefault(x => ReferenceEquals(x.DataContext, intProperty));
    Check(intEditor != null, "The integer editor was not rendered.");
    intEditor!.Text = "321";
    intEditor.GetMultiBindingExpression(TextBox.TextProperty)!.UpdateSource();
    Check(Equals(intProperty.Value, 321), "Integer edit was not converted and committed.");
    intEditor.Text = "not a number";
    intEditor.GetMultiBindingExpression(TextBox.TextProperty)!.UpdateSource();
    Check(Equals(intProperty.Value, 321), "Invalid input changed the integer value.");
    Check(Validation.GetHasError(intEditor), "Invalid input did not produce a validation error.");

    CheckNumberEditor(grid, model, "UnsignedInt32", "123", (uint)123, "4294967296");
    CheckNumberEditor(grid, model, "SignedInt16", "-123", (short)-123, "-32769");
    CheckNumberEditor(grid, model, "UnsignedInt16", "123", (ushort)123, "65536");
    CheckNumberEditor(grid, model, "ByteValue", "123", (byte)123, "256");

    foreach (var name in new[] { "ReadOnlyText", "ReadOnlyNumber", "UnsupportedTypeFallback", "EmptyTypeFallback" })
    {
      var property = Find(model, name);
      Check(Descendants<TextBlock>(grid).Any(x => ReferenceEquals(x.DataContext, property)
          && x.GetMultiBindingExpression(TextBlock.TextProperty) != null
          && !string.IsNullOrEmpty(x.Text)), $"Read-only display was not rendered for {name}.");
      Check(!Descendants<TextBox>(grid).Any(x => ReferenceEquals(x.DataContext, property)),
          $"An editable text box was rendered for {name}.");
    }

    var formatted = Find(model, "FormattedNumber");
    Check(formatted.Format == "D4" && stringProperty.Format == null, "Format values are incorrect.");
    var formattedEditor = Descendants<TextBox>(grid).Single(x => ReferenceEquals(x.DataContext, formatted));
    Check(formattedEditor.Text == "0042", "Editable numeric format was not applied.");
    formattedEditor.Text = "0017";
    formattedEditor.GetMultiBindingExpression(TextBox.TextProperty)!.UpdateSource();
    Check(Equals(formatted.Value, 17), "Formatted edit was not committed.");
    formatted.Value = 9;
    Check(formattedEditor.Text == "0009", "Updated numeric value was not formatted.");
    formatted.Format = "D6";
    Check(formattedEditor.Text == "000009", "Changing the format did not update the editor.");
    formatted.Format = "00000";
    Check(formattedEditor.Text == "00009", "Custom numeric format was not applied.");
    formatted.Format = null;
    Check(formattedEditor.Text == "9", "Null format did not restore default formatting.");
    formattedEditor.Text = "invalid";
    formattedEditor.GetMultiBindingExpression(TextBox.TextProperty)!.UpdateSource();
    Check(Equals(formatted.Value, 9) && Validation.GetHasError(formattedEditor), "Invalid formatted input was not rejected.");
    var converter = new PropertyValueFormatConverter();
    var french = CultureInfo.GetCultureInfo("fr-FR");
    Check(Equals(converter.Convert([1234.5, "N2"], typeof(string), null!, french), 1234.5.ToString("N2", french)),
      "Numeric format did not use the binding culture.");
    Check(Equals(converter.Convert([42, null!], typeof(string), null!, french), 42.ToString(french)),
      "Null format did not use default formatting.");
    Check(Equals(converter.Convert([null!, null!], typeof(string), null!, french), string.Empty),
      "Null value did not display as an empty string.");
    var date = Find(model, "FormattedDate");
    Check(Descendants<TextBlock>(grid).Any(x => ReferenceEquals(x.DataContext, date) && x.Text == "2024-01-02"),
      "Read-only date format was not applied.");

    var flag = Find(model, "IsEnabled");
    var checkBox = Descendants<CheckBox>(grid).FirstOrDefault(x => ReferenceEquals(x.DataContext, flag));
    Check(checkBox != null, "The Boolean editor was not rendered.");
    checkBox!.IsChecked = false;
    checkBox.GetBindingExpression(CheckBox.IsCheckedProperty)!.UpdateSource();
    Check(Equals(flag.Value, false), "Boolean edit was not committed.");

    var enumProperty = Find(model, "DisplayMode");
    var combo = Descendants<ComboBox>(grid).FirstOrDefault(x => ReferenceEquals(x.DataContext, enumProperty));
    Check(combo != null && combo.Items.Count == 3, "Enum options were not rendered.");
    combo!.SelectedItem = "Detailed";
    combo.GetBindingExpression(ComboBox.TextProperty)!.UpdateSource();
    Check(Equals(enumProperty.Value, "Detailed"), "Enum selection was not committed.");

    CheckComposite(window, grid, Find(model, "Address"));

    model.ChangeValues();
    Check(Equals(flag.Value, true), "Programmatic Boolean update failed.");
    Check(textBox.Text == (string)stringProperty.Value, "Programmatic string update did not reach the editor.");

    var count = model.Properties.Count;
    model.Add();
    Check(model.Properties.Count == count + 1 && grid.Items.Count == count + 1, "Adding a row failed.");
    model.Remove((SampleProperty)model.Properties.Last());
    Check(model.Properties.Count == count && grid.Items.Count == count, "Removing a row failed.");
    model.ToggleLoading();
    Check(model.Properties.IsLoading, "Loading state did not turn on.");
    model.ToggleLoading();
    Check(!model.Properties.IsLoading, "Loading state did not turn off.");
    model.Reset();
    Check(model.Properties.Count == count && Equals(Find(model, "SignedInt32").Value, -123), "Reset failed.");
  }

  private static SampleProperty Find(SampleViewModel model, string name) =>
      model.Properties.OfType<SampleProperty>().Single(x => x.Name == name);

  private static void CheckComposite(MainWindow window, PropertyGrid grid, SampleProperty address)
  {
    var toggle = Descendants<ToggleButton>(grid).Single(x => ReferenceEquals(x.DataContext, address));
    var row = (DataGridRow)grid.ItemContainerGenerator.ContainerFromItem(address);
    var nameCell = Ancestor<DataGridCell>(toggle);
    Check(nameCell?.Column == grid.NameColumn && toggle.IsVisible, "Triangle is not in the name column.");
    var arrow = Descendants<System.Windows.Shapes.Path>(toggle).Single();
    Check(arrow.Data.Bounds.Height > arrow.Data.Bounds.Width, "Collapsed arrow should point right.");
    Check(row.DetailsVisibility != Visibility.Visible, "Composite started expanded.");
    var toggleProvider = (IToggleProvider)new ToggleButtonAutomationPeer(toggle);
    toggleProvider.Toggle();
    window.UpdateLayout();
    Check(row.DetailsVisibility == Visibility.Visible, "Composite did not expand.");
    Check(arrow.Data.Bounds.Width > arrow.Data.Bounds.Height, "Expanded arrow should point down.");
    var childGrid = Descendants<PropertyGrid>(row).Single();
    Check(childGrid.Items.Count == address.SubProperties!.Length, "Composite children are missing.");
    var street = address.SubProperties.Single(x => x.Name == "Street");
    var streetRow = (DataGridRow)childGrid.ItemContainerGenerator.ContainerFromItem(street);
    var streetName = Descendants<DataGridCell>(streetRow).Single(x => x.Column == childGrid.NameColumn);
    var leafToggle = Descendants<ToggleButton>(streetName).Single();
    Check(!leafToggle.IsVisible, "A leaf property displayed an expansion triangle.");
    var rootX = nameCell!.TranslatePoint(new Point(0, 0), window).X;
    var childX = streetName.TranslatePoint(new Point(0, 0), window).X;
    Check(childX > rootX + 10, "Child name is not indented.");
    var rootValue = Descendants<DataGridCell>(row).First(x => x.Column == grid.ValueColumn);
    var childValue = Descendants<DataGridCell>(streetRow).Single(x => x.Column == childGrid.ValueColumn);
    Check(Math.Abs(rootValue.TranslatePoint(new Point(0, 0), window).X - childValue.TranslatePoint(new Point(0, 0), window).X) < 2,
      "Child value column is not aligned with the root value column.");
    var editor = Descendants<TextBox>(childGrid).Single(x => ReferenceEquals(x.DataContext, street));
    var rootString = Descendants<TextBox>(grid).Single(x => ReferenceEquals(x.DataContext, Find(window.Model, "DisplayName")));
    CheckEditorWidth(rootString, editor, "String");
    var editorRight = editor.TranslatePoint(new Point(editor.ActualWidth, 0), childGrid).X;
    Check(editorRight <= childGrid.ActualWidth + 2, $"Child editor is clipped: right {editorRight}, grid width {childGrid.ActualWidth}.");
    var rootNumber = Descendants<TextBox>(grid).Single(x => ReferenceEquals(x.DataContext, Find(window.Model, "SignedInt32")));
    var childNumber = Descendants<TextBox>(childGrid).Single(x => ReferenceEquals(x.DataContext, address.SubProperties.Single(p => p.Name == "HouseNumber")));
    CheckEditorWidth(rootNumber, childNumber, "Int32");
    Check(childNumber.Text == "0042", "Nested numeric format was not applied.");
    var rootEnum = Descendants<ComboBox>(grid).Single(x => ReferenceEquals(x.DataContext, Find(window.Model, "DisplayMode")));
    var childEnum = Descendants<ComboBox>(childGrid).Single(x => ReferenceEquals(x.DataContext, address.SubProperties.Single(p => p.Name == "AddressMode")));
    CheckEditorWidth(rootEnum, childEnum, "Enum");
    editor.Text = "Changed street";
    editor.GetMultiBindingExpression(TextBox.TextProperty)!.UpdateSource();
    Check(Equals(street.Value, "Changed street"), "Child edit was not committed.");
    var country = address.SubProperties.Single(x => x.Name == "Country");
    Check(!Descendants<TextBox>(childGrid).Any(x => ReferenceEquals(x.DataContext, country)),
      "Read-only child was editable.");

    var coordinates = address.SubProperties.Single(x => x.Name == "Coordinates");
    var nestedToggle = Descendants<ToggleButton>(childGrid).Single(x => ReferenceEquals(x.DataContext, coordinates));
    SendKey(nestedToggle, Key.Right);
    window.UpdateLayout();
    var nestedRow = (DataGridRow)childGrid.ItemContainerGenerator.ContainerFromItem(coordinates);
    Check(nestedRow.DetailsVisibility == Visibility.Visible, "Nested composite did not expand.");
    var nestedGrid = Descendants<PropertyGrid>(nestedRow).Single();
    Check(nestedGrid.Items.Count == 2, "Nested composite children are missing.");
    var latitude = coordinates.SubProperties!.Single(x => x.Name == "Latitude");
    var latitudeEditor = Descendants<TextBox>(nestedGrid).Single(x => ReferenceEquals(x.DataContext, latitude));
    CheckEditorWidth(rootString, latitudeEditor, "Nested string");
    var originalValueWidth = grid.ValueColumn!.Width;
    grid.ValueColumn.Width = new DataGridLength(180);
    window.UpdateLayout();
    Check(Math.Abs(rootString.ActualWidth - 180) < 5, "Root editor did not follow its value column.");
    CheckEditorWidth(rootString, editor, "Resized string");
    CheckEditorWidth(rootString, latitudeEditor, "Resized nested string");
    CheckEditorWidth(rootNumber, childNumber, "Resized Int32");
    CheckEditorWidth(rootEnum, childEnum, "Resized enum");
    grid.ValueColumn.Width = originalValueWidth;
    window.UpdateLayout();
    CheckEditorWidth(rootString, editor, "Restored string");
    CheckEditorWidth(rootString, latitudeEditor, "Restored nested string");
    latitudeEditor.Text = "50.0";
    latitudeEditor.GetMultiBindingExpression(TextBox.TextProperty)!.UpdateSource();
    Check(Equals(latitude.Value, "50.0"), "Nested child edit was not committed.");
    SendKey(nestedToggle, Key.Left);
    window.UpdateLayout();
    Check(nestedRow.DetailsVisibility != Visibility.Visible, "Left arrow did not collapse nested composite.");

    toggleProvider.Toggle();
    window.UpdateLayout();
    Check(row.DetailsVisibility != Visibility.Visible, "Composite did not collapse.");
    toggleProvider.Toggle();
    window.UpdateLayout();
    Check(row.DetailsVisibility == Visibility.Visible && Equals(street.Value, "Changed street"),
      "Re-expanding lost the child value.");
    var reopened = Descendants<TextBox>(row).Single(x => ReferenceEquals(x.DataContext, street));
    Check(reopened.Text == "Changed street", "Re-expanded editor did not show the saved value.");
    toggleProvider.Toggle();
    window.UpdateLayout();
  }

  private static MultiBindingExpression? GetMultiBindingExpression(this DependencyObject target, DependencyProperty property) =>
    BindingOperations.GetMultiBindingExpression(target, property);

  private static void CheckEditorWidth(FrameworkElement root, FrameworkElement child, string type)
  {
    Check(Math.Abs(root.ActualWidth - child.ActualWidth) < 2,
      $"{type} editor widths differ: root {root.ActualWidth}, child {child.ActualWidth}.");
  }

  private static void CheckNumberEditor(PropertyGrid grid, SampleViewModel model, string name,
      string valid, object expected, string overflow)
  {
    var property = Find(model, name);
    var editor = Descendants<TextBox>(grid).FirstOrDefault(x => ReferenceEquals(x.DataContext, property));
    Check(editor != null, $"The {name} editor was not rendered.");
    editor!.Text = valid;
    editor.GetMultiBindingExpression(TextBox.TextProperty)!.UpdateSource();
    Check(Equals(property.Value, expected), $"The {name} value was not committed.");
    editor.Text = overflow;
    editor.GetMultiBindingExpression(TextBox.TextProperty)!.UpdateSource();
    Check(Equals(property.Value, expected) && Validation.GetHasError(editor),
        $"The {name} overflow was not rejected.");
  }

  private static void SendKey(UIElement element, Key key)
  {
    var source = PresentationSource.FromVisual(element) ?? throw new InvalidOperationException("Element is not displayed.");
    var args = new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, key) { RoutedEvent = Keyboard.PreviewKeyDownEvent };
    element.RaiseEvent(args);
    Check(args.Handled, $"{key} was not handled by the composite row.");
  }

  private static T? Ancestor<T>(DependencyObject element) where T : DependencyObject
  {
    for (var current = VisualTreeHelper.GetParent(element); current != null; current = VisualTreeHelper.GetParent(current))
      if (current is T ancestor)
        return ancestor;
    return null;
  }

  private static IEnumerable<T> Descendants<T>(DependencyObject root) where T : DependencyObject
  {
    for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
    {
      var child = VisualTreeHelper.GetChild(root, i);
      if (child is T result)
        yield return result;
      foreach (var descendant in Descendants<T>(child))
        yield return descendant;
    }
  }

  private static void Check(bool condition, string message)
  {
    if (!condition)
      throw new InvalidOperationException(message);
  }
}
