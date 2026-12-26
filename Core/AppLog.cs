using System.IO;

namespace StageSidebar;

static class AppLog
{
    static readonly object Gate = new();

    public static string LogDirectory { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "StageSidebar");

    static string LogPath => Path.Combine(LogDirectory, "crash.log");

    public static void Error(string context, Exception ex)
    {
        try
        {
            lock (Gate)
            {
                Directory.CreateDirectory(LogDirectory);
                if (!File.Exists(LogPath) || new FileInfo(LogPath).Length < 200_000)
                    File.AppendAllText(LogPath, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{context}]\n{ex}\n\n");
            }
        }
        catch { }
    }
}
