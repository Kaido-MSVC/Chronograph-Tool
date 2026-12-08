using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;

namespace ChronographTool.Views;

/// <summary>
/// top Pivot 風格的分頁：選取項目下方畫一條 accent 指示線，切換分頁時指示線滑到新項目。
/// 樣板與外觀在 Styles/FluentControls.axaml 的 PivotTabControl；這裡只負責計算指示線位置。
/// </summary>
public sealed class PivotTabControl : TabControl
{
    private static readonly TimeSpan SlideDuration = TimeSpan.FromMilliseconds(200);

    private Border? indicator;
    private Control? strip;
    private Transitions? slide;

    // 沿用 TabControl 的樣式選擇器（例如 FluentTheme 的鍵盤焦點樣式）。
    protected override Type StyleKeyOverride => typeof(TabControl);

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        if (strip is not null) strip.SizeChanged -= OnStripSizeChanged;

        indicator = e.NameScope.Find<Border>("PART_Indicator");
        strip = e.NameScope.Find<Control>("TabStrip");
        if (strip is not null) strip.SizeChanged += OnStripSizeChanged;
        if (indicator is not null) indicator.Opacity = 0;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == SelectedIndexProperty) UpdateIndicator(animate: true);
    }

    // 版面第一次排好、視窗字型或 DPI 改變、離開全螢幕重新顯示分頁列時，直接定位不播動畫。
    private void OnStripSizeChanged(object? sender, SizeChangedEventArgs e) => UpdateIndicator(animate: false);

    private void UpdateIndicator(bool animate)
    {
        if (indicator is null || strip is null) return;
        if (ContainerFromIndex(SelectedIndex) is not Control item || item.Bounds.Width <= 0)
        {
            indicator.Opacity = 0;
            return;
        }
        if (item.TranslatePoint(new Point(item.Bounds.Width / 2, 0), strip) is not { } center) return;

        if (animate && indicator.Opacity > 0)
        {
            indicator.Transitions = slide ??=
            [
                new ThicknessTransition
                {
                    Property = MarginProperty,
                    Duration = SlideDuration,
                    Easing = new SplineEasing { X1 = 0, Y1 = 0, X2 = 0, Y2 = 1 },
                },
            ];
        }
        else
        {
            indicator.Transitions = null;
        }

        var margin = indicator.Margin;
        indicator.Margin = new Thickness(center.X - indicator.Width / 2, margin.Top, margin.Right, margin.Bottom);
        indicator.Opacity = 1;
    }
}
