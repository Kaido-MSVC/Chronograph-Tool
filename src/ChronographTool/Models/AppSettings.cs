namespace ChronographTool.Models;

public sealed class AppSettings
{
    public int Version { get; set; } = 1;

    // 視窗一般狀態下的位置（實體像素）與工作區大小（DIP）。
    public int? WindowX { get; set; }
    public int? WindowY { get; set; }
    public double? WindowWidth { get; set; }
    public double? WindowHeight { get; set; }
    public bool WindowMaximized { get; set; }

    public int SelectedTab { get; set; }
    public bool SoundEnabled { get; set; } = true;
    public int CountdownHours { get; set; }
    public int CountdownMinutes { get; set; } = 5;
    public int CountdownSeconds { get; set; }

    /// <summary>視窗寬高的合理上限（DIP），超過就視為無效。</summary>
    private const double MaxWindowLength = 32767;

    /// <summary>
    /// 反序列化後的檢查：視窗寬高不合理時清成 null（改用預設大小），其他設定照常保留。
    /// 例如 1e999 會讀成無限大，之後存檔時無法寫成 JSON。
    /// </summary>
    public static string? Validate(AppSettings settings)
    {
        if (!IsValidLength(settings.WindowWidth) || !IsValidLength(settings.WindowHeight))
            settings.WindowWidth = settings.WindowHeight = null;
        return null;
    }

    private static bool IsValidLength(double? value) => value is null or (> 0 and <= MaxWindowLength);
}
