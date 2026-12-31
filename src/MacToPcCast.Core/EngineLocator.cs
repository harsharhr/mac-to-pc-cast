namespace MacToPcCast.Core;

/// <summary>
/// Finds the engine that ships next to the app and prepares its environment.
///
/// Bundle layout (built by scripts/bundle-engine.sh):
///   engine/bin/uxplay.exe            plus every DLL it needs
///   engine/lib/gstreamer-1.0/*.dll   GStreamer plugins
///   engine/libexec/gstreamer-1.0/gst-plugin-scanner.exe
/// </summary>
public static class EngineLocator
{
    /// <summary>Path of the built-in uxplay.exe, or null when this copy of the app has none.</summary>
    public static string? FindBundled(string appFolder)
    {
        string path = Path.Combine(appFolder, "engine", "bin", "uxplay.exe");
        return File.Exists(path) ? path : null;
    }

    /// <summary>
    /// Environment for a bundled engine, so it only uses its own GStreamer files
    /// and never a different GStreamer installed on the PC. Returns nothing for
    /// an engine that is not in the bundle layout.
    /// </summary>
    /// <param name="enginePath">Full path to uxplay.exe.</param>
    /// <param name="cacheFolder">A per-user folder where GStreamer may keep its plugin list.</param>
    /// <param name="currentPath">The current PATH value.</param>
    public static IReadOnlyDictionary<string, string> BundleEnvironment(
        string enginePath,
        string cacheFolder,
        string? currentPath)
    {
        string? bin = Path.GetDirectoryName(Path.GetFullPath(enginePath));
        string? root = bin is null ? null : Path.GetDirectoryName(bin);
        if (bin is null || root is null)
        {
            return new Dictionary<string, string>();
        }

        string plugins = Path.Combine(root, "lib", "gstreamer-1.0");
        if (!Directory.Exists(plugins))
        {
            return new Dictionary<string, string>();
        }

        var environment = new Dictionary<string, string>
        {
            // The plugin scanner lives outside bin, so it finds its DLLs through PATH.
            ["PATH"] = string.IsNullOrEmpty(currentPath) ? bin : bin + Path.PathSeparator + currentPath,
            ["GST_PLUGIN_SYSTEM_PATH_1_0"] = plugins,
            ["GST_PLUGIN_PATH_1_0"] = string.Empty,
            ["GST_PLUGIN_PATH"] = string.Empty,
            ["GST_REGISTRY_1_0"] = Path.Combine(cacheFolder, "gstreamer-registry.bin"),
        };

        string scanner = Path.Combine(root, "libexec", "gstreamer-1.0", "gst-plugin-scanner.exe");
        if (File.Exists(scanner))
        {
            environment["GST_PLUGIN_SCANNER_1_0"] = scanner;
        }

        return environment;
    }
}
