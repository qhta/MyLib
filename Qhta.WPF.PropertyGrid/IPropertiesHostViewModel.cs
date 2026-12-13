using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace Qhta.WPF.PropertyGrid
{
  /// <summary>Provides a collection of property view models.</summary>
  public interface IPropertiesHostViewModel
  {
    /// <summary>Gets the hosted property collection.</summary>
    PropertiesCollection Properties { get; }
  }
}
