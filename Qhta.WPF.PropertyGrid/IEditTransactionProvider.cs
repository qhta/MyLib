using System;

namespace Qhta.WPF.PropertyGrid;

/// <summary>
/// Implemented by a property view model whose value is edited in place (the editor changes the value object itself),
/// so that <see cref="PropertyEditorWindow"/> can cancel the changes.
/// </summary>
public interface IEditTransactionProvider
{
  /// <summary>Remembers the current state of the edited value.</summary>
  /// <returns>An action restoring the remembered state, or <see langword="null"/> if the value is not edited in place.</returns>
  Action? BeginEdit();
}
