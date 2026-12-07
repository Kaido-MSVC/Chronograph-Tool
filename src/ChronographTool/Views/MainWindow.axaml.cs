using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using ChronographTool.Models;
using ChronographTool.ViewModels;

namespace ChronographTool.Views;

public partial class MainWindow : Window
{
    private PixelPoint normalPosition;
    private Size normalSize;
    private bool spaceHandled;
    // 進入全螢幕前的狀態（一般或最大化），離開與存設定時使用。
    private WindowState stateBeforeFullScreen = WindowState.Normal;
    private MainWindowViewModel? observedViewModel;

    // 供 XAML 預覽器使用。
    public MainWindow() : this(new AppSettings()) { }

    public MainWindow(AppSettings settings)
    {
        InitializeComponent();
        UiServices = new WindowUiServices(this);
        RestoreGeometry(settings);

        AddHandler(KeyDownEvent, OnPreviewKeyDown, RoutingStrategies.Tunnel);
        AddHandler(KeyUpEvent, OnPreviewKeyUp, RoutingStrategies.Tunnel);
        PositionChanged += (_, _) => TrackNormalBounds();
        SizeChanged += (_, _) => TrackNormalBounds();
        Closing += OnClosing;
    }

    private bool closeConfirmed;
    private bool unsavedPromptOpen;

    /// <summary>收尾後若紀錄仍寫不進去，先取消關閉並詢問使用者，避免直接遺失紀錄。</summary>
    private async void OnClosing(object? sender, WindowClosingEventArgs e)
    {
        FinishSession();
        if (closeConfirmed || ViewModel is not { HasUnsavedRecords: true } vm) return;

        e.Cancel = true;
        if (unsavedPromptOpen) return;
        unsavedPromptOpen = true;
        try
        {
            if (!await vm.ResolveUnsavedRecordsAsync()) return;
        }
        finally
        {
            unsavedPromptOpen = false;
        }
        closeConfirmed = true;
        Close();
    }

    public IUiServices UiServices { get; }

    private void OnAboutClick(object? sender, RoutedEventArgs e)
    {
        _ = new AboutDialog().ShowDialog(this);
    }

    private MainWindowViewModel? ViewModel => DataContext as MainWindowViewModel;

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (observedViewModel is not null) observedViewModel.PropertyChanged -= OnViewModelPropertyChanged;
        observedViewModel = ViewModel;
        if (observedViewModel is not null) observedViewModel.PropertyChanged += OnViewModelPropertyChanged;
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainWindowViewModel.IsFullScreen) && sender is MainWindowViewModel vm)
            ApplyFullScreen(vm.IsFullScreen);
    }

    private void ApplyFullScreen(bool fullScreen)
    {
        if (fullScreen)
        {
            if (WindowState == WindowState.FullScreen) return;
            stateBeforeFullScreen = WindowState == WindowState.Maximized ? WindowState.Maximized : WindowState.Normal;
            WindowState = WindowState.FullScreen;
        }
        else if (WindowState == WindowState.FullScreen)
        {
            WindowState = stateBeforeFullScreen;
        }
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        // 從全螢幕頂端浮出的標題列按最大化／最小化等，視窗會自行離開全螢幕；同步回 ViewModel 以還原版面。
        if (change.Property == WindowStateProperty
            && change.GetNewValue<WindowState>() != WindowState.FullScreen
            && ViewModel is { IsFullScreen: true } vm)
        {
            vm.IsFullScreen = false;
        }
    }

    /// <summary>收尾：存備註、進行中的計時、設定與視窗位置。可重複呼叫。</summary>
    public void FinishSession()
    {
        // 備註編輯框以 PropertyChanged 更新 ViewModel，即使還沒離開焦點，
        // Shutdown 內的 CommitNote 也會寫入最後一次輸入。
        ViewModel?.Shutdown(WriteGeometry);
    }

    /// <summary>第二個實體啟動時呼叫：還原並帶到前景。</summary>
    public void BringToFront()
    {
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        Show();
        Activate();
    }

    private void OnPreviewKeyDown(object? sender, KeyEventArgs e)
    {
        if (ViewModel is not { } vm || e.KeyModifiers != KeyModifiers.None) return;

        ShortcutAction? action = ShortcutKey(e) switch
        {
            // F11／Esc 不會輸入文字，焦點在輸入框時也有效。
            PhysicalKey.F11 => ShortcutAction.ToggleFullScreen,
            PhysicalKey.Escape => ShortcutAction.ExitFullScreen,
            _ when IsTextInputFocused() => null,
            PhysicalKey.Space => ShortcutAction.StartPause,
            PhysicalKey.L => ShortcutAction.Lap,
            PhysicalKey.R => ShortcutAction.Reset,
            _ => null,
        };
        if (action is { } a && vm.HandleShortcut(a))
        {
            e.Handled = true;
            // 空白鍵的放開事件也要攔下，避免觸發目前有焦點的按鈕或核取方塊。
            if (a == ShortcutAction.StartPause) spaceHandled = true;
        }
    }

    /// <summary>
    /// 中文輸入法（如注音）啟用時，字母與空白鍵的 Key 會是 ImeProcessed，
    /// 因此以實體按鍵位置判斷；沒有實體鍵資訊時才退回 Key。
    /// </summary>
    private static PhysicalKey ShortcutKey(KeyEventArgs e) => e.PhysicalKey != PhysicalKey.None
        ? e.PhysicalKey
        : e.Key switch
        {
            Key.Space => PhysicalKey.Space,
            Key.L => PhysicalKey.L,
            Key.R => PhysicalKey.R,
            Key.F11 => PhysicalKey.F11,
            Key.Escape => PhysicalKey.Escape,
            _ => PhysicalKey.None,
        };

    private void OnPreviewKeyUp(object? sender, KeyEventArgs e)
    {
        if (ShortcutKey(e) == PhysicalKey.Space && spaceHandled)
        {
            spaceHandled = false;
            e.Handled = true;
        }
    }

    private bool IsTextInputFocused()
    {
        var focused = FocusManager?.GetFocusedElement() as Visual;
        // 進入全螢幕後，原本有焦點的輸入框被隱藏但焦點可能還留著；看不到的不算，快捷鍵照常可用。
        if (focused is not { IsEffectivelyVisible: true }) return false;
        for (var v = focused; v is not null; v = v.GetVisualParent())
        {
            if (v is TextBox or ComboBox or CalendarDatePicker or NumericUpDown) return true;
        }
        return false;
    }

    private void RestoreGeometry(AppSettings s)
    {
        if (s.WindowWidth is { } w && s.WindowHeight is { } h && w >= MinWidth && h >= MinHeight)
        {
            Width = w;
            Height = h;
        }

        if (s.WindowX is { } x && s.WindowY is { } y && IsOnScreen(new PixelPoint(x, y)))
        {
            WindowStartupLocation = WindowStartupLocation.Manual;
            Position = new PixelPoint(x, y);
        }

        if (s.WindowMaximized) WindowState = WindowState.Maximized;
        normalPosition = Position;
        normalSize = new Size(Width, Height);
    }

    /// <summary>標題列附近要落在某個螢幕的工作區內，避免螢幕配置改變後視窗跑到看不到的地方。</summary>
    private bool IsOnScreen(PixelPoint topLeft)
    {
        var probe = new PixelPoint(topLeft.X + 80, topLeft.Y + 16);
        return Screens.All.Any(screen => screen.WorkingArea.Contains(probe));
    }

    private void TrackNormalBounds()
    {
        // 切換全螢幕的過程中可能短暫回報 Normal 狀態與全螢幕尺寸，不要記成一般視窗大小。
        if (WindowState != WindowState.Normal || ViewModel is { IsFullScreen: true }) return;
        normalPosition = Position;
        normalSize = ClientSize;
    }

    private void WriteGeometry(AppSettings s)
    {
        TrackNormalBounds();
        // 全螢幕中關閉：存進入全螢幕前的狀態，下次以一般或最大化開啟。
        var state = WindowState == WindowState.FullScreen ? stateBeforeFullScreen : WindowState;
        s.WindowMaximized = state == WindowState.Maximized;
        s.WindowX = normalPosition.X;
        s.WindowY = normalPosition.Y;
        s.WindowWidth = normalSize.Width;
        s.WindowHeight = normalSize.Height;
    }
}
