using System.ComponentModel;
using System.Diagnostics;
using System.Text;

namespace MacToPcCast.Core;

/// <summary>
/// Starts and stops the engine as a separate, unmodified process and reports
/// its state. Events are raised on background threads.
/// </summary>
public sealed class EngineController : IDisposable
{
    private readonly object _gate = new();
    private readonly EngineOutputTracker _tracker = new();
    private Process? _process;

    /// <summary>Raised whenever the state shown to the user changes.</summary>
    public event Action<EngineSnapshot>? Changed;

    /// <summary>Raised for every line the engine prints, for the log view.</summary>
    public event Action<string>? OutputLine;

    public EngineSnapshot Current
    {
        get
        {
            lock (_gate)
            {
                return _tracker.Current;
            }
        }
    }

    public bool IsRunning
    {
        get
        {
            lock (_gate)
            {
                return _process is not null;
            }
        }
    }

    /// <summary>Returns a plain-language problem with the engine path, or null when it looks usable.</summary>
    public static string? ValidateEnginePath(string? enginePath)
    {
        if (string.IsNullOrWhiteSpace(enginePath))
        {
            return "Choose where uxplay.exe is on this PC first.";
        }

        if (!File.Exists(enginePath))
        {
            return $"The engine file was not found: {enginePath}";
        }

        return null;
    }

    /// <param name="environment">Extra environment variables for the engine process, if any.</param>
    public void Start(
        string enginePath,
        IEnumerable<string> arguments,
        IReadOnlyDictionary<string, string>? environment = null)
    {
        EngineSnapshot snapshot;
        lock (_gate)
        {
            if (_process is not null)
            {
                return;
            }

            string? problem = ValidateEnginePath(enginePath);
            if (problem is not null)
            {
                snapshot = _tracker.FailedToStart(problem);
            }
            else
            {
                snapshot = Launch(enginePath, arguments, environment);
            }
        }

        Changed?.Invoke(snapshot);
    }

    /// <summary>
    /// Stops the engine. It is ended directly: UxPlay only shuts down cleanly on
    /// a console Ctrl+C, which a windowed app can't send to it reliably. The
    /// discovery service drops the advertisement when the process goes away.
    /// </summary>
    public void Stop()
    {
        Process? process;
        lock (_gate)
        {
            process = _process;
            if (process is null)
            {
                return;
            }

            _tracker.StopRequested();
        }

        try
        {
            process.Kill(entireProcessTree: true);
        }
        catch (Exception e) when (e is InvalidOperationException or Win32Exception or NotSupportedException)
        {
            // Already gone; the exit watcher reports it.
        }
    }

    /// <summary>Stops the engine and waits briefly, for use when the app closes.</summary>
    public void StopAndWait(TimeSpan timeout)
    {
        Process? process;
        lock (_gate)
        {
            process = _process;
        }

        Stop();
        try
        {
            process?.WaitForExit(timeout);
        }
        catch (Exception e) when (e is InvalidOperationException or Win32Exception)
        {
        }
    }

    public void Dispose() => StopAndWait(TimeSpan.FromSeconds(3));

    private EngineSnapshot Launch(
        string enginePath,
        IEnumerable<string> arguments,
        IReadOnlyDictionary<string, string>? environment)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = enginePath,
            WorkingDirectory = Path.GetDirectoryName(Path.GetFullPath(enginePath)) ?? string.Empty,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            // UxPlay switches its console output to UTF-8 on Windows.
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };
        foreach (string argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        foreach (var (name, value) in environment ?? new Dictionary<string, string>())
        {
            startInfo.Environment[name] = value;
        }

        var process = new Process { StartInfo = startInfo };
        process.OutputDataReceived += (_, e) => OnLine(process, e.Data);
        process.ErrorDataReceived += (_, e) => OnLine(process, e.Data);

        try
        {
            process.Start();
        }
        catch (Exception e) when (e is Win32Exception or InvalidOperationException)
        {
            process.Dispose();
            return _tracker.FailedToStart($"The engine could not be started: {e.Message}");
        }

        _process = process;
        EngineSnapshot snapshot = _tracker.Started();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        _ = WatchForExitAsync(process);
        return snapshot;
    }

    private void OnLine(Process source, string? line)
    {
        if (line is null)
        {
            return;
        }

        EngineSnapshot before, after;
        lock (_gate)
        {
            if (!ReferenceEquals(source, _process))
            {
                return;
            }

            before = _tracker.Current;
            after = _tracker.ProcessLine(line);
        }

        OutputLine?.Invoke(line);
        if (after != before)
        {
            Changed?.Invoke(after);
        }
    }

    private async Task WatchForExitAsync(Process process)
    {
        int exitCode = -1;
        try
        {
            // Also waits until all remaining output has been read.
            await process.WaitForExitAsync().ConfigureAwait(false);
            exitCode = process.ExitCode;
        }
        catch (Exception e) when (e is InvalidOperationException or Win32Exception)
        {
        }

        EngineSnapshot snapshot;
        lock (_gate)
        {
            if (!ReferenceEquals(process, _process))
            {
                return;
            }

            _process = null;
            snapshot = _tracker.Exited(exitCode);
        }

        process.Dispose();
        Changed?.Invoke(snapshot);
    }
}
