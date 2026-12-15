using System;

namespace Qhta.WPF.PropertyGrid;

/// <summary>Describes a proposed change to a property's unit.</summary>
/// <param name="oldUnit">The previous unit, or null if none was specified.</param>
/// <param name="newUnit">The proposed unit, or null if none is specified.</param>
public sealed class UnitChangeEventArgs(string? oldUnit, string? newUnit) : EventArgs
{
  /// <summary>Gets the previous unit.</summary>
  public string? OldUnit { get; } = oldUnit;

  /// <summary>Gets the proposed unit.</summary>
  public string? NewUnit { get; } = newUnit;
}
