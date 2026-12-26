using System.Windows;
using Forms = System.Windows.Forms;

namespace StageSidebar;

// One bar per screen. The first bar owns the tray, hotkeys and saving; the others only show their screen.
public partial class MainWindow
{
    static readonly List<MainWindow> Bars = new();
    readonly string? _screen; // null: the primary screen
    bool IsMain => _screen == null;

    Forms.Screen Display => Forms.Screen.AllScreens.FirstOrDefault(s => s.DeviceName == _screen) ?? Forms.Screen.PrimaryScreen!;
    Rect Dips(System.Drawing.Rectangle r) => new(r.X / Dpi, r.Y / Dpi, r.Width / Dpi, r.Height / Dpi);
    ScreenLook? _look;
    ScreenLook L => _look ??= _s.LookFor(Display.DeviceName);
    double _along; // mouse position along the bar

    Rect Work => Dips(Display.WorkingArea);
    Rect Whole => Dips(Display.Bounds);

    // a minimised window has no real position, so use the one it will return to
    static string ScreenOf(IntPtr h)
    {
        if (Native.IsIconic(h))
        {
            var p = new Native.PLACEMENT { length = System.Runtime.InteropServices.Marshal.SizeOf<Native.PLACEMENT>() };
            if (Native.GetWindowPlacement(h, ref p))
                return Forms.Screen.FromRectangle(System.Drawing.Rectangle.FromLTRB(p.normal.Left, p.normal.Top, p.normal.Right, p.normal.Bottom)).DeviceName;
        }
        return Forms.Screen.FromHandle(h).DeviceName;
    }

    bool Mine(IntPtr h) => !_s.AllScreens || _s.MirrorScreens || ScreenOf(h) == Display.DeviceName;
    // the bar standing on the window's own screen
    MainWindow HomeOf(IntPtr h) { var name = ScreenOf(h); return Bars.FirstOrDefault(b => b.Display.DeviceName == name) ?? this; }
    static List<IntPtr> All() => Native.GetAppWindows(IntPtr.Zero);

    // screens can be plugged in or out while running
    void SyncBars()
    {
        if (!IsMain) return;
        var want = _s.AllScreens ? Forms.Screen.AllScreens.Where(s => !s.Primary).Select(s => s.DeviceName).ToList() : new();
        foreach (var bar in Bars.Where(b => !b.IsMain && !want.Contains(b._screen!)).ToList()) bar.Close();
        foreach (var name in want.Where(n => Bars.All(b => b._screen != n))) new MainWindow(name).Show();
    }
}
