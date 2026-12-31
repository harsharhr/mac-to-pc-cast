using MacToPcCast.Core;

namespace MacToPcCast.Core.Tests;

public class EngineArgumentsTests
{
    [Fact]
    public void Builds_name_and_no_hostname_suffix()
    {
        var args = EngineArguments.Build(new AppSettings { PcName = "Living Room PC" });
        Assert.Equal(["-n", "Living Room PC", "-nh"], args);
    }

    [Fact]
    public void Trims_the_name()
    {
        var args = EngineArguments.Build(new AppSettings { PcName = "  Desk  " });
        Assert.Equal("Desk", args[1]);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    [InlineData("two\nlines")]
    [InlineData("-fs")]
    public void Rejects_bad_names(string? name)
    {
        Assert.NotNull(EngineArguments.ValidateName(name));
        Assert.Throws<ArgumentException>(() => EngineArguments.Build(new AppSettings { PcName = name! }));
    }

    [Fact]
    public void Name_length_is_counted_in_utf8_bytes()
    {
        Assert.Null(EngineArguments.ValidateName(new string('a', 63)));
        Assert.NotNull(EngineArguments.ValidateName(new string('a', 64)));
        // 22 three-byte characters = 66 bytes, although only 22 characters long.
        Assert.NotNull(EngineArguments.ValidateName(new string('日', 22)));
    }

    [Fact]
    public void Accepts_non_english_names()
    {
        Assert.Null(EngineArguments.ValidateName("ಹರ್ಷ PC"));
    }
}

public class SettingsStoreTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "mtpc-tests-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    [Fact]
    public void Missing_file_gives_defaults()
    {
        AppSettings settings = new SettingsStore(Path.Combine(_folder, "none.json")).Load();
        Assert.Equal(Environment.MachineName, settings.PcName);
        Assert.Equal(string.Empty, settings.EnginePath);
    }

    [Fact]
    public void Saves_and_loads_creating_the_folder()
    {
        var store = new SettingsStore(Path.Combine(_folder, "deep", "settings.json"));
        var saved = new AppSettings { PcName = "Desk PC", EnginePath = @"C:\Tools\uxplay.exe" };
        store.Save(saved);
        Assert.Equal(saved, store.Load());
    }

    [Fact]
    public void Damaged_file_gives_defaults()
    {
        Directory.CreateDirectory(_folder);
        string path = Path.Combine(_folder, "settings.json");
        File.WriteAllText(path, "{ not json");
        Assert.Equal(Environment.MachineName, new SettingsStore(path).Load().PcName);
    }
}

public class StatusTextTests
{
    [Fact]
    public void Ready_tells_the_user_which_name_to_pick()
    {
        string detail = StatusText.Detail(new EngineSnapshot(EngineState.Ready), "Desk PC");
        Assert.Contains("Desk PC", detail);
    }

    [Fact]
    public void Connected_shows_the_mac_name()
    {
        Assert.Equal("Connected: MacBook", StatusText.Title(new EngineSnapshot(EngineState.Connected, ClientName: "MacBook")));
        Assert.Equal("Mac connected", StatusText.Title(new EngineSnapshot(EngineState.Connected)));
    }

    [Fact]
    public void Pin_takes_priority_while_running()
    {
        Assert.Contains("4821", StatusText.Detail(new EngineSnapshot(EngineState.Ready, Pin: "4821"), "Desk PC"));
    }

    [Fact]
    public void Error_shows_the_reason()
    {
        Assert.Equal("boom", StatusText.Detail(new EngineSnapshot(EngineState.Error, Message: "boom"), "Desk PC"));
    }
}
