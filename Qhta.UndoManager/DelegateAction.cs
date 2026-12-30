namespace Qhta.UndoManager;

/// <summary>
/// An action defined by a pair of delegates: one reverting and one applying a change.
/// </summary>
public class DelegateAction : IAction
{
  private readonly Action _undo;
  private readonly Action _redo;

  /// <summary>
  /// Initializing constructor.
  /// </summary>
  /// <param name="undo">Delegate which reverts the change.</param>
  /// <param name="redo">Delegate which applies the change again.</param>
  public DelegateAction(Action undo, Action redo)
  {
    _undo = undo ?? throw new ArgumentNullException(nameof(undo));
    _redo = redo ?? throw new ArgumentNullException(nameof(redo));
  }

  /// <summary>
  /// Applies the change (redo).
  /// </summary>
  /// <param name="args">Ignored.</param>
  public void Execute(object? args) => _redo();

  /// <summary>
  /// Reverts the change.
  /// </summary>
  /// <param name="args">Ignored.</param>
  public void Undo(object? args) => _undo();
}
