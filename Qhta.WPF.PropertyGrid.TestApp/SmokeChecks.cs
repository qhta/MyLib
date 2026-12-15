using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Qhta.WPF.PropertyGrid.TestApp;

internal static class SmokeChecks
{
  public static void CheckLocalization(MainWindow window)
  {
    var polish = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "pl";
    var reset = polish ? "Przywróć wartość domyślną" : "Reset to default value";
    var isDefault = polish ? "To jest wartość domyślna" : "It is default value";
    var readOnly = polish ? "Właściwość tylko do odczytu" : "Property is read-only";
    var expand = polish ? "Rozwiń lub zwiń" : "Expand or collapse";
    var grid = (PropertyGrid)window.FindName("GridUnderTest");
    window.UpdateLayout();
    Check(Equals(grid.NameColumn!.Header, polish ? "Nazwa" : "Name") &&
      Equals(grid.ValueColumn!.Header, polish ? "Wartość" : "Value") &&
      Equals(grid.DefaultValueColumn!.Header, polish ? "Domyślna" : "Default"), "Column headers are not localized.");
    Check(PropertyGrid.ResetToDefaultValueCommand.Text == reset, "Reset command text is not localized.");
    grid.EnableDefaultValue = true;
    window.UpdateLayout();
    var number = Find(window.Model, "SignedInt32");
    var button = Descendants<Button>(grid).Single(item => ReferenceEquals(item.DataContext, number));
    Check(Equals(button.ToolTip, reset) && System.Windows.Automation.AutomationProperties.GetName(button) == reset,
      "Reset tooltip or accessible name is not localized.");
    number.Value = number.DefaultValue;
    Check(Equals(button.ToolTip, isDefault), "Default tooltip is not localized.");
    var readOnlyProperty = Find(window.Model, "ReadOnlyText");
    var readOnlyButton = Descendants<Button>(grid).Single(item => ReferenceEquals(item.DataContext, readOnlyProperty));
    Check(Equals(readOnlyButton.ToolTip, readOnly), "Read-only tooltip is not localized.");
    var address = Find(window.Model, "Address");
    var expander = Descendants<ToggleButton>(grid).Single(item => ReferenceEquals(item.DataContext, address));
    Check(Equals(expander.ToolTip, expand), "Expand tooltip is not localized.");
    try
    {
      readOnlyProperty.Value = "test";
      throw new InvalidOperationException("Read-only assignment unexpectedly succeeded.");
    }
    catch (InvalidOperationException exception) when (exception.Message ==
      (polish ? "ReadOnlyText jest tylko do odczytu." : "ReadOnlyText is read-only.")) { }
    var enumProperty = Find(window.Model, "DisplayMode");
    try
    {
      enumProperty.Value = "not allowed";
      throw new InvalidOperationException("Invalid option unexpectedly succeeded.");
    }
    catch (ArgumentException exception)
    {
      var expected = polish ? "Wybierz jedną z wartości: Normal, Detailed, Compact." : "Choose one of: Normal, Detailed, Compact.";
      Check(exception.Message == expected, "Enum validation error is not localized.");
      Check(window.Model.Log[0].Contains(polish ? "Odrzucono DisplayMode:" : "Rejected DisplayMode:"),
        "Rejected-value log message is not localized.");
    }
    if (polish)
      Check(typeof(PropertyGrid).Assembly.GetSatelliteAssembly(CultureInfo.GetCultureInfo("pl")).GetName().CultureName == "pl",
        "Polish satellite assembly was not loaded.");
  }

  public static void Run(MainWindow window)
  {
    var grid = (PropertyGrid?)window.FindName("GridUnderTest");
    var model = window.Model;
    window.UpdateLayout();
    if (grid==null)
      throw new InvalidOperationException("Grid was not found.");
    Check(grid.Items.Count == model.Properties.Count, "Grid did not display every sample.");
    Check(grid.Columns.Count == 3 && grid.DefaultValueColumn?.Visibility == Visibility.Collapsed,
      "The default value column should initially be hidden.");
    CheckDefaultValues(window, grid, model);
    var originalOrder = model.Properties.ToArray();
    var sortingButton = (Button?)window.FindName("ToggleSortableButton");
    Check(sortingButton != null, "The sorting toggle button was not found.");
    sortingButton!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    window.UpdateLayout();
    Check(model.IsSortable && grid.IsSortable, "The sorting button did not enable sorting.");
    var sortedNames = grid.Items.Cast<IPropertyViewModel>().Select(property => property.DisplayName).ToArray();
    Check(sortedNames.SequenceEqual(sortedNames.OrderBy(name => name, StringComparer.CurrentCulture)),
      "Properties were not sorted alphabetically by display name.");
    Check(model.Properties.SequenceEqual(originalOrder), "Sorting changed the collection's original order.");
    sortingButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    window.UpdateLayout();
    Check(!model.IsSortable && !grid.IsSortable, "The sorting button did not disable sorting.");
    Check(grid.Items.Cast<IPropertyViewModel>().SequenceEqual(originalOrder), "Disabling sorting did not restore the original order.");
    CheckCategoryFiltering(window, grid, model, originalOrder, sortingButton);
    CheckUnits(window, grid, model);
    CheckNumericWidths(window, grid, model);
    if (grid.NameColumn != null)
    { 
      Check(grid.NameColumn.ActualWidth > 0, "Name column was not sized.");

      foreach (var property in model.Properties)
      {
        var typeName = property.IsEnum ? "Enum" : property.ValueType == typeof(DateTime) ? "Datetime" :
          property.ValueType == typeof(uint) ? "Uint32" : property.ValueType == typeof(ushort) ? "Uint16" :
          property.ValueType.Name;
        var hasTemplate = typeName is "String" or "Datetime" or "Enum" or "Int32" or "Uint32" or
          "Int16" or "Uint16" or "Byte" or "Boolean" or "Guid";
        var suffix = property.IsComposite ? "Composite" : property.Readonly || !hasTemplate ? "Readonly" : typeName;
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
    Check(intEditor.Focus(), "Integer editor could not receive focus.");
    intEditor.Text = "not a number";
    Check(textBox.Focus(), "Could not leave the integer editor.");
    window.UpdateLayout();
    Check(Equals(intProperty.Value, 321), "Invalid input changed the integer value.");
    CheckVisualError(window, intEditor);
    var setterException = Validation.GetErrors(intEditor)[0].Exception;
    Check(setterException?.ToString().Contains("not a number") == true ||
      Validation.GetErrors(intEditor)[0].ErrorContent.ToString()!.Contains("not a number"),
      "The validation error does not describe the rejected value.");
    intEditor.Text = "322";
    intEditor.GetMultiBindingExpression(TextBox.TextProperty)!.UpdateSource();
    window.UpdateLayout();
    Check(Equals(intProperty.Value, 322) && !Validation.GetHasError(intEditor) && intEditor.ToolTip == null,
      "Correcting input did not clear the validation error.");
    Check(System.Windows.Documents.AdornerLayer.GetAdornerLayer(intEditor)?.GetAdorners(intEditor) == null,
      "Validation adorner remained after correction.");

    CheckNumberEditor(grid, model, "UnsignedInt32", "123", (uint)123, "4294967296");
    CheckNumberEditor(grid, model, "SignedInt16", "-123", (short)-123, "-32769");
    CheckNumberEditor(grid, model, "UnsignedInt16", "123", (ushort)123, "65536");
    CheckNumberEditor(grid, model, "ByteValue", "123", (byte)123, "256");

    var guidProperty = Find(model, "GuidValue");
    var guidEditor = Descendants<TextBox>(grid).Single(x => ReferenceEquals(x.DataContext, guidProperty));
    Check(guidEditor.Text == Guid.Empty.ToString("B"), "GUID format was not applied.");
    guidEditor.GetMultiBindingExpression(TextBox.TextProperty)!.UpdateSource();
    Check(Equals(guidProperty.Value, Guid.Empty) && !Validation.GetHasError(guidEditor), "Unchanged GUID did not round-trip.");
    var guidValue = Guid.Parse("12345678-1234-5678-90ab-1234567890ab");
    guidEditor.Text = guidValue.ToString("D");
    guidEditor.GetMultiBindingExpression(TextBox.TextProperty)!.UpdateSource();
    Check(Equals(guidProperty.Value, guidValue), "GUID edit was not committed.");
    guidEditor.Text = "invalid GUID";
    guidEditor.GetMultiBindingExpression(TextBox.TextProperty)!.UpdateSource();
    Check(Equals(guidProperty.Value, guidValue), "Invalid GUID changed the value.");
    CheckVisualError(window, guidEditor);
    guidEditor.Text = guidValue.ToString("B");
    guidEditor.GetMultiBindingExpression(TextBox.TextProperty)!.UpdateSource();
    Check(!Validation.GetHasError(guidEditor), "Correcting the GUID did not clear the validation error.");
    guidProperty.Value = Guid.Empty;
    Check(guidEditor.Text == Guid.Empty.ToString("B"), "Programmatic GUID assignment was not displayed.");

    foreach (var name in new[] { "ReadOnlyText", "ReadOnlyNumber", "ReadOnlyDate", "ReadOnlyGuid", "UnsupportedTypeFallback" })
    {
      var property = Find(model, name);
      Check(Descendants<TextBlock>(grid).Any(x => ReferenceEquals(x.DataContext, property)
          && x.GetMultiBindingExpression(TextBlock.TextProperty) != null
          && !string.IsNullOrEmpty(x.Text)), $"Read-only display was not rendered for {name}.");
      Check(!Descendants<TextBox>(grid).Any(x => ReferenceEquals(x.DataContext, property)),
          $"An editable text box was rendered for {name}.");
    }

    var formatted = Find(model, "FormattedNumber");
    Check(formatted.Format == "X4" && stringProperty.Format == null, "Format values are incorrect.");
    var formattedEditor = Descendants<TextBox>(grid).Single(x => ReferenceEquals(x.DataContext, formatted));
    Check(formattedEditor.Text == "002A", "Editable hexadecimal format was not applied.");
    formattedEditor.GetMultiBindingExpression(TextBox.TextProperty)!.UpdateSource();
    Check(Equals(formatted.Value, 42) && !Validation.GetHasError(formattedEditor), "Unchanged hexadecimal input did not round-trip.");
    formattedEditor.Text = "0017";
    formattedEditor.GetMultiBindingExpression(TextBox.TextProperty)!.UpdateSource();
    Check(Equals(formatted.Value, 0x17), "Digit-only hexadecimal edit was not committed.");
    formattedEditor.Text = "01af";
    formattedEditor.GetMultiBindingExpression(TextBox.TextProperty)!.UpdateSource();
    Check(Equals(formatted.Value, 0x1AF), "Hexadecimal edit was not committed.");
    formatted.Value = 0x12345;
    Check(formattedEditor.Text == "12345", "Hexadecimal format truncated a value wider than four digits.");
    formattedEditor.Text = "100000000";
    formattedEditor.GetMultiBindingExpression(TextBox.TextProperty)!.UpdateSource();
    Check(Equals(formatted.Value, 0x12345) && Validation.GetHasError(formattedEditor), "Overflowing hexadecimal input was not rejected.");
    formattedEditor.Text = "invalid";
    formattedEditor.GetMultiBindingExpression(TextBox.TextProperty)!.UpdateSource();
    Check(Equals(formatted.Value, 0x12345) && Validation.GetHasError(formattedEditor), "Invalid hexadecimal input was not rejected.");
    formattedEditor.Text = "9";
    formattedEditor.GetMultiBindingExpression(TextBox.TextProperty)!.UpdateSource();
    Check(Equals(formatted.Value, 9) && !Validation.GetHasError(formattedEditor),
      "Correcting the hexadecimal-format edit did not clear the error.");
    formattedEditor.GetMultiBindingExpression(TextBox.TextProperty)!.UpdateTarget();
    Check(formattedEditor.Text == "0009", "Corrected hexadecimal value was not formatted.");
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
    var dateEditor = Descendants<TextBox>(grid).Single(x => ReferenceEquals(x.DataContext, date));
    Check(dateEditor.Text == "2024-01-02", "Editable date format was not applied.");
    dateEditor.GetMultiBindingExpression(TextBox.TextProperty)!.UpdateSource();
    Check(Equals(date.Value, new DateTime(2024, 1, 2)) && !Validation.GetHasError(dateEditor), "Unchanged date did not round-trip.");
    Check(dateEditor.Focus(), "Date editor could not receive focus.");
    dateEditor.Text = "2024-02-29";
    Check(textBox.Focus(), "Could not leave the date editor.");
    Check(Equals(date.Value, new DateTime(2024, 2, 29)), "Date edit was not committed on lost focus.");
    dateEditor.Text = "2023-02-29";
    dateEditor.GetMultiBindingExpression(TextBox.TextProperty)!.UpdateSource();
    Check(Equals(date.Value, new DateTime(2024, 2, 29)), "Invalid date changed the value.");
    CheckVisualError(window, dateEditor);
    dateEditor.Text = "2025-03-01";
    dateEditor.GetMultiBindingExpression(TextBox.TextProperty)!.UpdateSource();
    Check(Equals(date.Value, new DateTime(2025, 3, 1)) && !Validation.GetHasError(dateEditor), "Correcting the date did not clear the error.");
    date.Value = new DateTime(2026, 12, 31);
    Check(dateEditor.Text == "2026-12-31", "Programmatic date update was not formatted.");
    var readOnlyDate = Find(model, "ReadOnlyDate");
    Check(Descendants<TextBlock>(grid).Any(x => ReferenceEquals(x.DataContext, readOnlyDate) && x.Text == "2024-01-02"),
      "Read-only date format was not applied.");

    var flag = Find(model, "IsEnabled");
    var checkBox = Descendants<CheckBox>(grid).FirstOrDefault(x => ReferenceEquals(x.DataContext, flag));
    Check(checkBox != null, "The Boolean editor was not rendered.");
    checkBox!.IsChecked = false;
    checkBox.GetBindingExpression(CheckBox.IsCheckedProperty)!.UpdateSource();
    Check(Equals(flag.Value, false), "Boolean edit was not committed.");

    var rejectingFlag = new RejectingBooleanProperty();
    model.Properties.Add(rejectingFlag);
    window.UpdateLayout();
    var rejectingCheckBox = Descendants<CheckBox>(grid).Single(x => ReferenceEquals(x.DataContext, rejectingFlag));
    rejectingCheckBox.IsChecked = true;
    CheckVisualError(window, rejectingCheckBox);
    rejectingCheckBox.IsChecked = false;
    window.UpdateLayout();
    Check(!Validation.GetHasError(rejectingCheckBox), "Boolean validation error did not clear.");
    model.Properties.Remove(rejectingFlag);

    var enumProperty = Find(model, "DisplayMode");
    var combo = Descendants<ComboBox>(grid).FirstOrDefault(x => ReferenceEquals(x.DataContext, enumProperty));
    Check(combo != null && combo.Items.Count == 3, "Enum options were not rendered.");
    combo!.SelectedItem = "Detailed";
    combo.GetBindingExpression(ComboBox.TextProperty)!.UpdateSource();
    Check(Equals(enumProperty.Value, "Detailed"), "Enum selection was not committed.");

    var rejectingEnum = new RejectingEnumProperty();
    model.Properties.Add(rejectingEnum);
    window.UpdateLayout();
    var rejectingCombo = Descendants<ComboBox>(grid).Single(x => ReferenceEquals(x.DataContext, rejectingEnum));
    rejectingCombo.SelectedItem = "Rejected";
    CheckVisualError(window, rejectingCombo);
    rejectingCombo.SelectedItem = "Allowed";
    window.UpdateLayout();
    Check(!Validation.GetHasError(rejectingCombo), "Enum validation error did not clear.");
    model.Properties.Remove(rejectingEnum);

    CheckComposite(window, grid, Find(model, "Address"));

    model.ChangeValues();
    Check(Equals(flag.Value, true), "Programmatic Boolean update failed.");
    Check(textBox.Text == (string?)stringProperty.Value, "Programmatic string update did not reach the editor.");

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

  private static void CheckDefaultValues(MainWindow window, PropertyGrid grid, SampleViewModel model)
  {
    var toggle = (Button?)window.FindName("ToggleDefaultsButton");
    Check(toggle != null, "The default value toggle button was not found.");
    toggle!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    window.UpdateLayout();
    var layoutFrame = new DispatcherFrame();
    window.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() => layoutFrame.Continue = false));
    Dispatcher.PushFrame(layoutFrame);
    window.UpdateLayout();
    Check(grid.EnableDefaultValue && grid.DefaultValueColumn?.Visibility == Visibility.Visible,
      "Enabling defaults did not show the reset column.");
    Check(grid.DefaultValueColumn!.Width.UnitType == DataGridLengthUnitType.SizeToCells,
      "The reset column should size to its cells.");

    var number = Find(model, "SignedInt32");
    var numberButton = Descendants<Button>(grid).Single(button => ReferenceEquals(button.DataContext, number));
    Check(numberButton.IsVisible && numberButton.IsEnabled, "The numeric reset button is missing.");
    Check(Equals(numberButton.ToolTip, "Reset to default value"), "Enabled reset tooltip is incorrect.");
    var resetCell = Ancestor<DataGridCell>(numberButton);
    Check(resetCell != null && numberButton.TranslatePoint(new Point(0, 0), resetCell).X >= 0 &&
      numberButton.TranslatePoint(new Point(numberButton.ActualWidth, 0), resetCell).X <= resetCell.ActualWidth &&
      Math.Abs(numberButton.ActualWidth - numberButton.Width) < 0.01,
      $"The reset button does not fit: column={grid.DefaultValueColumn.ActualWidth}, cell={resetCell?.ActualWidth}, button={numberButton.ActualWidth}, requested={numberButton.Width}, desired={resetCell?.DesiredSize.Width}.");
    Check(Math.Abs(grid.DefaultValueColumn.ActualWidth - resetCell!.DesiredSize.Width) < 0.01,
      "The reset column is wider than its cell requires.");
    Check(numberButton.ActualWidth <= 16 && numberButton.ActualHeight <= 16, "The reset button is not a small rectangle.");
    Check(Equals(numberButton.Background, Brushes.Transparent) && Equals(ResetIndicator(numberButton).Background, Brushes.Black),
      "A non-default value must display a black indicator on a transparent button.");
    Check(numberButton.Focus(), "The reset button could not receive focus.");
    grid.SelectedItem = number;
    window.UpdateLayout();
    Check(numberButton.IsKeyboardFocused && Equals(numberButton.Background, Brushes.Transparent) &&
      Equals(ResetIndicator(numberButton).Background, Brushes.Black), "Focus changed the reset button background or indicator.");
    Check(resetCell.IsSelected && Equals(resetCell.Background, Brushes.Transparent),
      $"The selected reset cell background is not transparent: {resetCell.Background}.");
    var cellBackground = (Border)resetCell.Template.FindName("CellBackground", resetCell);
    Check(Equals(cellBackground.Background, Brushes.Transparent), "The selected reset cell's rendered background is not transparent.");
    Check(toggle.Focus(), "Could not move focus away from the reset cell.");
    window.UpdateLayout();
    Check(resetCell.IsSelected && Equals(resetCell.Background, Brushes.Transparent) && Equals(cellBackground.Background, Brushes.Transparent),
      "The inactive selected reset cell background is not transparent.");
    grid.SelectedItem = null;
    number.Value = 7;
    InvokeButton(numberButton);
    Check(Equals(number.Value, 42) && Equals(numberButton.Background, Brushes.Transparent) &&
      Equals(ResetIndicator(numberButton).Background, Brushes.White),
      "Reset did not set the numeric default and turn the indicator white.");
    Check(numberButton.Focus(), "The reset button could not receive focus after resetting.");
    window.UpdateLayout();
    Check(numberButton.IsKeyboardFocused && Equals(numberButton.Background, Brushes.Transparent) &&
      Equals(ResetIndicator(numberButton).Background, Brushes.White), "Focus changed the default indicator or button background.");
    Check(Equals(numberButton.ToolTip, "It is default value"), "Reset did not update the default-value tooltip.");
    var defaultNotifications = 0;
    number.PropertyChanged += (_, e) =>
    {
      if (e.PropertyName == nameof(IPropertyViewModel.DefaultValue))
        defaultNotifications++;
    };
    number.DefaultValue = 0;
    Check(Equals(ResetIndicator(numberButton).Background, Brushes.Black) && Equals(numberButton.ToolTip, "Reset to default value"),
      "Changing the default did not update the button indicator and tooltip.");
    InvokeButton(numberButton);
    Check(Equals(number.Value, 0) && defaultNotifications == 1 && Equals(ResetIndicator(numberButton).Background, Brushes.White),
      "Changed default was not notified or applied.");
    number.DefaultValue = 42;
    number.Value = 42;
    Check(Equals(ResetIndicator(numberButton).Background, Brushes.White) && Equals(numberButton.ToolTip, "It is default value"),
      "A programmatic value change did not update the default indicator and tooltip.");
    number.Value = -123;
    Check(Equals(ResetIndicator(numberButton).Background, Brushes.Black) && Equals(numberButton.ToolTip, "Reset to default value"),
      "A programmatic value change did not update the reset indicator and tooltip.");

    var guid = Find(model, "GuidValue");
    guid.Value = Guid.Parse("12345678-1234-5678-90ab-1234567890ab");
    var guidButton = Descendants<Button>(grid).Single(button => ReferenceEquals(button.DataContext, guid));
    InvokeButton(guidButton);
    Check(Equals(guid.Value, Guid.Empty) && Equals(ResetIndicator(guidButton).Background, Brushes.White),
      "Reset did not apply the GUID default.");

    var absent = Find(model, "NullString");
    var absentButton = Descendants<Button>(grid).Single(button => ReferenceEquals(button.DataContext, absent));
    Check(!absent.HasDefaultValue && !absentButton.IsVisible, "A missing default displayed a reset button.");
    var text = Find(model, "DisplayName");
    var textButton = Descendants<Button>(grid).Single(button => ReferenceEquals(button.DataContext, text));
    Check(Equals(ResetIndicator(textButton).Background, Brushes.Black), "A non-null value must differ from a null default.");
    InvokeButton(textButton);
    Check(text.Value == null && Equals(ResetIndicator(textButton).Background, Brushes.White) && Equals(textButton.ToolTip, "It is default value"),
      "Reset did not apply a null default or update the tooltip.");
    text.Value = "Sample object";
    Check(Equals(ResetIndicator(textButton).Background, Brushes.Black) && Equals(textButton.ToolTip, "Reset to default value"),
      "Changing a null default value did not update the button.");
    text.HasDefaultValue = false;
    window.UpdateLayout();
    Check(!textButton.IsVisible, "A property without a default displayed a reset button.");
    text.HasDefaultValue = true;
    window.UpdateLayout();
    Check(textButton.IsVisible, "A newly available default did not show a reset button.");
    var readOnly = Find(model, "ReadOnlyText");
    var readOnlyButton = Descendants<Button>(grid).Single(button => ReferenceEquals(button.DataContext, readOnly));
    Check(readOnlyButton.IsVisible && !readOnlyButton.IsEnabled &&
      Equals(readOnlyButton.Background, Brushes.Transparent) && Equals(ResetIndicator(readOnlyButton).Background, Brushes.Black),
      "Read-only properties must show their value state without being resettable.");
    Check(Equals(readOnlyButton.ToolTip, "Property is read-only") && ToolTipService.GetShowOnDisabled(readOnlyButton),
      "Read-only reset tooltip is incorrect or unavailable.");
    readOnly.DefaultValue = readOnly.Value;
    Check(Equals(readOnlyButton.ToolTip, "It is default value"), "Read-only default tooltip is incorrect.");
    readOnly.DefaultValue = "Default";

    var rejecting = new RejectingBooleanProperty { HasDefaultValue = true, DefaultValue = true };
    model.Properties.Add(rejecting);
    window.UpdateLayout();
    var rejectingButton = Descendants<Button>(grid).Single(button => ReferenceEquals(button.DataContext, rejecting));
    InvokeButton(rejectingButton);
    CheckVisualError(window, rejectingButton);
    Check(Equals(rejecting.Value, false) && Equals(ResetIndicator(rejectingButton).Background, Brushes.Black),
      "A rejected default changed the value or its indicator.");
    rejecting.DefaultValue = false;
    InvokeButton(rejectingButton);
    window.UpdateLayout();
    Check(!Validation.GetHasError(rejectingButton), "A successful reset did not clear the validation error.");
    Check(Equals(rejectingButton.ToolTip, "It is default value"), "Default tooltip did not return after validation cleared.");
    model.Properties.Remove(rejecting);

    toggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    window.UpdateLayout();
    Check(!grid.EnableDefaultValue && grid.DefaultValueColumn?.Visibility == Visibility.Collapsed,
      "Disabling defaults did not hide the reset column.");
  }

  private static void CheckCategoryFiltering(MainWindow window, PropertyGrid grid, SampleViewModel model,
      IPropertyViewModel[] originalOrder, Button sortingButton)
  {
    var selector = (ComboBox?)window.FindName("CategorySelector");
    Check(selector != null, "The category selector was not found.");
    var expected = new[]
    {
      new[] { "SignedInt32", "UnsignedInt32", "SignedInt16", "UnsignedInt16", "ByteValue", "ReadOnlyNumber", "FormattedNumber" },
      new[] { "DisplayName", "EmptyString", "NullString", "DisplayMode", "ReadOnlyText", "VeryLongDisplayNameForMeasuringNameColumnWidth" },
      new[] { "IsEnabled", "DisabledFlag", "DisplayMode", "FormattedDate", "ReadOnlyDate", "GuidValue", "ReadOnlyGuid", "UnsupportedTypeFallback", "Address" }
    };
    for (var index = 1; index <= expected.Length; index++)
    {
      selector!.SelectedIndex = index;
      window.UpdateLayout();
      Check(grid.Items.Cast<IPropertyViewModel>().Select(property => property.Name).SequenceEqual(expected[index - 1]),
        $"Unexpected properties for category {model.CategoryFilter}.");
    }

    selector!.SelectedIndex = 1;
    sortingButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    var sorted = grid.Items.Cast<IPropertyViewModel>().Select(property => property.DisplayName).ToArray();
    Check(sorted.SequenceEqual(sorted.OrderBy(name => name, StringComparer.CurrentCulture)),
      "Sorting did not work with the category filter.");
    sortingButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    Check(grid.Items.Cast<IPropertyViewModel>().Select(property => property.Name).SequenceEqual(expected[0]),
      "Disabling sorting did not restore filtered original order.");

    var added = new SampleProperty("AddedCategoryTest", "value", typeof(string), model.WriteLog)
    {
      Category = "String, Number"
    };
    var uncategorized = new SampleProperty("UncategorizedTest", "value", typeof(string), model.WriteLog)
    {
      Category = ""
    };
    model.Properties.Add(added);
    model.Properties.Add(uncategorized);
    Check(grid.Items.Contains(added) && !grid.Items.Contains(uncategorized),
      "New properties were not filtered by their categories.");
    model.Properties.Remove(added);
    model.Properties.Remove(uncategorized);
    Check(!grid.Items.Contains(added), "Removing a filtered property did not update the view.");

    var changed = Find(model, "DisplayName");
    changed.Category = " Other, NUMBER ";
    var frame = new DispatcherFrame();
    window.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() => frame.Continue = false));
    Dispatcher.PushFrame(frame);
    Check(grid.Items.Contains(changed), "Changing a category did not update the filtered view.");
    changed.Category = "String";
    frame = new DispatcherFrame();
    window.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() => frame.Continue = false));
    Dispatcher.PushFrame(frame);
    Check(!grid.Items.Contains(changed), "Removing a matching category did not update the filtered view.");
    model.CategoryFilter = " Num ";
    Check(grid.Items.Count == 0, "A partial category name must not match.");
    model.CategoryFilter = " number ";
    Check(grid.Items.Cast<IPropertyViewModel>().Select(property => property.Name).SequenceEqual(expected[0]),
      "Category matching must ignore case and surrounding whitespace.");
    selector.SelectedIndex = 0;
    window.UpdateLayout();
    Check(model.CategoryFilter == null && grid.Items.Cast<IPropertyViewModel>().SequenceEqual(originalOrder),
      "Clearing the category filter did not restore all properties in original order.");
  }

  private static SampleProperty Find(SampleViewModel model, string name) =>
      model.Properties.OfType<SampleProperty>().Single(x => x.Name == name);

  private static void CheckUnits(MainWindow window, PropertyGrid grid, SampleViewModel model)
  {
    var number = Find(model, "SignedInt32");
    var unitNotifications = 0;
    var unitsNotifications = 0;
    var unitChanges = new List<(string? OldUnit, string? NewUnit)>();
    number.OnUnitChange += (_, e) => unitChanges.Add((e.OldUnit, e.NewUnit));
    number.PropertyChanged += (_, e) =>
    {
      if (e.PropertyName == nameof(IPropertyViewModel.Unit)) unitNotifications++;
      if (e.PropertyName == nameof(IPropertyViewModel.Units)) unitsNotifications++;
    };
    var selector = Descendants<ComboBox>(grid).Single(x => x.Name == "UnitSelector" && ReferenceEquals(x.DataContext, number));
    Check(selector.IsVisible && Equals(selector.SelectedItem, "m") && selector.Items.Count == 3, "Unit choices or selection are incorrect.");
    CheckNoSelectorBrackets(selector);
    var editor = Descendants<TextBox>(grid).Single(x => ReferenceEquals(x.DataContext, number));
    CheckUnitPosition(window, editor, selector, "Unit selector");
    var originalWidth = grid.ValueColumn!.Width;
    grid.ValueColumn.Width = new DataGridLength(320);
    window.UpdateLayout();
    CheckUnitPosition(window, editor, selector, "Unit selector after resize");
    grid.ValueColumn.Width = originalWidth;
    window.UpdateLayout();
    selector.SelectedItem = "cm";
    Check(number.Unit == "cm" && Equals(number.Value, -12300) && Equals(number.DefaultValue, 4200) && unitNotifications == 1 &&
      unitChanges.Count == 1 && unitChanges[0] == ("m", "cm") && editor.Text == "-12300",
      $"Unit selection result: unit={number.Unit}, value={number.Value}, notifications={unitNotifications}.");
    number.Unit = "mm";
    Check(Equals(selector.SelectedItem, "mm") && Equals(number.Value, -123000) && Equals(number.DefaultValue, 42000) &&
      unitNotifications == 2 && unitChanges.Count == 2 && unitChanges[1] == ("cm", "mm"),
      "Programmatic unit change did not convert the value and update the selector.");
    number.Unit = "mm";
    Check(unitChanges.Count == 2, "Assigning the current unit raised a unit-change event.");
    number.Units = ["mm", "km"];
    window.UpdateLayout();
    Check(number.Unit == "mm" && Equals(selector.SelectedItem, "mm"), "Replacing unit choices lost the current unit.");
    number.Units = ["m", "cm"];
    window.UpdateLayout();
    Check(number.Unit == "mm" && selector.SelectedItem == null, "Removing the selected choice changed the current unit.");
    number.Units = ["mm", "km"];
    window.UpdateLayout();
    Check(Equals(selector.SelectedItem, "mm"), "Restoring the selected choice did not update the selector.");

    foreach (var (name, expected) in new[] { ("UnsignedInt32", "bytes"), ("SignedInt16", "s"), ("FormattedNumber", "items") })
    {
      var property = Find(model, name);
      var text = Descendants<TextBlock>(grid).Single(x => x.Name == "UnitText" && ReferenceEquals(x.DataContext, property));
      Check(text.IsVisible && text.Text == $"[{expected}]", $"The unit text for {name} is incorrect.");
      var valueEditor = Descendants<TextBox>(grid).Single(x => ReferenceEquals(x.DataContext, property));
      CheckUnitPosition(window, valueEditor, text, $"{name} unit text");
    }
    var noUnit = Find(model, "UnsignedInt16");
    var noUnitText = Descendants<TextBlock>(grid).Single(x => x.Name == "UnitText" && ReferenceEquals(x.DataContext, noUnit));
    Check(!noUnitText.IsVisible, "A property without a unit displayed unit text.");
    var readOnly = Find(model, "ReadOnlyNumber");
    var readOnlySelector = Descendants<ComboBox>(grid).Single(x => x.Name == "UnitSelector" && ReferenceEquals(x.DataContext, readOnly));
    Check(readOnlySelector.IsVisible && !readOnlySelector.IsEnabled && Equals(readOnlySelector.SelectedItem, "kg"),
      "Read-only unit selection is incorrect.");
    var readOnlyValue = Descendants<TextBlock>(grid).Single(x => ReferenceEquals(x.DataContext, readOnly) &&
      x.GetMultiBindingExpression(TextBlock.TextProperty) != null);
    CheckNoSelectorBrackets(readOnlySelector);
    CheckUnitPosition(window, Ancestor<Border>(readOnlyValue)!, readOnlySelector, "Read-only unit selector");

    number.Units = ["mm"];
    window.UpdateLayout();
    var singleText = Descendants<TextBlock>(grid).Single(x => x.Name == "UnitText" && ReferenceEquals(x.DataContext, number));
    Check(singleText.IsVisible && singleText.Text == "[mm]" && number.Unit == "mm", "Changing to one unit lost the selected unit.");
    number.Units = [];
    window.UpdateLayout();
    singleText = Descendants<TextBlock>(grid).Single(x => x.Name == "UnitText" && ReferenceEquals(x.DataContext, number));
    Check(singleText.Text == "[mm]" && number.Unit == "mm", "Empty units did not retain the current unit.");
    number.Units = null;
    window.UpdateLayout();
    singleText = Descendants<TextBlock>(grid).Single(x => x.Name == "UnitText" && ReferenceEquals(x.DataContext, number));
    Check(singleText.Text == "[mm]" && number.Unit == "mm", "Null units did not retain the current unit.");
    number.Units = ["m", "cm", "mm"];
    window.UpdateLayout();
    selector = Descendants<ComboBox>(grid).Single(x => x.Name == "UnitSelector" && ReferenceEquals(x.DataContext, number));
    Check(Equals(selector.SelectedItem, "mm") && unitsNotifications == 7, "Restored unit choices did not select the current unit.");
    number.Value = 1;
    selector.SelectedItem = "m";
    window.UpdateLayout();
    Check(number.Unit == "mm" && Equals(number.Value, 1) && Equals(number.DefaultValue, 42000) && Validation.GetHasError(selector),
      "An inexact unit conversion did not preserve the unit and values or report a validation error.");
    selector.SelectedItem = "mm";
    window.UpdateLayout();
    Check(!Validation.GetHasError(selector), "Correcting the unit selection did not clear the validation error.");
    number.Value = -123000;
    number.Unit = "m";
    Check(Equals(number.Value, -123) && Equals(number.DefaultValue, 42), "Converting back to metres did not restore the values.");
    number.Value = int.MaxValue;
    selector.SelectedItem = "cm";
    window.UpdateLayout();
    Check(number.Unit == "m" && Equals(number.Value, int.MaxValue) && Equals(number.DefaultValue, 42) && Validation.GetHasError(selector),
      "An overflowing unit conversion did not preserve the unit and values or report a validation error.");
    selector.SelectedItem = "m";
    number.Value = -123;
    window.UpdateLayout();
    Check(!Validation.GetHasError(selector), "Correcting an overflowing unit selection did not clear the validation error.");

    var plain = new PropertyViewModel { Name = "Plain", ValueType = typeof(int), Value = 7 };
    plain.Unit = "m";
    Check(Equals(plain.Value, 7), "A unit change without a handler changed the value.");
    var calls = 0;
    plain.OnUnitChange += (sender, e) =>
    {
      calls++;
      Check(ReferenceEquals(sender, plain) && plain.Unit == "m" && e.OldUnit == "m" && e.NewUnit == null,
        "The unit-change event did not report the proposed null transition before committing it.");
    };
    plain.Unit = null;
    Check(calls == 1 && plain.Unit == null, "The null unit transition did not commit.");
  }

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
    grid.EnableDefaultValue = true;
    window.UpdateLayout();
    Check(childGrid.EnableDefaultValue && childGrid.DefaultValueColumn?.Visibility == Visibility.Visible,
      "Nested grids did not inherit the default column setting.");
    var childReset = Descendants<Button>(childGrid).Single(button => ReferenceEquals(button.DataContext, street));
    var rootReset = Descendants<Button>(grid).Single(button => ReferenceEquals(button.DataContext, Find(window.Model, "DisplayName")));
    Check(Math.Abs(rootReset.TranslatePoint(new Point(0, 0), window).X - childReset.TranslatePoint(new Point(0, 0), window).X) < 2,
      "Nested reset column is not aligned with the root reset column.");
    Check(Equals(ResetIndicator(childReset).Background, Brushes.Black), "Nested non-default value did not display black.");
    InvokeButton(childReset);
    Check(Equals(street.Value, "Default street") && Equals(ResetIndicator(childReset).Background, Brushes.White),
      "Nested reset did not set the default and display white.");
    ((SampleProperty)street).Value = "42 Sample Road";
    grid.EnableDefaultValue = false;
    window.UpdateLayout();
    Check(!childGrid.EnableDefaultValue && childGrid.DefaultValueColumn?.Visibility == Visibility.Collapsed,
      "Nested default columns did not hide.");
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
    var nestedUnit = Descendants<TextBlock>(childGrid).Single(x => x.Name == "UnitText" && ReferenceEquals(x.DataContext, childNumber.DataContext));
    Check(nestedUnit.IsVisible && nestedUnit.Text == "[no.]", "Nested unit was not displayed.");
    CheckUnitPosition(window, childNumber, nestedUnit, "Nested unit");
    childNumber.Text = "bad";
    childNumber.GetMultiBindingExpression(TextBox.TextProperty)!.UpdateSource();
    CheckVisualError(window, childNumber);
    childNumber.Text = "43";
    childNumber.GetMultiBindingExpression(TextBox.TextProperty)!.UpdateSource();
    window.UpdateLayout();
    Check(!Validation.GetHasError(childNumber), "Nested validation error did not clear.");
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

  private static void CheckVisualError(Window window, Control editor)
  {
    window.UpdateLayout();
    Check(Validation.GetHasError(editor), "Setter exception did not produce a validation error.");
    var message = Validation.GetErrors(editor)[0].ErrorContent?.ToString();
    Check(!string.IsNullOrWhiteSpace(message) && Equals(editor.ToolTip, message), "Validation tooltip is missing the error message.");
    var layer = System.Windows.Documents.AdornerLayer.GetAdornerLayer(editor);
    var adorners = layer?.GetAdorners(editor) ?? [];
    Check(adorners.SelectMany(Descendants<TextBlock>).Any(x => x.Text == message && x.IsVisible),
      "The validation message is not visually displayed.");
  }

  private sealed class RejectingBooleanProperty : PropertyViewModel
  {
    [SetsRequiredMembers]
    public RejectingBooleanProperty()
    {
      Name = "RejectingBoolean";
      ValueType = typeof(bool);
    }

    public override object? Value
    {
      get => false;
      set
      {
        if (value is true)
          throw new InvalidOperationException("True is not allowed.");
      }
    }
  }

  private sealed class RejectingEnumProperty : PropertyViewModel
  {
    [SetsRequiredMembers]
    public RejectingEnumProperty()
    {
      Name = "RejectingEnum";
      ValueType = typeof(string);
    }

    public override object? Value
    {
      get => "Allowed";
      set
      {
        if (Equals(value, "Rejected"))
          throw new InvalidOperationException("This option is not allowed.");
      }
    }
    public override string[] Enums => ["Allowed", "Rejected"];
  }

  private static void CheckNumericWidths(Window window, PropertyGrid grid, SampleViewModel model)
  {
    var cases = new (string Name, object Minimum, object Maximum)[]
    {
      ("ByteValue", byte.MinValue, byte.MaxValue),
      ("SignedInt16", short.MinValue, short.MaxValue),
      ("UnsignedInt16", ushort.MinValue, ushort.MaxValue),
      ("SignedInt32", int.MinValue, int.MaxValue),
      ("UnsignedInt32", uint.MinValue, uint.MaxValue)
    };
    var widths = new Dictionary<string, double>();
    foreach (var (name, minimum, maximum) in cases)
    {
      var property = Find(model, name);
      var original = property.Value;
      var editor = Descendants<TextBox>(grid).Single(x => ReferenceEquals(x.DataContext, property));
      foreach (var value in new[] { minimum, maximum })
      {
        property.Value = value;
        window.UpdateLayout();
        CheckNumericTextFits(editor, name);
      }
      widths[name] = editor.ActualWidth;
      property.Value = original;
    }
    Check(widths["ByteValue"] < widths["UnsignedInt16"] && widths["UnsignedInt16"] < widths["UnsignedInt32"] &&
      widths["SignedInt16"] > widths["UnsignedInt16"] && widths["SignedInt32"] > widths["UnsignedInt32"],
      "Numeric widths do not reflect the type's range and sign.");

    var readOnly = Find(model, "ReadOnlyNumber");
    var display = Descendants<TextBlock>(grid).Single(x => ReferenceEquals(x.DataContext, readOnly) &&
      x.GetMultiBindingExpression(TextBlock.TextProperty) != null);
    window.UpdateLayout();
    var typeface = new Typeface(display.FontFamily, display.FontStyle, display.FontWeight, display.FontStretch);
    double Measure(string text) => new FormattedText(text, display.Language.GetSpecificCulture(), display.FlowDirection,
      typeface, display.FontSize, Brushes.Black, VisualTreeHelper.GetDpi(display).PixelsPerDip).WidthIncludingTrailingWhitespace;
    Check(display.ActualWidth >= Measure(int.MinValue.ToString(display.Language.GetSpecificCulture())),
      "Read-only integer field is too narrow for its type's minimum value.");
    var numericConverter = new NumericEditorWidthConverter();
    var numericCases = new (Type Type, object Minimum, object Maximum)[]
    {
      (typeof(sbyte), sbyte.MinValue, sbyte.MaxValue), (typeof(byte), byte.MinValue, byte.MaxValue),
      (typeof(short), short.MinValue, short.MaxValue), (typeof(ushort), ushort.MinValue, ushort.MaxValue),
      (typeof(int?), int.MinValue, int.MaxValue), (typeof(uint), uint.MinValue, uint.MaxValue),
      (typeof(long), long.MinValue, long.MaxValue), (typeof(ulong), ulong.MinValue, ulong.MaxValue),
      (typeof(float), float.MinValue, float.MaxValue), (typeof(double), double.MinValue, double.MaxValue),
      (typeof(decimal), decimal.MinValue, decimal.MaxValue)
    };
    foreach (var (type, minimum, maximum) in numericCases)
    {
      var width = (double)numericConverter.Convert([type, display, display.Text], typeof(double), null!, CultureInfo.CurrentCulture);
      foreach (var value in new[] { minimum, maximum })
        Check(width >= Measure(((IFormattable)value).ToString(null, display.Language.GetSpecificCulture())),
          $"{type} numeric field is too narrow for {value}.");
    }
    Check(ReferenceEquals(numericConverter.Convert([typeof(string), display, display.Text], typeof(double), null!, CultureInfo.CurrentCulture),
      DependencyProperty.UnsetValue), "Non-numeric read-only fields should use automatic width.");
    var readOnlyFormat = readOnly.Format;
    readOnly.Format = "D25";
    window.UpdateLayout();
    Check(display.Text.Length == 25 && display.ActualWidth >= Measure(display.Text),
      "Long formatted read-only number is clipped.");
    readOnly.Format = readOnlyFormat;
    window.UpdateLayout();
    var readOnlyWidth = display.ActualWidth;
    display.FontSize = 24;
    window.UpdateLayout();
    Check(display.ActualWidth > readOnlyWidth, "Read-only numeric width did not respond to a larger font.");
    display.ClearValue(TextBlock.FontSizeProperty);
    window.UpdateLayout();

    var formatted = Find(model, "FormattedNumber");
    var formattedEditor = Descendants<TextBox>(grid).Single(x => ReferenceEquals(x.DataContext, formatted));
    var originalFormat = formatted.Format;
    formatted.Format = "D25";
    window.UpdateLayout();
    Check(formattedEditor.Text.Length == 25, "Long numeric format was not applied.");
    CheckNumericTextFits(formattedEditor, "FormattedNumber");
    formatted.Format = originalFormat;

    var number = Find(model, "SignedInt32");
    var numberEditor = Descendants<TextBox>(grid).Single(x => ReferenceEquals(x.DataContext, number));
    window.UpdateLayout();
    var originalWidth = numberEditor.ActualWidth;
    var originalValue = number.Value;
    numberEditor.FontSize = 24;
    number.Value = int.MinValue;
    window.UpdateLayout();
    Check(numberEditor.ActualWidth > originalWidth, "Numeric width did not respond to a larger font.");
    CheckNumericTextFits(numberEditor, "Larger font");
    numberEditor.ClearValue(Control.FontSizeProperty);
    number.Value = originalValue;
    window.UpdateLayout();
  }

  private static void CheckNumericTextFits(TextBox editor, string description)
  {
    var font = new Typeface(editor.FontFamily, editor.FontStyle, editor.FontWeight, editor.FontStretch);
    var text = new FormattedText(editor.Text, editor.Language.GetSpecificCulture(), editor.FlowDirection, font,
      editor.FontSize, Brushes.Black, VisualTreeHelper.GetDpi(editor).PixelsPerDip);
    var available = editor.ActualWidth - editor.Padding.Left - editor.Padding.Right - editor.BorderThickness.Left - editor.BorderThickness.Right;
    Check(available >= text.WidthIncludingTrailingWhitespace, $"{description} text is clipped: width {available}, text {text.WidthIncludingTrailingWhitespace}.");
    var scroll = Descendants<ScrollViewer>(editor).Single();
    Check(scroll.ExtentWidth <= scroll.ViewportWidth + 1, $"{description} requires horizontal scrolling: extent {scroll.ExtentWidth}, viewport {scroll.ViewportWidth}.");
  }

  private static void CheckEditorWidth(FrameworkElement root, FrameworkElement child, string type)
  {
    Check(Math.Abs(root.ActualWidth - child.ActualWidth) < 2,
      $"{type} editor widths differ: root {root.ActualWidth}, child {child.ActualWidth}.");
  }

  private static void CheckUnitPosition(Window window, FrameworkElement editor, FrameworkElement unit, string description)
  {
    var gap = unit.TranslatePoint(new Point(0, 0), window).X - editor.TranslatePoint(new Point(editor.ActualWidth, 0), window).X;
    var cell = Ancestor<DataGridCell>(editor);
    Check(gap >= 0 && gap <= 6, $"{description} is not adjacent to its editor: gap {gap}, editor width {editor.ActualWidth}, cell width {cell?.ActualWidth}.");
  }

  private static void CheckNoSelectorBrackets(ComboBox selector)
  {
    var container = Ancestor<ContentControl>(selector);
    Check(container != null && !Descendants<TextBlock>(container).Any(x => x.Name == "UnitOpeningBracket" || x.Name == "UnitClosingBracket"),
      "The unit selector must not be enclosed in brackets.");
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

  private static Border ResetIndicator(Button button) =>
    (Border)button.Template.FindName("DefaultValueIndicator", button);

  private static void InvokeButton(Button button)
  {
    ((IInvokeProvider)new ButtonAutomationPeer(button)).Invoke();
    var frame = new DispatcherFrame();
    button.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() => frame.Continue = false));
    Dispatcher.PushFrame(frame);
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
