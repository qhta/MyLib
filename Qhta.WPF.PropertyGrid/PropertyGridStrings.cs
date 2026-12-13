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

  public static string ResetToDefault => Get(nameof(ResetToDefault));
  public static string IsDefault => Get(nameof(IsDefault));
  public static string ReadOnlyTooltip => Get(nameof(ReadOnlyTooltip));
  public static string ExpandOrCollapse => Get(nameof(ExpandOrCollapse));
  public static string NameHeader => Get(nameof(NameHeader));
  public static string ValueHeader => Get(nameof(ValueHeader));
  public static string DefaultHeader => Get(nameof(DefaultHeader));
  public static string ReadOnlyError => Get(nameof(ReadOnlyError));
  public static string EnumError => Get(nameof(EnumError));
  public static string RejectedLog => Get(nameof(RejectedLog));
  public static string ChangedLog => Get(nameof(ChangedLog));
  public static string NullValue => Get(nameof(NullValue));
  public static string MissingResetBinding => Get(nameof(MissingResetBinding));
}
