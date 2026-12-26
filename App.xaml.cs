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
            AppLog.Error("DispatcherUnhandledException", x.Exception);
            x.Handled = true;
        };
        base.OnStartup(e);
    }
}
