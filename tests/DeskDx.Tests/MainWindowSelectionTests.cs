namespace DeskDx.Tests;

/// <summary>
/// Window selection when the process owns several top-level windows: an expected title is the
/// caller's decision, the descendant count only breaks ties when the session has to guess.
/// </summary>
[Collection("TestTarget")]
public sealed class MainWindowSelectionTests
{
    private const string SecondWindowTitle = "Zweitfenster";

    private readonly TestTargetFixture _fixture;

    public MainWindowSelectionTests(TestTargetFixture fixture) => _fixture = fixture;

    private static string CreateTraceRoot()
        => Path.Combine(Path.GetTempPath(), "DeskDx.Tests", Guid.NewGuid().ToString("N"));

    private static AppSession AttachToTestTarget(string? expectedTitle)
        => AppSession.Attach(
            "TestTarget",
            TimeSpan.FromSeconds(5),
            new AppSessionOptions
            {
                TraceDirectory = CreateTraceRoot(),
                MainWindowTitle = expectedTitle,
            });

    [Fact]
    public void Attach_WithoutTitle_KeepsTheWindowWin32Reported()
    {
        using var owner = AppSession.Launch(
            _fixture.ExecutablePath,
            options: new AppSessionOptions { TraceDirectory = CreateTraceRoot() });

        using var attached = AttachToTestTarget(expectedTitle: null);
        Assert.Equal("DeskDx TestTarget", attached.MainWindow?.Name);
    }

    /// <summary>
    /// Regression: the titled window used to be discarded when the window Win32 reported first had
    /// more descendants, which left every locator scoped to the wrong window.
    /// </summary>
    [Fact]
    public void Attach_WithExpectedTitle_KeepsTheTitledWindowEvenWhenItIsTheSmallerTree()
    {
        using var owner = AppSession.Launch(
            _fixture.ExecutablePath,
            options: new AppSessionOptions { TraceDirectory = CreateTraceRoot() });
        owner.GetByAutomationId("btnNewForm").Invoke();
        Expect.That(owner.GetByAutomationId("lblStatus")).ToHaveText("Zweitfenster offen", TimeSpan.FromSeconds(5));

        // The main form is Win32's main window and the larger tree; the titled second window has a
        // single label. The title still decides.
        using var attached = AttachToTestTarget(SecondWindowTitle);

        Assert.Equal(SecondWindowTitle, attached.MainWindow?.Name);
        Assert.NotNull(attached.GetByName("Nicht-modales Zweitfenster").Resolve(TimeSpan.FromSeconds(1)));
    }
}
