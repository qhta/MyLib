using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Qhta.WPF.PropertyGrid.TestApp;

internal static class SmokeChecks
{
  public static void Run(MainWindow window)
  {
    var grid = (PropertyGrid)window.FindName("GridUnderTest");
    var model = window.Model;
    window.UpdateLayout();
    Check(grid.Items.Count == model.Properties.Count, "Grid did not display every sample.");
    Check(grid.Columns.Count == 2, "Grid must have name and value columns.");
    if (grid.NameColumn != null)
    { 
      Check(grid.NameColumn.ActualWidth > 0, "Name column was not sized.");

      foreach (SampleProperty property in model.Properties)
      {
        var suffix = property.Readonly || property.TypeName is "" or "DateTime"
            ? "Readonly" : property.TypeName;
        if (grid.TemplateSelector !=null)
        {
          var expected = grid.FindResource($"DataTemplate.Property.{suffix}ValueTemplate");
          var actual = grid.TemplateSelector.SelectTemplate(property, grid);
          Check(ReferenceEquals(expected, actual), $"Wrong template selected for {property.Name}.");
        }
      }
    }
    var stringProperty = Find(model, "DisplayName");
    var textBox = Descendants<TextBox>(grid).FirstOrDefault(x => ReferenceEquals(x.DataContext, stringProperty));
    Check(textBox != null, "The string editor was not rendered.");
    textBox!.Text = "Changed through the editor";
    textBox.GetBindingExpression(TextBox.TextProperty)!.UpdateSource();
    Check(Equals(stringProperty.Value, "Changed through the editor"), "String edit was not committed.");

    var intProperty = Find(model, "SignedInt32");
    var intEditor = Descendants<TextBox>(grid).FirstOrDefault(x => ReferenceEquals(x.DataContext, intProperty));
    Check(intEditor != null, "The integer editor was not rendered.");
    intEditor!.Text = "321";
    intEditor.GetBindingExpression(TextBox.TextProperty)!.UpdateSource();
    Check(Equals(intProperty.Value, 321), "Integer edit was not converted and committed.");
    intEditor.Text = "not a number";
    intEditor.GetBindingExpression(TextBox.TextProperty)!.UpdateSource();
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
          && x.GetBindingExpression(TextBlock.TextProperty)?.ParentBinding.Path.Path == "Value"
          && !string.IsNullOrEmpty(x.Text)), $"Read-only display was not rendered for {name}.");
      Check(!Descendants<TextBox>(grid).Any(x => ReferenceEquals(x.DataContext, property)),
          $"An editable text box was rendered for {name}.");
    }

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

  private static void CheckNumberEditor(PropertyGrid grid, SampleViewModel model, string name,
      string valid, object expected, string overflow)
  {
    var property = Find(model, name);
    var editor = Descendants<TextBox>(grid).FirstOrDefault(x => ReferenceEquals(x.DataContext, property));
    Check(editor != null, $"The {name} editor was not rendered.");
    editor!.Text = valid;
    editor.GetBindingExpression(TextBox.TextProperty)!.UpdateSource();
    Check(Equals(property.Value, expected), $"The {name} value was not committed.");
    editor.Text = overflow;
    editor.GetBindingExpression(TextBox.TextProperty)!.UpdateSource();
    Check(Equals(property.Value, expected) && Validation.GetHasError(editor),
        $"The {name} overflow was not rejected.");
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
