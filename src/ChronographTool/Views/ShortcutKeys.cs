using Avalonia.Input;
using ChronographTool.ViewModels;

namespace ChronographTool.Views;

/// <summary>主視窗快捷鍵對照表：把按鍵事件換成 <see cref="ShortcutAction"/>。</summary>
internal static class ShortcutKeys
{
    private sealed record Entry(Key Key, PhysicalKey Physical, ShortcutAction Action, bool WorksInTextInput);

    private static readonly Entry[] Entries =
    [
        // 功能鍵不會輸入文字，焦點在輸入框時也有效。
        new(Key.F11, PhysicalKey.F11, ShortcutAction.ToggleFullScreen, WorksInTextInput: true),
        new(Key.Escape, PhysicalKey.Escape, ShortcutAction.ExitFullScreen, WorksInTextInput: true),
        new(Key.Space, PhysicalKey.Space, ShortcutAction.StartPause, WorksInTextInput: false),
        new(Key.L, PhysicalKey.L, ShortcutAction.Lap, WorksInTextInput: false),
        new(Key.R, PhysicalKey.R, ShortcutAction.Reset, WorksInTextInput: false),
        // F11 在不少筆電要按 Fn 才送得出來，提供 F 當替代。
        new(Key.F, PhysicalKey.F, ShortcutAction.ToggleFullScreen, WorksInTextInput: false),
    ];

    /// <summary>
    /// <paramref name="key"/> 或 <paramref name="physical"/> 任一符合就算數：
    /// 注音等中文輸入法啟用時字母與空白鍵的 Key 是 ImeProcessed，要靠 PhysicalKey（掃描碼）；
    /// 掃描碼不標準或沒有掃描碼的鍵盤，則靠 Key（虛擬鍵）。
    /// 有修飾鍵（Ctrl、Alt、Shift、Win）時一律不處理。
    /// </summary>
    public static ShortcutAction? Resolve(Key key, PhysicalKey physical, KeyModifiers modifiers, bool textInputFocused)
    {
        if (modifiers != KeyModifiers.None) return null;
        foreach (var entry in Entries)
        {
            bool matches = (physical != PhysicalKey.None && physical == entry.Physical) || key == entry.Key;
            if (matches && (entry.WorksInTextInput || !textInputFocused)) return entry.Action;
        }
        return null;
    }
}
