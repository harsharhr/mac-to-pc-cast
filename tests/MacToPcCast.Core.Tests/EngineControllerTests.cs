using System.Collections.Concurrent;
using MacToPcCast.Core;

namespace MacToPcCast.Core.Tests;

/// <summary>
/// Runs the controller against the system shell standing in for the engine,
/// so real process start, output reading and stop are covered on any OS.
/// </summary>
public class EngineControllerTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(20);

    private static (string Path, string[] Args) Shell(string windowsCommand, string unixCommand) =>
        OperatingSystem.IsWindows()
            ? (Environment.GetEnvironmentVariable("ComSpec") ?? @"C:\Windows\System32\cmd.exe", ["/d", "/c", windowsCommand])
            : ("/bin/sh", ["-c", unixCommand]);

    private static async Task<EngineSnapshot> WaitFor(BlockingCollection<EngineSnapshot> seen, EngineState state)
    {
        using var cancel = new CancellationTokenSource(Timeout);
        return await Task.Run(() =>
        {
            foreach (EngineSnapshot snapshot in seen.GetConsumingEnumerable(cancel.Token))
            {
                if (snapshot.State == state)
                {
                    return snapshot;
                }
            }

            throw new InvalidOperationException("Ended without reaching " + state);
        });
    }

    [Fact]
    public async Task Reports_ready_then_stops_on_request()
    {
        var (path, args) = Shell(
            "echo Initialized server socket(s)& ping -n 60 127.0.0.1 >nul",
            "echo 'Initialized server socket(s)'; sleep 60");
        using var engine = new EngineController();
        var seen = new BlockingCollection<EngineSnapshot>();
        engine.Changed += seen.Add;

        engine.Start(path, args);
        await WaitFor(seen, EngineState.Ready);
        Assert.True(engine.IsRunning);

        engine.Stop();
        await WaitFor(seen, EngineState.Stopped);
        Assert.False(engine.IsRunning);
    }

    [Fact]
    public async Task Engine_that_exits_by_itself_is_an_error_with_its_last_message()
    {
        var (path, args) = Shell(
            "echo *** ERROR: Could not initialize dnssd library!: error 1& exit /b 1",
            "echo '*** ERROR: Could not initialize dnssd library!: error 1'; exit 1");
        using var engine = new EngineController();
        var seen = new BlockingCollection<EngineSnapshot>();
        engine.Changed += seen.Add;

        engine.Start(path, args);
        EngineSnapshot error = await WaitFor(seen, EngineState.Error);
        Assert.Contains("dnssd", error.Message);
        Assert.False(engine.IsRunning);
    }

    [Fact]
    public void Missing_engine_file_is_an_error_not_a_crash()
    {
        using var engine = new EngineController();
        engine.Start(Path.Combine(Path.GetTempPath(), "no-such-folder", "uxplay.exe"), []);
        Assert.Equal(EngineState.Error, engine.Current.State);
        Assert.Contains("not found", engine.Current.Message);
        Assert.False(engine.IsRunning);
    }

    [Fact]
    public void Empty_engine_path_asks_the_user_to_choose_one()
    {
        Assert.NotNull(EngineController.ValidateEnginePath("  "));
    }

    [Fact]
    public async Task Can_start_again_after_stopping()
    {
        var (path, args) = Shell(
            "echo Initialized server socket(s)& ping -n 60 127.0.0.1 >nul",
            "echo 'Initialized server socket(s)'; sleep 60");
        using var engine = new EngineController();
        var seen = new BlockingCollection<EngineSnapshot>();
        engine.Changed += seen.Add;

        for (int run = 0; run < 2; run++)
        {
            engine.Start(path, args);
            await WaitFor(seen, EngineState.Ready);
            engine.Stop();
            await WaitFor(seen, EngineState.Stopped);
        }
    }

    [Fact]
    public void Stop_when_not_running_does_nothing()
    {
        using var engine = new EngineController();
        engine.Stop();
        Assert.Equal(EngineState.Stopped, engine.Current.State);
    }
}
