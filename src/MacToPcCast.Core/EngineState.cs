namespace MacToPcCast.Core;

public enum EngineState
{
    Stopped,
    Starting,
    Ready,
    Connected,
    Error,
}

/// <summary>What the window shows at one moment.</summary>
/// <param name="State">Overall state.</param>
/// <param name="ClientName">Name of the connected Mac, when known.</param>
/// <param name="Pin">PIN the Mac is asking for, when the engine printed one.</param>
/// <param name="Message">Extra detail: the reason for an error, or a note such as a lost connection.</param>
/// <param name="EngineVersion">UxPlay version from its banner line, when seen.</param>
public sealed record EngineSnapshot(
    EngineState State,
    string? ClientName = null,
    string? Pin = null,
    string? Message = null,
    string? EngineVersion = null)
{
    public static readonly EngineSnapshot Stopped = new(EngineState.Stopped);
}
