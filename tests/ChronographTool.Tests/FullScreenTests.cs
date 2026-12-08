using ChronographTool.Services;
using ChronographTool.ViewModels;

namespace ChronographTool.Tests;

public sealed class FullScreenTests : IDisposable
{
    private sealed class FakeUi : IUiServices
    {
        public Task<bool> ConfirmAsync(string title, string message, string confirmText) => Task.FromResult(true);
        public Task<UnsavedRecordsChoice> AskUnsavedRecordsAsync(string message, bool canRetry) => Task.FromResult(UnsavedRecordsChoice.Discard);
        public Task<Stream?> PickSaveFileAsync(string title, string suggestedName, string typeName, string extension) => Task.FromResult<Stream?>(null);
        public void AlertTimeUp(bool playSound) { }
    }

    private readonly string directory = Path.Combine(Path.GetTempPath(), "ChronographTool.Tests", Guid.NewGuid().ToString("N"));

    public FullScreenTests() => Directory.CreateDirectory(directory);

    public void Dispose() => Directory.Delete(directory, recursive: true);

    private MainWindowViewModel Create(int tab)
    {
        var settings = new SettingsService(Path.Combine(directory, "settings.json"));
        settings.Current.SelectedTab = tab;
        var records = new RecordRepository(Path.Combine(directory, "records.json"));
        return new MainWindowViewModel(records, settings, new FakeUi(), new FakeTimeProvider());
    }

    [Theory]
    [InlineData(MainWindowViewModel.StopwatchTab)]
    [InlineData(MainWindowViewModel.CountdownTab)]
    public void F11_TogglesOnTimerTabs(int tab)
    {
        var vm = Create(tab);

        Assert.True(vm.HandleShortcut(ShortcutAction.ToggleFullScreen));
        Assert.True(vm.IsFullScreen);
        Assert.True(vm.HandleShortcut(ShortcutAction.ToggleFullScreen));
        Assert.False(vm.IsFullScreen);
    }

    [Fact]
    public void Escape_ExitsOnlyWhenFullScreen()
    {
        var vm = Create(MainWindowViewModel.CountdownTab);
        Assert.False(vm.HandleShortcut(ShortcutAction.ExitFullScreen));   // 不攔截一般狀態下的 Esc

        vm.ToggleFullScreenCommand.Execute(null);
        Assert.True(vm.HandleShortcut(ShortcutAction.ExitFullScreen));
        Assert.False(vm.IsFullScreen);
    }

    [Fact]
    public void RecordsTab_DoesNotEnterFullScreen()
    {
        var vm = Create(MainWindowViewModel.RecordsTab);

        Assert.False(vm.HandleShortcut(ShortcutAction.ToggleFullScreen));
        vm.ToggleFullScreenCommand.Execute(null);
        Assert.False(vm.IsFullScreen);
    }

    [Fact]
    public void SwitchingTab_LeavesFullScreen()
    {
        var vm = Create(MainWindowViewModel.CountdownTab);
        vm.ToggleFullScreenCommand.Execute(null);

        vm.SelectedTab = MainWindowViewModel.RecordsTab;

        Assert.False(vm.IsFullScreen);
    }

    [Fact]
    public void StopwatchShortcutsStillWorkInFullScreen()
    {
        var vm = Create(MainWindowViewModel.StopwatchTab);
        vm.ToggleFullScreenCommand.Execute(null);

        Assert.True(vm.HandleShortcut(ShortcutAction.StartPause));
        Assert.True(vm.Stopwatch.IsRunning);
        Assert.True(vm.HandleShortcut(ShortcutAction.Lap));
        Assert.True(vm.Stopwatch.HasLaps);
        Assert.True(vm.HandleShortcut(ShortcutAction.StartPause));
        Assert.True(vm.HandleShortcut(ShortcutAction.Reset));
        Assert.False(vm.Stopwatch.HasStarted);
        Assert.True(vm.IsFullScreen);
    }

    [Fact]
    public void ShortcutsStillWorkInFullScreen()
    {
        var vm = Create(MainWindowViewModel.CountdownTab);
        vm.ToggleFullScreenCommand.Execute(null);

        Assert.True(vm.HandleShortcut(ShortcutAction.StartPause));
        Assert.True(vm.Countdown.IsRunning);
        Assert.True(vm.HandleShortcut(ShortcutAction.StartPause));
        Assert.True(vm.HandleShortcut(ShortcutAction.Reset));
        Assert.False(vm.Countdown.HasStarted);
        Assert.True(vm.IsFullScreen);
    }
}
