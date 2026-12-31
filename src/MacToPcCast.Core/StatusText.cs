namespace MacToPcCast.Core;

/// <summary>Plain-language wording for each state, kept out of the UI so it can be tested.</summary>
public static class StatusText
{
    public static string Title(EngineSnapshot snapshot) => snapshot.State switch
    {
        EngineState.Stopped => "Stopped",
        EngineState.Starting => "Starting…",
        EngineState.Ready => "Ready",
        EngineState.Connected => string.IsNullOrWhiteSpace(snapshot.ClientName)
            ? "Mac connected"
            : $"Connected: {snapshot.ClientName}",
        EngineState.Error => "Something went wrong",
        _ => snapshot.State.ToString(),
    };

    public static string Detail(EngineSnapshot snapshot, string pcName)
    {
        if (!string.IsNullOrWhiteSpace(snapshot.Pin) && snapshot.State is EngineState.Ready or EngineState.Connected)
        {
            return $"Type this code on your Mac: {snapshot.Pin}";
        }

        return snapshot.State switch
        {
            EngineState.Stopped => "Press Start, then choose this PC from Screen Mirroring on your Mac.",
            EngineState.Starting => "Getting ready. This usually takes a few seconds.",
            EngineState.Ready => snapshot.Message
                ?? $"On your Mac, open Control Centre > Screen Mirroring and choose \"{pcName}\".",
            EngineState.Connected => "Your Mac is casting to this PC.",
            EngineState.Error => snapshot.Message ?? "The engine reported a problem. Open the details below.",
            _ => string.Empty,
        };
    }
}
