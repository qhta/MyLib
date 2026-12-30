using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Qhta.WPF.PropertyGrid;

/// <summary>A separate window hosting the editor of a single property.</summary>
/// <remarks>The editor is created from the template chosen by a <see cref="PropertyTemplateSelector"/> with
/// <see cref="PropertyTemplateSelector.UseEditor"/> set, so the property view model is edited directly.
/// The OK button keeps the changes; the Cancel button (and closing the window) restores the value the property had
/// when the window was opened. A read-only property has a single Close button.</remarks>
public class PropertyEditorWindow : Window
{
  private readonly IPropertyViewModel _property;
  private readonly object? _originalValue;
  private readonly Action? _rollback;
  private readonly bool _editable;

  /// <summary>Initializes the window for a property.</summary>
  /// <param name="property">The property view model to edit; it becomes the data context of the editor.</param>
  /// <param name="host">The element used to look up editor templates.</param>
  public PropertyEditorWindow(IPropertyViewModel property, FrameworkElement host)
  {
    Title = property.DisplayName;
    Width = 720;
    Height = 360;
    MinWidth = 320;
    MinHeight = 160;
    ShowInTaskbar = false;
    WindowStartupLocation = WindowStartupLocation.CenterOwner;
    Owner = GetWindow(host);

    _property = property;
    _editable = !property.Readonly && property is PropertyViewModel;
    if (_editable)
    {
      _originalValue = property.Value;
      _rollback = (property as IEditTransactionProvider)?.BeginEdit();
    }

    var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
    if (_editable)
    {
      var okButton = new Button { Content = PropertyGridStrings.OK, IsDefault = true, MinWidth = 75, Margin = new Thickness(8, 8, 0, 8) };
      okButton.Click += (_, _) => DialogResult = true;
      var cancelButton = new Button { Content = PropertyGridStrings.Cancel, IsCancel = true, MinWidth = 75, Margin = new Thickness(8) };
      buttons.Children.Add(okButton);
      buttons.Children.Add(cancelButton);
    }
    else
    {
      buttons.Children.Add(new Button
      {
        Content = PropertyGridStrings.Close,
        IsDefault = true,
        IsCancel = true,
        MinWidth = 75,
        Margin = new Thickness(8)
      });
    }
    var content = new ContentControl
    {
      Content = property,
      VerticalContentAlignment = VerticalAlignment.Top,
      VerticalAlignment = VerticalAlignment.Stretch,
      ContentTemplateSelector = new PropertyTemplateSelector(host) { UseEditor = true },
      Margin = new Thickness(8, 8, 8, 0)
    };
    var panel = new DockPanel { LastChildFill = true };
    DockPanel.SetDock(buttons, Dock.Bottom);
    panel.Children.Add(buttons);
    panel.Children.Add(content);
    Content = panel;
  }

  /// <summary>Commits a pending data grid edit before the window closes with OK.</summary>
  /// <param name="e">The closing event data.</param>
  protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
  {
    if (!_editable || DialogResult == true)
      CommitPendingEdits(this);
    base.OnClosing(e);
  }

  /// <summary>Restores the original value unless the window was closed with OK.</summary>
  /// <param name="e">The event data.</param>
  protected override void OnClosed(EventArgs e)
  {
    base.OnClosed(e);
    if (_editable && DialogResult != true)
      Rollback();
  }

  private void Rollback()
  {
    // Editors schedule their commits with a background priority; let them run first so that they cannot overwrite the restored value.
    Dispatcher.Invoke(System.Windows.Threading.DispatcherPriority.ContextIdle, new Action(() => { }));
    if (_rollback != null)
      _rollback();
    else if (!Equals(_property.Value, _originalValue))
      ((PropertyViewModel)_property).Value = _originalValue;
  }

  private static void CommitPendingEdits(DependencyObject parent)
  {
    for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
    {
      var child = VisualTreeHelper.GetChild(parent, i);
      if (child is DataGrid grid)
      {
        grid.CommitEdit(DataGridEditingUnit.Cell, true);
        grid.CommitEdit(DataGridEditingUnit.Row, true);
      }
      CommitPendingEdits(child);
    }
  }
}
