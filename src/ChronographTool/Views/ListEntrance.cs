using System.Collections.Specialized;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;

namespace ChronographTool.Views;

/// <summary>
/// 清單項目的進場動畫（淡入＋往下滑 8px，200ms decelerate）。
/// 只在資料來源「新增」項目時，對那一個新項目播放一次；捲動、切換分頁回來、容器重建都不會重播，
/// 因為觸發點是集合的 Add 事件，而不是項目容器載入（樣式動畫會在容器每次掛上視覺樹時重播）。
/// </summary>
public static class ListEntrance
{
    public static readonly AttachedProperty<bool> AnimateNewItemsProperty =
        AvaloniaProperty.RegisterAttached<ItemsControl, bool>("AnimateNewItems", typeof(ListEntrance));

    private static readonly Animation Entrance = new()
    {
        Duration = TimeSpan.FromMilliseconds(200),
        Easing = new SplineEasing { X1 = 0, Y1 = 0, X2 = 0, Y2 = 1 },
        Children =
        {
            new KeyFrame
            {
                Cue = new Cue(0),
                Setters = { new Setter(Visual.OpacityProperty, 0d), new Setter(TranslateTransform.YProperty, -8d) },
            },
            new KeyFrame
            {
                Cue = new Cue(1),
                Setters = { new Setter(Visual.OpacityProperty, 1d), new Setter(TranslateTransform.YProperty, 0d) },
            },
        },
    };

    static ListEntrance()
    {
        AnimateNewItemsProperty.Changed.AddClassHandler<ItemsControl>(OnAnimateNewItemsChanged);
    }

    public static bool GetAnimateNewItems(ItemsControl control) => control.GetValue(AnimateNewItemsProperty);

    public static void SetAnimateNewItems(ItemsControl control, bool value) => control.SetValue(AnimateNewItemsProperty, value);

    // 每個 ItemsControl 只建立一次處理常式，關閉屬性時才能用同一個委派解除訂閱。
    private static readonly ConditionalWeakTable<ItemsControl, NotifyCollectionChangedEventHandler> Handlers = [];

    private static void OnAnimateNewItemsChanged(ItemsControl control, AvaloniaPropertyChangedEventArgs e)
    {
        var handler = Handlers.GetValue(control, c => (_, args) => OnItemsChanged(c, args));
        control.Items.CollectionChanged -= handler;
        if (e.NewValue is true) control.Items.CollectionChanged += handler;
    }

    private static void OnItemsChanged(ItemsControl control, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action != NotifyCollectionChangedAction.Add || e.NewItems is not { Count: > 0 } items) return;
        // 不在畫面上（例如切到其他分頁）時不播放。
        if (TopLevel.GetTopLevel(control) is null || !control.IsEffectivelyVisible) return;

        int first = e.NewStartingIndex;
        if (first < 0) return;
        // 非虛擬化面板的容器會在 ItemsControl 自己處理同一事件時同步建立；若尚未建立，等版面更新後再找。
        if (!Play(control, first, items.Count))
            Dispatcher.UIThread.Post(() => Play(control, first, items.Count), DispatcherPriority.Loaded);
    }

    private static bool Play(ItemsControl control, int first, int count)
    {
        bool found = false;
        for (int i = first; i < first + count; i++)
        {
            if (control.ContainerFromIndex(i) is not Visual container) continue;
            found = true;
            _ = Entrance.RunAsync(container);
        }
        return found;
    }
}
