using System.Windows;
using System.Windows.Controls;

namespace Qhta.WPF.PropertyGrid;

/// <summary>A button in the action column of a property grid; its <see cref="Action"/> selects its look and behavior.</summary>
public class ActionButton : Button
{
  /// <summary>Identifies the <see cref="Action"/> dependency property.</summary>
  public static readonly DependencyProperty ActionProperty = DependencyProperty.Register(
    nameof(Action), typeof(PropertyAction), typeof(ActionButton), new PropertyMetadata(PropertyAction.Reset));

  /// <summary>Gets or sets the action performed by the button; the default is <see cref="PropertyAction.Reset"/>.</summary>
  public PropertyAction Action
  {
    get => (PropertyAction)GetValue(ActionProperty);
    set => SetValue(ActionProperty, value);
  }
}
