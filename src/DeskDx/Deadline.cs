namespace DeskDx;

/// <summary>
/// One time budget for an operation that spans several polling loops: a locator chain, or a
/// snapshot match whose every retry includes a settle check.
/// </summary>
/// <remarks>
/// Each loop receives what is left of the budget instead of a fresh full timeout. Before this
/// type existed a chained locator gave every level of the chain the session timeout, and every
/// snapshot retry got a new settle budget, so a call could take a multiple of the time it asked
/// for. With a <see cref="Deadline"/> the operation ends when the caller's timeout says it does.
/// </remarks>
internal readonly struct Deadline
{
    private readonly long _dueTicks;

    private Deadline(long dueTicks)
    {
        _dueTicks = dueTicks;
    }

    /// <summary>A budget of <paramref name="timeout"/> starting now. A negative or zero timeout expires at once.</summary>
    public static Deadline Start(TimeSpan timeout)
        => new(Environment.TickCount64 + Math.Max(0, (long)timeout.TotalMilliseconds));

    /// <summary>A budget of <paramref name="timeout"/>, or of <paramref name="fallback"/> when none was given.</summary>
    public static Deadline Start(TimeSpan? timeout, TimeSpan fallback)
        => Start(timeout ?? fallback);

    /// <summary>Time left in the budget, clamped to zero once it has passed.</summary>
    public TimeSpan Remaining
        => TimeSpan.FromMilliseconds(Math.Max(0, _dueTicks - Environment.TickCount64));

    /// <summary>True once the budget has passed.</summary>
    public bool Expired => Remaining <= TimeSpan.Zero;
}
