using Avalonia;
using Avalonia.Controls;
using ChronographTool.Models;
using ChronographTool.Views;

namespace ChronographTool.Tests;

/// <summary>
/// 以實測 Avalonia 12.2.1（Windows）記錄到的事件順序重播，確認只記下一般狀態的位置與大小。
/// </summary>
public class WindowGeometryTrackerTests
{
    private static readonly PixelPoint NormalPos = new(484, 210);
    private static readonly Size NormalSize = new(820, 620);
    private static readonly PixelPoint MaxPos = new(-8, -8);
    private static readonly Size MaxSize = new(1920, 1032);
    private static readonly PixelPoint FullPos = new(0, 0);
    private static readonly Size FullSize = new(1920, 1080);

    /// <summary>一筆事件：當下的 Avalonia 狀態、作業系統狀態、是否要求全螢幕、位置、大小。</summary>
    private sealed record Step(WindowState State, bool OsMax, bool FullReq, PixelPoint Pos, Size Size);

    private static WindowGeometryTracker Replay(params Step[] steps)
    {
        var t = new WindowGeometryTracker(NormalPos, NormalSize);
        foreach (var s in steps)
            t.Observe(WindowGeometryTracker.IsNormal(s.State, s.OsMax, osMinimized: false, s.FullReq), s.Pos, s.Size);
        return t;
    }

    private static void AssertNormal(WindowGeometryTracker t, PixelPoint pos, Size size)
    {
        Assert.Equal(pos, t.NormalPosition);
        Assert.Equal(size, t.NormalSize);
    }

    [Fact]
    public void Maximize_EventsBeforeStateChange_NotRecorded()
    {
        // 最大化：PositionChanged／SizeChanged 先到（WindowState 仍是 Normal，但作業系統已是最大化）。
        var t = Replay(
            new(WindowState.Normal, true, false, MaxPos, NormalSize),
            new(WindowState.Normal, true, false, MaxPos, MaxSize),
            new(WindowState.Maximized, true, false, MaxPos, MaxSize));
        AssertNormal(t, NormalPos, NormalSize);
    }

    [Fact]
    public void MaximizeRestoreMove_RecordsMovedNormalBounds()
    {
        var moved = new PixelPoint(300, 150);
        var t = Replay(
            new(WindowState.Normal, true, false, MaxPos, MaxSize),
            new(WindowState.Maximized, true, false, MaxPos, MaxSize),
            // 還原：事件先到時 WindowState 還是 Maximized，之後才變回 Normal（這時補記）。
            new(WindowState.Maximized, false, false, NormalPos, MaxSize),
            new(WindowState.Maximized, false, false, NormalPos, NormalSize),
            new(WindowState.Normal, false, false, NormalPos, NormalSize),
            new(WindowState.Normal, false, false, moved, NormalSize));
        AssertNormal(t, moved, NormalSize);
    }

    [Fact]
    public void EnterAndExitFullScreen_FromNormal_KeepsNormalBounds()
    {
        var t = Replay(
            new(WindowState.FullScreen, false, true, FullPos, NormalSize),
            new(WindowState.FullScreen, false, true, FullPos, FullSize));
        AssertNormal(t, NormalPos, NormalSize);

        // 離開：WindowState 先變回 Normal，位置與大小隨後才套回。
        t.Observe(WindowGeometryTracker.IsNormal(WindowState.Normal, false, false, false), NormalPos, FullSize);
        t.Observe(WindowGeometryTracker.IsNormal(WindowState.Normal, false, false, false), NormalPos, NormalSize);
        AssertNormal(t, NormalPos, NormalSize);
    }

    [Fact]
    public void FullScreenFromMaximized_NotRecorded()
    {
        var t = Replay(
            new(WindowState.FullScreen, true, true, MaxPos, new Size(1936, 1048)),
            new(WindowState.FullScreen, true, true, FullPos, FullSize),
            new(WindowState.Maximized, true, false, FullPos, FullSize),
            new(WindowState.Maximized, true, false, MaxPos, MaxSize));
        AssertNormal(t, NormalPos, NormalSize);
    }

    [Theory]
    [InlineData(WindowState.Normal, false, false, false, true)]
    [InlineData(WindowState.Normal, true, false, false, false)]   // 作業系統已最大化
    [InlineData(WindowState.Normal, false, true, false, false)]   // 作業系統已最小化
    [InlineData(WindowState.Normal, false, false, true, false)]   // 正在進入全螢幕
    [InlineData(WindowState.Maximized, false, false, false, false)]
    [InlineData(WindowState.Minimized, false, false, false, false)]
    [InlineData(WindowState.FullScreen, false, false, false, false)]
    public void IsNormal(WindowState state, bool osMax, bool osMin, bool fullReq, bool expected) =>
        Assert.Equal(expected, WindowGeometryTracker.IsNormal(state, osMax, osMin, fullReq));

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WriteTo_WritesNormalBoundsAndMaximizedFlag(bool maximized)
    {
        var t = Replay(new Step(WindowState.Normal, false, false, new PixelPoint(10, 20), new Size(700, 500)));
        var s = new AppSettings();
        t.WriteTo(s, maximized);
        Assert.Equal(maximized, s.WindowMaximized);
        Assert.Equal(10, s.WindowX);
        Assert.Equal(20, s.WindowY);
        Assert.Equal(700, s.WindowWidth);
        Assert.Equal(500, s.WindowHeight);
    }
}
