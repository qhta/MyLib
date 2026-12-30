using System;
using System.Resources;

namespace Qhta.WPF.PropertyGrid;

/// <summary>Localized text for the property grid.</summary>
/// <remarks>
/// Set CurrentUICulture before loading the grid's resource dictionary; existing controls and
/// the reset command do not update automatically if the culture changes. English is the neutral
/// language, and Polish resources are provided. Deploy culture-specific
/// Qhta.WPF.PropertyGrid.resources.dll satellite assemblies in their culture-named directories.
/// To add a translation, copy PropertyGridStrings.resx to PropertyGridStrings.&lt;culture&gt;.resx,
/// preserve all names and format placeholders, and rebuild. Application-supplied property names,
/// category names, enum choices, and exceptions must be localized by the application.
/// </remarks>
public static class PropertyGridStrings
{
  private static readonly ResourceManager resources = new("Qhta.WPF.PropertyGrid.PropertyGridStrings", typeof(PropertyGridStrings).Assembly);

  private static string Get(string name) => resources.GetString(name) ??
    throw new MissingManifestResourceException($"Property grid resource '{name}' was not found.");

  /// <summary>Gets the reset command and tooltip text.</summary>
  public static string ResetToDefault => Get(nameof(ResetToDefault));

  /// <summary>Gets the sort command and tooltip text.</summary>
  public static string SortAlphabetically => Get(nameof(SortAlphabetically));

  /// <summary>Gets the category view command and tooltip text.</summary>
  public static string CategoryView => Get(nameof(CategoryView));

  /// <summary>Gets the name of the group containing properties without a category.</summary>
  public static string OtherCategory => Get(nameof(OtherCategory));

  /// <summary>Gets the tooltip text of the action button that opens a separate editor window.</summary>
  public static string EditValue => Get(nameof(EditValue));

  /// <summary>Gets the text of the button closing the editor window.</summary>
  public static string Close => Get(nameof(Close));

  /// <summary>Gets the text of the button accepting the changes made in the editor window.</summary>
  public static string OK => Get(nameof(OK));

  /// <summary>Gets the text of the button discarding the changes made in the editor window.</summary>
  public static string Cancel => Get(nameof(Cancel));

  /// <summary>Gets the tooltip text for a value equal to its default.</summary>
  public static string IsDefault => Get(nameof(IsDefault));

  /// <summary>Gets the tooltip text for a read-only property.</summary>
  public static string ReadOnlyTooltip => Get(nameof(ReadOnlyTooltip));

  /// <summary>Gets the composite-property expander tooltip.</summary>
  public static string ExpandOrCollapse => Get(nameof(ExpandOrCollapse));

  /// <summary>Gets the property-name column header.</summary>
  public static string NameHeader => Get(nameof(NameHeader));

  /// <summary>Gets the value column header.</summary>
  public static string ValueHeader => Get(nameof(ValueHeader));

  /// <summary>Gets the default-value column header.</summary>
  public static string DefaultHeader => Get(nameof(DefaultHeader));

  /// <summary>Gets the read-only error format string, with the property name as argument zero.</summary>
  public static string ReadOnlyError => Get(nameof(ReadOnlyError));

  /// <summary>Gets the invalid-option error format string, with the option list as argument zero.</summary>
  public static string EnumError => Get(nameof(EnumError));

  /// <summary>Gets the rejection log format string, with property name and error as arguments.</summary>
  public static string RejectedLog => Get(nameof(RejectedLog));

  /// <summary>Gets the change log format string, with property name, previous value, and new value as arguments.</summary>
  public static string ChangedLog => Get(nameof(ChangedLog));

  /// <summary>Gets the text used to represent a null value in change logs.</summary>
  public static string NullValue => Get(nameof(NullValue));

  /// <summary>Gets the error text for a reset button without a value binding.</summary>
  public static string MissingResetBinding => Get(nameof(MissingResetBinding));
}
