using Avalonia.Input;
using ChronographTool.ViewModels;
using ChronographTool.Views;

namespace ChronographTool.Tests;

public class ShortcutKeysTests
{
    [Theory]
    // 一般實體鍵盤：Key 與 PhysicalKey 都有值。
    [InlineData(Key.F11, PhysicalKey.F11, ShortcutAction.ToggleFullScreen)]
    [InlineData(Key.Escape, PhysicalKey.Escape, ShortcutAction.ExitFullScreen)]
    [InlineData(Key.Space, PhysicalKey.Space, ShortcutAction.StartPause)]
    [InlineData(Key.R, PhysicalKey.R, ShortcutAction.Reset)]
    [InlineData(Key.L, PhysicalKey.L, ShortcutAction.Lap)]
    [InlineData(Key.F, PhysicalKey.F, ShortcutAction.ToggleFullScreen)]
    // 注音輸入法：字母與空白鍵的 Key 是 ImeProcessed，只能靠 PhysicalKey。
    [InlineData(Key.ImeProcessed, PhysicalKey.Space, ShortcutAction.StartPause)]
    [InlineData(Key.ImeProcessed, PhysicalKey.F, ShortcutAction.ToggleFullScreen)]
    // 沒有掃描碼（PhysicalKey 為 None）：靠 Key。
    [InlineData(Key.F11, PhysicalKey.None, ShortcutAction.ToggleFullScreen)]
    // 掃描碼不標準、換算成別的實體鍵：仍以 Key 判斷，不能因此漏掉 F11。
    [InlineData(Key.F11, PhysicalKey.LaunchApp1, ShortcutAction.ToggleFullScreen)]
    [InlineData(Key.Escape, PhysicalKey.None, ShortcutAction.ExitFullScreen)]
    public void Resolves(Key key, PhysicalKey physical, ShortcutAction expected) =>
        Assert.Equal(expected, ShortcutKeys.Resolve(key, physical, KeyModifiers.None, textInputFocused: false));

    [Theory]
    [InlineData(Key.F11, PhysicalKey.F11, ShortcutAction.ToggleFullScreen)]
    [InlineData(Key.Escape, PhysicalKey.Escape, ShortcutAction.ExitFullScreen)]
    public void FunctionKeys_WorkInTextInput(Key key, PhysicalKey physical, ShortcutAction expected) =>
        Assert.Equal(expected, ShortcutKeys.Resolve(key, physical, KeyModifiers.None, textInputFocused: true));

    [Theory]
    [InlineData(Key.F, PhysicalKey.F)]
    [InlineData(Key.Space, PhysicalKey.Space)]
    [InlineData(Key.R, PhysicalKey.R)]
    [InlineData(Key.L, PhysicalKey.L)]
    public void CharacterKeys_IgnoredInTextInput(Key key, PhysicalKey physical) =>
        Assert.Null(ShortcutKeys.Resolve(key, physical, KeyModifiers.None, textInputFocused: true));

    [Theory]
    [InlineData(KeyModifiers.Control)]
    [InlineData(KeyModifiers.Alt)]
    [InlineData(KeyModifiers.Shift)]
    public void WithModifiers_Ignored(KeyModifiers modifiers)
    {
        Assert.Null(ShortcutKeys.Resolve(Key.F, PhysicalKey.F, modifiers, textInputFocused: false));
        Assert.Null(ShortcutKeys.Resolve(Key.F11, PhysicalKey.F11, modifiers, textInputFocused: false));
    }

    [Fact]
    public void UnrelatedKey_Ignored() =>
        Assert.Null(ShortcutKeys.Resolve(Key.A, PhysicalKey.A, KeyModifiers.None, textInputFocused: false));
}
