namespace CococreamDock.Services;

/// <summary>Ghi lỗi vào %LOCALAPPDATA%\CococreamDock\log.txt, giữ tối đa ~1 MB.</summary>
internal static class Log
{
    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CococreamDock", "log.txt");
    private static readonly Lock Gate = new();

    public static void Error(string message, Exception? e = null) => Write("LỖI", e == null ? message : $"{message}: {e}");

    public static void Info(string message) => Write("INFO", message);

    private static void Write(string level, string message)
    {
        try
        {
            lock (Gate)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
                if (File.Exists(FilePath) && new FileInfo(FilePath).Length > 1_000_000) File.Delete(FilePath);
                File.AppendAllText(FilePath, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {level} {message}{Environment.NewLine}");
            }
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}
