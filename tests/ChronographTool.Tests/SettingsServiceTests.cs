using ChronographTool.Services;

namespace ChronographTool.Tests;

public sealed class SettingsServiceTests : IDisposable
{
    private readonly string directory = Path.Combine(Path.GetTempPath(), "ChronographTool.Tests", Guid.NewGuid().ToString("N"));
    private string SettingsPath => Path.Combine(directory, "settings.json");

    public SettingsServiceTests() => Directory.CreateDirectory(directory);

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Theory]
    [InlineData("1e999", "600")]
    [InlineData("800", "-1e999")]
    [InlineData("1e300", "600")]
    [InlineData("0", "600")]
    public void InvalidWindowSize_IsDropped_OtherSettingsKept_AndSaveWorks(string width, string height)
    {
        File.WriteAllText(SettingsPath, $$"""{"windowWidth":{{width}},"windowHeight":{{height}},"countdownMinutes":7}""");
        var settings = new SettingsService(SettingsPath);

        Assert.Equal(LoadOutcome.Loaded, settings.Load().Outcome);
        Assert.Null(settings.Current.WindowWidth);
        Assert.Null(settings.Current.WindowHeight);
        Assert.Equal(7, settings.Current.CountdownMinutes);
        Assert.True(settings.Save());
    }

    [Fact]
    public void ValidWindowSize_IsKept()
    {
        File.WriteAllText(SettingsPath, """{"windowWidth":800.5,"windowHeight":600}""");
        var settings = new SettingsService(SettingsPath);

        Assert.Equal(LoadOutcome.Loaded, settings.Load().Outcome);
        Assert.Equal(800.5, settings.Current.WindowWidth);
        Assert.Equal(600, settings.Current.WindowHeight);
    }
}
