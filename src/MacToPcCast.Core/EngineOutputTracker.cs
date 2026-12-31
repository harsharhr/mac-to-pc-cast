using System.Text.RegularExpressions;

namespace MacToPcCast.Core;

/// <summary>
/// Turns UxPlay's console output into an <see cref="EngineSnapshot"/>.
///
/// Every string matched here was taken from the UxPlay source (uxplay.cpp,
/// lib/httpd.c, lib/raop.c, lib/raop_handlers.h) at v1.73.7 / master,
/// checked 2026-12-31. If upstream rewords a message, update it here and in
/// the tests. Not thread-safe: the caller serialises access.
/// </summary>
public sealed partial class EngineOutputTracker
{
    // uxplay.cpp: LOGI("UxPlay %s: An Open-Source AirPlay mirroring and audio-streaming server.", VERSION)
    [GeneratedRegex(@"^UxPlay (\S+): An Open-Source AirPlay")]
    private static partial Regex Banner();

    // uxplay.cpp: LOGI("connection request from %s (%s) with deviceID = %s\n", name, model, deviceid)
    [GeneratedRegex(@"^connection request from (.+) \(([^()]*)\) with deviceID = ")]
    private static partial Regex ConnectionRequest();

    // lib/httpd.c: "Accepted %s client on socket %d, port %u"
    [GeneratedRegex(@"^Accepted \S+ client on socket (\d+)")]
    private static partial Regex Accepted();

    // lib/httpd.c: "Connection closed on socket %d" and "Removing connection for socket %d"
    [GeneratedRegex(@"^(?:Connection closed on|Removing connection for) socket (\d+)")]
    private static partial Regex Closed();

    // lib/raop_handlers.h: "*** CLIENT MUST NOW ENTER PIN = \"%s\" AS AIRPLAY PASSWORD"
    [GeneratedRegex("CLIENT MUST NOW ENTER PIN = \"(\\d+)\"")]
    private static partial Regex PinPrompt();

    // lib/httpd.c: logged each time the server starts listening, including after a reset.
    private const string Listening = "Initialized server socket(s)";

    // uxplay.cpp log(): every error-level line gets this prefix.
    private const string ErrorPrefix = "*** ERROR: ";

    // uxplay.cpp conn_reset(): an info-level line, so no colon after ERROR.
    private const string LostConnection = "*** ERROR lost connection with client";

    private readonly HashSet<int> _openSockets = [];
    private string? _lastError;
    private bool _stopRequested;

    public EngineSnapshot Current { get; private set; } = EngineSnapshot.Stopped;

    /// <summary>The process has been launched but has not reported that it is listening yet.</summary>
    public EngineSnapshot Started()
    {
        _openSockets.Clear();
        _lastError = null;
        _stopRequested = false;
        return Current = new EngineSnapshot(EngineState.Starting);
    }

    /// <summary>The user asked to stop, so the coming exit is not an error.</summary>
    public void StopRequested() => _stopRequested = true;

    /// <summary>The engine could not be launched at all.</summary>
    public EngineSnapshot FailedToStart(string reason)
    {
        _openSockets.Clear();
        return Current = new EngineSnapshot(EngineState.Error, Message: reason);
    }

    /// <summary>The process ended.</summary>
    public EngineSnapshot Exited(int exitCode)
    {
        _openSockets.Clear();
        if (_stopRequested)
        {
            return Current = EngineSnapshot.Stopped with { EngineVersion = Current.EngineVersion };
        }

        string reason = _lastError is null
            ? $"The engine stopped by itself (exit code {exitCode})."
            : $"The engine stopped by itself: {_lastError}";
        return Current = new EngineSnapshot(EngineState.Error, Message: reason, EngineVersion: Current.EngineVersion);
    }

    /// <summary>Feed one line of engine output (stdout or stderr).</summary>
    public EngineSnapshot ProcessLine(string? line)
    {
        if (string.IsNullOrWhiteSpace(line) || Current.State is EngineState.Stopped or EngineState.Error)
        {
            return Current;
        }

        line = line.Trim();

        if (Banner().Match(line) is { Success: true } banner)
        {
            return Current = Current with { EngineVersion = banner.Groups[1].Value };
        }

        if (line.Contains(Listening, StringComparison.Ordinal))
        {
            _openSockets.Clear();
            // Keep a "lost connection" note if the listen line follows a reset.
            string? note = Current.State == EngineState.Ready ? Current.Message : null;
            return Current = new EngineSnapshot(EngineState.Ready, Message: note, EngineVersion: Current.EngineVersion);
        }

        if (Accepted().Match(line) is { Success: true } accepted)
        {
            _openSockets.Add(int.Parse(accepted.Groups[1].Value));
            return Current;
        }

        if (ConnectionRequest().Match(line) is { Success: true } request)
        {
            return Current = Current with
            {
                State = EngineState.Connected,
                ClientName = request.Groups[1].Value,
                Message = null,
            };
        }

        if (PinPrompt().Match(line) is { Success: true } pin)
        {
            return Current = Current with { Pin = pin.Groups[1].Value };
        }

        if (Closed().Match(line) is { Success: true } closed)
        {
            _openSockets.Remove(int.Parse(closed.Groups[1].Value));
            if (_openSockets.Count == 0 && Current.State == EngineState.Connected)
            {
                return Current = new EngineSnapshot(EngineState.Ready, EngineVersion: Current.EngineVersion);
            }

            return Current;
        }

        if (line.StartsWith(LostConnection, StringComparison.Ordinal))
        {
            _openSockets.Clear();
            return Current = new EngineSnapshot(
                EngineState.Ready,
                Message: "The connection to the Mac was lost. You can connect again.",
                EngineVersion: Current.EngineVersion);
        }

        if (line.StartsWith(ErrorPrefix, StringComparison.Ordinal))
        {
            // Many engine errors are not fatal, so only remember the text.
            // It is shown if the process then exits by itself.
            _lastError = line[ErrorPrefix.Length..].Trim();
        }

        return Current;
    }
}
