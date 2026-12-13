using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace Qhta.WPF.PropertyGrid
{
  public interface IPropertyViewModel
  {
    string Name { get; }
    string DisplayName { get; }

    /// <summary>Comma-separated category names; an empty string indicates no categories.</summary>
    string Category { get; }

    object? Value { get; }

    /// <summary>Indicates whether a default is defined, including a null default.</summary>
    bool HasDefaultValue { get; }

    object? DefaultValue { get; }

    /// <summary>A standard or custom .NET format specifier for displaying the value, or null for the default format.</summary>
    /// <remarks>Text editors pass the entered text to the value setter; implementations must parse any formatted input they accept.
    /// Implementations should notify bindings when the format changes. Boolean and enum selection controls are not text-formatted.</remarks>
    string? Format { get; }

    bool Readonly { get; }

    Type ValueType { get; }

    bool IsEnum { get; }

    string[]? Enums { get; }

    bool IsComposite { get; }

    bool IsLoading { get; }

    IPropertyViewModel[]? SubProperties { get; }
  }
}
