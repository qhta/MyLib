using System;
using System.Collections.Generic;

namespace Qhta.WPF.PropertyGrid
{
  /// <summary>Describes a property displayed and edited by a property grid.</summary>
  public interface IPropertyViewModel
  {
    /// <summary>Gets the property's identifying name.</summary>
    string Name { get; }

    /// <summary>Gets the name displayed in the grid.</summary>
    string DisplayName { get; }

    /// <summary>Gets a short description shown as a tooltip of the property name and value, or null for no tooltip.</summary>
    string? Tooltip => null;

    /// <summary>Comma-separated category names; an empty string indicates no categories.</summary>
    string? Category { get; }

    /// <summary>Gets the current property value.</summary>
    /// <remarks>Editable implementations expose a public setter for WPF two-way bindings.</remarks>
    object? Value { get; }

    /// <summary>Indicates whether a default is defined, including a null default.</summary>
    bool HasDefaultValue { get; }

    /// <summary>Gets the value used to reset the property when a default is defined.</summary>
    object? DefaultValue { get; }

    /// <summary>A standard or custom .NET format specifier for displaying the value, or null for the default format.</summary>
    /// <remarks>Text editors pass the entered text to the value setter; implementations must parse any formatted input they accept.
    /// Implementations should notify bindings when the format changes. Boolean and enum selection controls are not text-formatted.</remarks>
    string? Format { get; }

    /// <summary>Gets whether the value is long text, displayed and edited in a wrapping control whose height grows with the text.</summary>
    bool IsLongText => false;

    /// <summary>Gets the width of a text editor measured in characters; 0 or less leaves the width unrestricted.</summary>
    int DisplayLength => 0;

    /// <summary>Gets the action of the property's action button; the default is <see cref="PropertyAction.Reset"/>.</summary>
    /// <remarks>The <see cref="PropertyAction.Edit"/> action shows the value in a shortened form and edits it in a separate window.</remarks>
    PropertyAction Action => PropertyAction.Reset;

    /// <summary>Gets whether the value can be null; nullable boolean values are edited with a three-state check box.</summary>
    bool IsNullable => false;

    /// <summary>Gets whether the value is read-only.</summary>
    bool Readonly { get; }

    /// <summary>Gets the type used to select an editor and convert the value.</summary>
    Type ValueType { get; }

    /// <summary>Gets whether the property uses a list of selectable options.</summary>
    bool IsEnum { get; }

    /// <summary>Gets the selectable option strings, or null when none are supplied.</summary>
    string[]? Enums { get; }

    /// <summary>Gets whether the options in <see cref="Enums"/> are suggestions only, so that any other text can be entered.</summary>
    bool IsEditableSelection => false;

    /// <summary>Gets the display names of the options in <see cref="Enums"/> by their values, or null when the values are displayed as they are.</summary>
    IReadOnlyDictionary<string, string>? SelectionDisplayNames => null;

    /// <summary>
    /// Gets the unit of measurement for the property, or null if none is specified.
    /// </summary>
    /// <remarks>Implementations expose a public setter to allow selecting a unit in the grid.</remarks>
    string? Unit { get; }

    /// <summary>
    /// Gets or sets the available units, or null if no unit choices are specified.
    /// </summary>
    string[]? Units { get; set; }

    /// <summary>Gets whether the property contains subproperties.</summary>
    bool IsComposite { get; }

    /// <summary>Gets whether this property is loading.</summary>
    bool IsLoading { get; }

    /// <summary>Gets the nested properties, or null when the property has no subproperties.</summary>
    IPropertyViewModel[]? SubProperties { get; }
  }
}
