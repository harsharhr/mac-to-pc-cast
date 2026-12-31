using MacToPcCast.Core;

namespace MacToPcCast.Core.Tests;

public class EngineLocatorTests : IDisposable
{
    private readonly string _app = Path.Combine(Path.GetTempPath(), "mtpc-locator-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_app))
        {
            Directory.Delete(_app, recursive: true);
        }
    }

    private string MakeBundle(bool withScanner = true)
    {
        string bin = Path.Combine(_app, "engine", "bin");
        Directory.CreateDirectory(bin);
        Directory.CreateDirectory(Path.Combine(_app, "engine", "lib", "gstreamer-1.0"));
        string exe = Path.Combine(bin, "uxplay.exe");
        File.WriteAllText(exe, "stub");
        if (withScanner)
        {
            string libexec = Path.Combine(_app, "engine", "libexec", "gstreamer-1.0");
            Directory.CreateDirectory(libexec);
            File.WriteAllText(Path.Combine(libexec, "gst-plugin-scanner.exe"), "stub");
        }

        return exe;
    }

    [Fact]
    public void Finds_the_engine_next_to_the_app()
    {
        string exe = MakeBundle();
        Assert.Equal(exe, EngineLocator.FindBundled(_app));
    }

    [Fact]
    public void No_bundle_means_null()
    {
        Directory.CreateDirectory(_app);
        Assert.Null(EngineLocator.FindBundled(_app));
    }

    [Fact]
    public void Bundle_environment_points_only_at_bundled_files()
    {
        string exe = MakeBundle();
        var env = EngineLocator.BundleEnvironment(exe, Path.Combine(_app, "cache"), "OLDPATH");

        string root = Path.Combine(_app, "engine");
        Assert.Equal(Path.Combine(root, "bin") + Path.PathSeparator + "OLDPATH", env["PATH"]);
        Assert.Equal(Path.Combine(root, "lib", "gstreamer-1.0"), env["GST_PLUGIN_SYSTEM_PATH_1_0"]);
        Assert.Equal(string.Empty, env["GST_PLUGIN_PATH_1_0"]);
        Assert.Equal(Path.Combine(_app, "cache", "gstreamer-registry.bin"), env["GST_REGISTRY_1_0"]);
        Assert.EndsWith("gst-plugin-scanner.exe", env["GST_PLUGIN_SCANNER_1_0"]);
    }

    [Fact]
    public void Scanner_is_left_out_when_the_file_is_missing()
    {
        string exe = MakeBundle(withScanner: false);
        var env = EngineLocator.BundleEnvironment(exe, _app, null);
        Assert.False(env.ContainsKey("GST_PLUGIN_SCANNER_1_0"));
        Assert.Equal(Path.Combine(_app, "engine", "bin"), env["PATH"]);
    }

    [Fact]
    public void An_engine_outside_the_bundle_layout_gets_no_changes()
    {
        Directory.CreateDirectory(_app);
        string exe = Path.Combine(_app, "uxplay.exe");
        File.WriteAllText(exe, "stub");
        Assert.Empty(EngineLocator.BundleEnvironment(exe, _app, "OLDPATH"));
    }
}
