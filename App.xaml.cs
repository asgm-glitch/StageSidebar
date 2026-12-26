using System.Windows;

namespace StageSidebar;

public partial class App : Application
{
    private Mutex? _single;

    protected override void OnStartup(StartupEventArgs e)
    {
        _single = new Mutex(true, "StageSidebar.Single", out bool first);
        if (!first) { Shutdown(); Environment.Exit(0); }
        DispatcherUnhandledException += (_, x) =>
        {
            try
            {
                var dir = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "StageSidebar");
                System.IO.Directory.CreateDirectory(dir);
                var log = System.IO.Path.Combine(dir, "crash.log");
                if (!System.IO.File.Exists(log) || new System.IO.FileInfo(log).Length < 200_000)
                    System.IO.File.AppendAllText(log, $"{DateTime.Now}\n{x.Exception}\n\n");
            }
            catch { }
            x.Handled = true;
        };
        base.OnStartup(e);
    }
}
