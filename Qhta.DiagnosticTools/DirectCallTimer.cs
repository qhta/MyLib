using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace Qhta.DiagnosticTools;

/// <summary>
/// Measures a direct method call and records its inclusive elapsed time when disposed.
/// </summary>
/// <remarks>
/// Time is recorded in <see cref="Stopwatch.GetTimestamp"/> ticks. Nested calls are counted separately.
/// Construct the timer with a <see langword="using"/> statement to record returns and exceptions.
/// </remarks>
public readonly struct DirectCallTimer : IDisposable
{
  private readonly Type callerType;
  private readonly string methodName;
  private readonly string message;
  private readonly long startTimestamp;

  /// <summary>
  /// Starts a timer for a method on the specified type.
  /// </summary>
  /// <param name="callerType">The type declaring the method, including static types.</param>
  /// <param name="message">An optional label for a call context or overload.</param>
  /// <param name="methodName">The method name; defaults to the calling member.</param>
  public DirectCallTimer(Type callerType, string message = "", [CallerMemberName] string methodName = "")
  {
    this.callerType = callerType ?? throw new ArgumentNullException(nameof(callerType));
    this.methodName = methodName;
    this.message = message;
    startTimestamp = Stopwatch.GetTimestamp();
  }

  /// <summary>
  /// Records the elapsed time so far under a different method name, without ending the measurement.
  /// Use it to count a subset of calls (for example, calls that returned true) separately.
  /// </summary>
  /// <param name="counterName">The name of the separate counter, used instead of the timed method name.</param>
  /// <param name="message">An optional label for a call context.</param>
  public void Record(string counterName, string message = "")
  {
    long elapsed = Stopwatch.GetTimestamp() - startTimestamp;
    lock (DiagnosticTools.DirectCallCounters)
      DiagnosticTools.CountDirectCall(callerType, counterName, message, elapsed);
  }

  /// <summary>
  /// Records the elapsed high-resolution timestamp ticks in the direct call counter.
  /// </summary>
  public void Dispose()
  {
    long elapsed = Stopwatch.GetTimestamp() - startTimestamp;
    lock (DiagnosticTools.DirectCallCounters)
      DiagnosticTools.CountDirectCall(callerType, methodName, message, elapsed);
  }
}
