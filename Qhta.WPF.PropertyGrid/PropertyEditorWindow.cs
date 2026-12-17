using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Qhta.WPF.PropertyGrid;

/// <summary>A separate window hosting the editor of a single property.</summary>
/// <remarks>The editor is created from the template chosen by a <see cref="PropertyTemplateSelector"/> with
/// <see cref="PropertyTemplateSelector.UseEditor"/> set, so the property view model is edited directly.</remarks>
public class PropertyEditorWindow : Window
{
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

    var closeButton = new Button
    {
      Content = PropertyGridStrings.Close,
      IsDefault = true,
      IsCancel = true,
      MinWidth = 75,
      Margin = new Thickness(8),
      HorizontalAlignment = HorizontalAlignment.Right
    };
    var content = new ContentControl
    {
      Content = property,
      VerticalContentAlignment = VerticalAlignment.Top,
      VerticalAlignment = VerticalAlignment.Stretch,
      ContentTemplateSelector = new PropertyTemplateSelector(host) { UseEditor = true },
      Margin = new Thickness(8, 8, 8, 0)
    };
    var panel = new DockPanel { LastChildFill = true };
    DockPanel.SetDock(closeButton, Dock.Bottom);
    panel.Children.Add(closeButton);
    panel.Children.Add(content);
    Content = panel;
  }

  /// <summary>Commits a pending data grid edit before the window closes.</summary>
  /// <param name="e">The closing event data.</param>
  protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
  {
    CommitPendingEdits(this);
    base.OnClosing(e);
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
