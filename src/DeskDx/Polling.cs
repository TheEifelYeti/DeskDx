namespace DeskDx;

/// <summary>
/// The wait primitive every polling loop of the engine uses: it honours the caller's cancellation
/// and otherwise behaves like <see cref="Thread.Sleep(System.TimeSpan)"/>.
/// </summary>
/// <remarks>
/// The engine is synchronous (UI Automation calls block), so a loop cannot simply be awaited. A
/// cancellable wait is what lets a host stop an operation it no longer needs — an agent that
/// cancelled a tool call, a test run being aborted — instead of letting the loop run until the
/// operation's timeout. Without a cancellable token the sleep is a plain
/// <see cref="Thread.Sleep(System.TimeSpan)"/> and costs nothing extra.
/// </remarks>
internal static class Polling
{
    /// <summary>
    /// Waits for <paramref name="interval"/>, or until <paramref name="cancellationToken"/> is
    /// cancelled, in which case <see cref="OperationCanceledException"/> is thrown.
    /// </summary>
    public static void Delay(TimeSpan interval, CancellationToken cancellationToken)
    {
        if (!cancellationToken.CanBeCanceled)
        {
            Thread.Sleep(interval);
            return;
        }

        if (cancellationToken.WaitHandle.WaitOne(interval))
        {
            cancellationToken.ThrowIfCancellationRequested();
        }
    }

    /// <summary>
    /// Throws <see cref="OperationCanceledException"/> when <paramref name="cancellationToken"/> has
    /// been cancelled; called at the top of every polling iteration, before the UIA call.
    /// </summary>
    public static void ThrowIfCancelled(CancellationToken cancellationToken)
        => cancellationToken.ThrowIfCancellationRequested();
}
