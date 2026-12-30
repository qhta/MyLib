using System.Diagnostics;

namespace Qhta.UndoManager;

/// <summary>
/// Manager class for Undo/Redo functionality in application.
/// Records actions and manages undo/redo stacks.
/// Only registered actions can be undone or redone.
/// </summary>
public static class UndoRedoManager
{

  /// <summary>
  /// Undo stack to keep track of executed actions for undo functionality.
  /// </summary>
  private static readonly Stack<UndoRedoEntry> UndoStack = new();

  /// <summary>
  /// Redo stack to keep track of undone actions for redo functionality.
  /// </summary>
  private static readonly Stack<UndoRedoEntry> RedoStack = new();

  /// <summary>
  /// Determines whether the Record/Undo/Redo functionality is enabled.
  /// </summary>
  public static bool IsEnabled { [DebuggerStepThrough] get; set; } = true;

  /// <summary>
  /// Flag to indicate that the manager is currently undoing an action.
  /// </summary>
  public static bool IsUndoing { [DebuggerStepThrough] get; set; } = false;

  /// <summary>
  /// Flag to indicate that the manager is currently redoing an action.
  /// </summary>
  public static bool IsRedoing { [DebuggerStepThrough] get; set; } = false;

  /// <summary>
  /// Flag to indicate that the manager is currently recording an action.
  /// </summary>
  public static bool IsRecording { [DebuggerStepThrough] get; set; } = false;

  /// <summary>
  /// Flag to indicate that the manager is currently grouping actions.
  /// </summary>
  public static bool IsGrouping { [DebuggerStepThrough] get; set; } = false;

  /// <summary>
  /// Flag to indicate that the Undo functionality is available.
  /// </summary>
  public static bool IsUndoAvailable => UndoStack.Any() && !IsUndoing && !IsRedoing && !IsRecording;

  /// <summary>
  /// Flag to indicate that the Redo functionality is available.
  /// </summary>
  public static bool IsRedoAvailable => RedoStack.Any() && !IsUndoing && !IsRedoing && !IsRecording;

  /// <summary>
  /// Flag to indicate that the recording is available.
  /// </summary>
  public static bool IsRecordingAvailable => !IsUndoing && !IsRedoing && !IsRecording;

  /// <summary>
  /// Flag to indicate that the grouping is available.
  /// </summary>
  public static bool IsGroupingAvailable => !IsUndoing && !IsRedoing && !IsRecording;

  /// <summary>
  /// Number of entries in the undo stack.
  /// </summary>
  public static int UndoCount => UndoStack.Count;

  /// <summary>
  /// Number of entries in the redo stack.
  /// </summary>
  public static int RedoCount => RedoStack.Count;

  /// <summary>
  /// Occurs when the content of the undo or redo stack changes.
  /// </summary>
  public static event EventHandler? StateChanged;

  private static void OnStateChanged() => StateChanged?.Invoke(null, EventArgs.Empty);

  /// <summary>
  /// Records an action with its arguments for undo functionality.
  /// Recording a new action invalidates the redo history.
  /// </summary>
  /// <param name="action"></param>
  /// <param name="args"></param>
  public static void Record(IAction action, object? args)
  {
    if (!IsEnabled || !IsRecordingAvailable)
      return;
    if (IsGrouping)
    {
      actionGroup?.Group.Add(new UndoRedoEntry(action, args));
      return;
    }
    UndoStack.Push(new UndoRedoEntry(action, args));
    RedoStack.Clear();
    OnStateChanged();
  }

  /// <summary>
  /// Records an action defined by a pair of delegates.
  /// </summary>
  /// <param name="undo">Delegate which reverts the change.</param>
  /// <param name="redo">Delegate which applies the change again.</param>
  public static void Record(Action undo, Action redo)
  {
    Record(new DelegateAction(undo, redo), null);
  }

  /// <summary>
  /// Removes all entries from the undo and redo stacks.
  /// </summary>
  public static void Clear()
  {
    if (UndoStack.Count == 0 && RedoStack.Count == 0)
      return;
    UndoStack.Clear();
    RedoStack.Clear();
    OnStateChanged();
  }

  /// <summary>
  /// Undoes the most recent entries so that the undo stack contains at most <paramref name="count"/> entries,
  /// then discards the undone entries (they cannot be redone).
  /// </summary>
  /// <param name="count">Maximum number of entries to keep.</param>
  public static void RollbackTo(int count)
  {
    while (UndoStack.Count > count)
    {
      var before = UndoStack.Count;
      Undo();
      if (UndoStack.Count >= before)
        break;
    }
    if (RedoStack.Count == 0)
      return;
    RedoStack.Clear();
    OnStateChanged();
  }

  /// <summary>
  /// Discards the most recent undo entries so that the undo stack contains at most <paramref name="count"/> entries.
  /// The redo stack is cleared if anything was discarded.
  /// </summary>
  /// <param name="count">Maximum number of entries to keep.</param>
  public static void TruncateTo(int count)
  {
    if (UndoStack.Count <= count)
      return;
    while (UndoStack.Count > count)
      UndoStack.Pop();
    RedoStack.Clear();
    OnStateChanged();
  }

  /// <summary>
  /// Reverts the last operation performed, if undo is available.
  /// </summary>
  /// <remarks>This method checks if undo functionality is enabled and if there is an operation available to
  /// undo. If both conditions are met, it executes the undo operation and prepares the operation for potential
  /// redo.</remarks>
  public static void Undo()
  {
    if (!IsEnabled || !IsUndoAvailable)
      return;
    IsUndoing = true;
    try
    {
      var entry = UndoStack.Pop();
      entry.Action.Undo(entry.Args);
      RedoStack.Push(entry);
    }
    finally
    {
      IsUndoing = false;
    }
    OnStateChanged();
  }

  /// <summary>
  /// Re-executes the last undone action if redo is available.
  /// </summary>
  /// <remarks>This method checks if redo operations are enabled,
  /// and then it executes the action and updates the undo and redo stacks accordingly.</remarks>
  public static void Redo()
  {
    if (!IsEnabled || !IsRedoAvailable)
      return;
    IsRedoing = true;
    try
    {
      var entry = RedoStack.Pop();
      entry.Action.Execute(entry.Args);
      UndoStack.Push(entry);
    }
    finally
    {
      IsRedoing = false;
    }
    OnStateChanged();
  }

  private static ActionGroup? actionGroup = null;

  private static int groupingDepth = 0;

  /// <summary>
  /// Starts recording a group of actions. Calls can be nested; only the outermost group is registered.
  /// </summary>
  public static void StartGrouping()
  {
    if (!IsEnabled || !IsGroupingAvailable)
      return;
    if (groupingDepth++ == 0)
    {
      IsGrouping = true;
      actionGroup = new ActionGroup();
    }
  }

  /// <summary>
  /// Stops recording a group of actions. An empty group is not registered.
  /// </summary>
  public static void StopGrouping()
  {
    if (!IsEnabled || !IsGrouping)
      return;
    if (--groupingDepth > 0)
      return;
    IsGrouping = false;
    var group = actionGroup;
    actionGroup = null;
    if (group == null)
      throw new InvalidOperationException("No action group is currently being recorded.");
    if (group.Group.Count == 0)
      return;
    UndoStack.Push(new UndoRedoEntry(group, null));
    RedoStack.Clear();
    OnStateChanged();
  }
}
