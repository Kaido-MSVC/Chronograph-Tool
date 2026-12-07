using Avalonia;
using Avalonia.Controls;
using ChronographTool.Models;

namespace ChronographTool.Views;

/// <summary>
/// 記住視窗在「一般狀態」下的位置（實體像素）與工作區大小（DIP），供下次啟動還原。
/// </summary>
/// <remarks>
/// 只在確定是一般狀態時記錄，不依賴事件順序。實測 Avalonia 12.2.1（Windows）：
/// 最大化時 PositionChanged／SizeChanged 先帶著最大化外框觸發，WindowState 之後才變成 Maximized；
/// 還原時則是事件先帶著一般數值觸發，WindowState 之後才變回 Normal。
/// 因此同時參考作業系統的視窗狀態（IsZoomed／IsIconic，當下就是正確值），
/// 並在 WindowState 變回 Normal 時再記錄一次。
/// </remarks>
internal sealed class WindowGeometryTracker(PixelPoint position, Size clientSize)
{
    public PixelPoint NormalPosition { get; private set; } = position;
    public Size NormalSize { get; private set; } = clientSize;

    /// <summary>Avalonia 與作業系統都認為是一般狀態，且沒有在全螢幕（含正在進出全螢幕）。</summary>
    public static bool IsNormal(WindowState state, bool osMaximized, bool osMinimized, bool fullScreenRequested) =>
        state == WindowState.Normal && !osMaximized && !osMinimized && !fullScreenRequested;

    /// <summary>位置、大小或狀態改變時呼叫；不是一般狀態就忽略。</summary>
    public void Observe(bool isNormal, PixelPoint position, Size clientSize)
    {
        if (!isNormal) return;
        NormalPosition = position;
        NormalSize = clientSize;
    }

    public void WriteTo(AppSettings settings, bool maximized)
    {
        settings.WindowMaximized = maximized;
        settings.WindowX = NormalPosition.X;
        settings.WindowY = NormalPosition.Y;
        settings.WindowWidth = NormalSize.Width;
        settings.WindowHeight = NormalSize.Height;
    }
}
