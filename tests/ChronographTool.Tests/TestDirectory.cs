namespace ChronographTool.Tests;

internal static class TestDirectory
{
    private const int MaxAttempts = 20;
    private static readonly TimeSpan RetryDelay = TimeSpan.FromMilliseconds(100);

    /// <summary>
    /// 刪除測試用的暫存資料夾。Windows 上其他程式（例如防毒掃描）可能短暫開啟剛寫入的檔案，
    /// 因此失敗時重試約 2 秒；仍刪不掉就照常拋出例外，不掩蓋真正沒關閉的檔案。
    /// </summary>
    public static void Delete(string path)
    {
        for (int attempt = 1; Directory.Exists(path); attempt++)
        {
            try
            {
                Directory.Delete(path, recursive: true);
                return;
            }
            catch (Exception ex) when (attempt < MaxAttempts && ex is (IOException or UnauthorizedAccessException))
            {
                Thread.Sleep(RetryDelay);
            }
        }
    }
}
