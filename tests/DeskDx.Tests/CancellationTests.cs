using System.Diagnostics;

namespace DeskDx.Tests;

/// <summary>
/// Cancellation: a session-wide token in the options ends every wait of the session as soon as it is
/// cancelled, instead of letting the wait run until its timeout — and a launch cancelled after the
/// process has started leaves no process behind.
/// </summary>
[Collection("TestTarget")]
public sealed class CancellationTests
{
    private readonly TestTargetFixture _fixture;

    public CancellationTests(TestTargetFixture fixture) => _fixture = fixture;

    private static string CreateTraceRoot()
        => Path.Combine(Path.GetTempPath(), "DeskDx.Tests", Guid.NewGuid().ToString("N"));

    [Fact]
    public void Extra_CancelledSessionToken_EndsTheAttachPollImmediately()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        var stopwatch = Stopwatch.StartNew();
        Assert.Throws<OperationCanceledException>(() => AppSession.Attach(
            "DeskDx-No-Such-Process",
            TimeSpan.FromSeconds(10),
            new AppSessionOptions
            {
                TraceDirectory = CreateTraceRoot(),
                CancellationToken = cancellation.Token,
            }));
        stopwatch.Stop();

        // Without the token the attach poll would have run for the full 10 s.
        Assert.True(stopwatch.ElapsedMilliseconds < 2000, $"attach took {stopwatch.ElapsedMilliseconds}ms");
    }

    /// <summary>
    /// Regression: the cancellation hit the process search, which threw before the try block of
    /// the attach — so the trace and the automation the method had already opened were never
    /// closed and the trace never received its end-of-session markers.
    /// </summary>
    [Fact]
    public void Extra_CancelledAttachDuringProcessSearch_ClosesTheTraceItOpened()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        var traceRoot = CreateTraceRoot();

        Assert.Throws<OperationCanceledException>(() => AppSession.Attach(
            "DeskDx-No-Such-Process",
            TimeSpan.FromSeconds(10),
            new AppSessionOptions
            {
                TraceDirectory = traceRoot,
                CancellationToken = cancellation.Token,
            }));

        // AutoFlush keeps the trace complete on disk, so the cleanup is observable without
        // holding the TraceLog: only the attach itself could have written its end markers.
        var traceFile = Assert.Single(Directory.EnumerateFiles(traceRoot, "trace.jsonl", SearchOption.AllDirectories));
        var trace = File.ReadAllText(traceFile);
        Assert.Contains("attach cancelled by the caller", trace, StringComparison.Ordinal);
        Assert.Contains("session ended (exit n/a)", trace, StringComparison.Ordinal);
    }

    [Fact]
    public void Extra_UncancelledSessionToken_BehavesLikeNoToken()
    {
        using var cancellation = new CancellationTokenSource();

        // A live, never-cancelled token must not change the outcome: the poll still times out.
        var error = Assert.Throws<DeskDxTimeoutError>(() => AppSession.Attach(
            "DeskDx-No-Such-Process",
            TimeSpan.FromMilliseconds(200),
            new AppSessionOptions
            {
                TraceDirectory = CreateTraceRoot(),
                CancellationToken = cancellation.Token,
            }));
        Assert.Contains("Timeout 200ms exceeded", error.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// Regression: a cancelled launch threw after the process had started, skipped the cleanup of
    /// the timeout path and returned no session — so nobody could ever end the process.
    /// </summary>
    [Fact]
    public void Extra_CancelledLaunch_EndsTheStartedProcess()
    {
        using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(300));

        Assert.Throws<OperationCanceledException>(() => AppSession.Launch(
            _fixture.ExecutablePath,
            startupTimeout: TimeSpan.FromSeconds(10),
            options: new AppSessionOptions
            {
                TraceDirectory = CreateTraceRoot(),
                // A title that never appears keeps the launch in its window wait, so the
                // cancellation lands while the process is already running.
                MainWindowTitle = "Erscheint-nie",
                CancellationToken = cancellation.Token,
            }));

        // The session never existed, so nobody else could end the process: the launch must have.
        TestTargetFixture.AssertNoProcessLeft("TestTarget");
    }
}
