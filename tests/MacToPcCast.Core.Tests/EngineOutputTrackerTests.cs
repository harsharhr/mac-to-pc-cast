using MacToPcCast.Core;

namespace MacToPcCast.Core.Tests;

/// <summary>The sample lines are copied from the UxPlay source format strings.</summary>
public class EngineOutputTrackerTests
{
    private const string Banner = "UxPlay 1.73.7: An Open-Source AirPlay mirroring and audio-streaming server.";
    private const string Listening = "Initialized server socket(s)";
    private const string Request = "connection request from Sam's MacBook Air (Mac14,2) with deviceID = AA:BB:CC:DD:EE:FF";

    private static EngineOutputTracker Running(params string[] lines)
    {
        var tracker = new EngineOutputTracker();
        tracker.Started();
        foreach (string line in lines)
        {
            tracker.ProcessLine(line);
        }

        return tracker;
    }

    [Fact]
    public void Starts_stopped()
    {
        Assert.Equal(EngineState.Stopped, new EngineOutputTracker().Current.State);
    }

    [Fact]
    public void Launch_is_starting_until_the_engine_listens()
    {
        var tracker = Running(Banner);
        Assert.Equal(EngineState.Starting, tracker.Current.State);
        Assert.Equal("1.73.7", tracker.Current.EngineVersion);

        tracker.ProcessLine(Listening);
        Assert.Equal(EngineState.Ready, tracker.Current.State);
        Assert.Equal("1.73.7", tracker.Current.EngineVersion);
    }

    [Fact]
    public void Connection_request_means_connected_with_the_mac_name()
    {
        var tracker = Running(Banner, Listening, "Accepted IPv4 client on socket 824, port 7000", Request);
        Assert.Equal(EngineState.Connected, tracker.Current.State);
        Assert.Equal("Sam's MacBook Air", tracker.Current.ClientName);
    }

    [Fact]
    public void Mac_name_with_brackets_is_kept_whole()
    {
        var tracker = Running(Listening, "connection request from Office (2nd floor) Mac (Mac15,3) with deviceID = AA:BB:CC:DD:EE:FF");
        Assert.Equal("Office (2nd floor) Mac", tracker.Current.ClientName);
    }

    [Fact]
    public void A_probe_without_a_connection_request_stays_ready()
    {
        var tracker = Running(
            Listening,
            "Accepted IPv4 client on socket 824, port 7000",
            "Connection closed on socket 824");
        Assert.Equal(EngineState.Ready, tracker.Current.State);
    }

    [Fact]
    public void Goes_back_to_ready_only_when_every_socket_has_closed()
    {
        var tracker = Running(
            Listening,
            "Accepted IPv4 client on socket 824, port 7000",
            Request,
            "Accepted IPv4 client on socket 900, port 7100",
            "Connection closed on socket 900");
        Assert.Equal(EngineState.Connected, tracker.Current.State);

        tracker.ProcessLine("Connection closed on socket 824");
        Assert.Equal(EngineState.Ready, tracker.Current.State);
        Assert.Null(tracker.Current.ClientName);
    }

    [Fact]
    public void Removing_connection_also_counts_as_closed()
    {
        var tracker = Running(
            Listening,
            "Accepted IPv6 client on socket 12, port 7000",
            Request,
            "Removing connection for socket 12");
        Assert.Equal(EngineState.Ready, tracker.Current.State);
    }

    [Fact]
    public void Lost_connection_returns_to_ready_with_a_note_that_survives_the_restart_line()
    {
        var tracker = Running(
            Listening,
            "Accepted IPv4 client on socket 824, port 7000",
            Request,
            "*** ERROR lost connection with client (network problem?)");
        Assert.Equal(EngineState.Ready, tracker.Current.State);
        Assert.Contains("lost", tracker.Current.Message);

        tracker.ProcessLine(Listening);
        Assert.Equal(EngineState.Ready, tracker.Current.State);
        Assert.Contains("lost", tracker.Current.Message);
    }

    [Fact]
    public void Pin_prompt_is_captured()
    {
        var tracker = Running(Listening, "*** CLIENT MUST NOW ENTER PIN = \"4821\" AS AIRPLAY PASSWORD");
        Assert.Equal("4821", tracker.Current.Pin);
        Assert.Equal(EngineState.Ready, tracker.Current.State);
    }

    [Fact]
    public void Error_lines_alone_do_not_change_the_state()
    {
        var tracker = Running(Listening, "*** ERROR: httpd: recv error 10054 on socket 824: reset");
        Assert.Equal(EngineState.Ready, tracker.Current.State);
    }

    [Fact]
    public void Unexpected_exit_is_an_error_that_quotes_the_last_engine_error()
    {
        var tracker = Running(Banner, "*** ERROR: Could not initialize dnssd library!: error -65537");
        EngineSnapshot result = tracker.Exited(1);
        Assert.Equal(EngineState.Error, result.State);
        Assert.Contains("Could not initialize dnssd library", result.Message);
    }

    [Fact]
    public void Unexpected_exit_without_an_error_line_reports_the_exit_code()
    {
        var tracker = Running(Banner);
        EngineSnapshot result = tracker.Exited(3);
        Assert.Equal(EngineState.Error, result.State);
        Assert.Contains("3", result.Message);
    }

    [Fact]
    public void Exit_after_a_stop_request_is_stopped_not_an_error()
    {
        var tracker = Running(Banner, Listening, "*** ERROR: something minor");
        tracker.StopRequested();
        Assert.Equal(EngineState.Stopped, tracker.Exited(-1).State);
    }

    [Fact]
    public void A_new_start_forgets_the_previous_run()
    {
        var tracker = Running("*** ERROR: old problem");
        tracker.Exited(1);

        tracker.Started();
        Assert.Equal(EngineState.Starting, tracker.Current.State);
        Assert.DoesNotContain("old problem", tracker.Exited(2).Message);
    }

    [Fact]
    public void Lines_are_ignored_when_not_running()
    {
        var tracker = new EngineOutputTracker();
        tracker.ProcessLine(Listening);
        Assert.Equal(EngineState.Stopped, tracker.Current.State);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("some line this app does not know")]
    public void Unknown_or_empty_lines_are_harmless(string? line)
    {
        var tracker = Running(Listening);
        tracker.ProcessLine(line);
        Assert.Equal(EngineState.Ready, tracker.Current.State);
    }

    [Fact]
    public void Failed_start_is_an_error_with_the_reason()
    {
        var tracker = new EngineOutputTracker();
        EngineSnapshot result = tracker.FailedToStart("not found");
        Assert.Equal(EngineState.Error, result.State);
        Assert.Equal("not found", result.Message);
    }
}
