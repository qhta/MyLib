namespace Qhta.WPF.PropertyGrid;

/// <summary>Specifies what an <see cref="ActionButton"/> does when it is clicked.</summary>
public enum PropertyAction
{
  /// <summary>Resets the property to its default value. The button is shown only when a default value is defined.</summary>
  Reset,

  /// <summary>Opens a separate window with the property editor. The button is shown as an ellipsis.</summary>
  Open
}
