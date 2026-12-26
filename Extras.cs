using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace StageSidebar;

public class Spot
{
    public string Exe { get; set; } = "";
    public int X { get; set; }
    public int Y { get; set; }
    public int W { get; set; }
    public int H { get; set; }
    public bool Max { get; set; }
}

public partial class MainWindow
{
    [StructLayout(LayoutKind.Sequential)] struct Box { public int L, T, R, B; }
    [DllImport("user32.dll", EntryPoint = "GetWindowRect")] static extern bool WindowBox(IntPtr h, out Box r);
    [DllImport("user32.dll", EntryPoint = "GetWindowThreadProcessId")] static extern uint WindowPid(IntPtr h, out uint pid);

    readonly List<IntPtr> _recent = new();
    DateTime _wheelAt;

    void SetupExtras()
    {
        try { _tray.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath!); } catch { }

        if (IsMain) RecoverPeek();
        var menu = _tray.ContextMenuStrip!;
        var pause = new Forms.ToolStripMenuItem("إيقاف مؤقت") { CheckOnClick = true };
        pause.CheckedChanged += (_, _) => _paused = pause.Checked;
        menu.Items.Insert(0, new Forms.ToolStripMenuItem("إظهار / تثبيت الشريط", null, (_, _) =>
        {
            _pinned = !_pinned;
            _shown = true;
            _lastInside = DateTime.Now;
            Animate();
        }));
        menu.Items.Insert(1, SpacesMenu());
        menu.Items.Insert(1, pause);
        Loaded += (_, _) => Welcome();
        menu.Items.Insert(1, new Forms.ToolStripMenuItem("تشخيص", null, (_, _) => Diagnose()));

        MouseWheel += (_, e) =>
        {
            if (!_s.Wheel || _ordered.Count == 0 || (DateTime.Now - _wheelAt).TotalMilliseconds < 200) return;
            _wheelAt = DateTime.Now;
            var fg = Native.GetForegroundWindow();
            int i = _ordered.FindIndex(x => x.Hwnd == fg);
            int next = (i + (e.Delta < 0 ? 1 : -1) + _ordered.Count) % _ordered.Count;
            Activate(_ordered[Math.Max(0, next)].Hwnd);
        };
    }

    List<Item> Sorted(IEnumerable<Item> shown, IntPtr active)
    {
        if (_items.Any(i => i.Hwnd == active)) { _recent.Remove(active); _recent.Insert(0, active); }
        var list = shown.OrderByDescending(i => _s.Pinned.Contains(i.App))
            .ThenBy(i => !_s.Recent ? 0 : _recent.IndexOf(i.Hwnd) is var n && n >= 0 ? n : int.MaxValue);
        int max = (int)L.MaxCards;
        if (max < 1 && _s.AutoMax) max = Math.Clamp((int)(Work.Height / 160), 3, 6);
        return max >= 1 ? list.Take(max).ToList() : list.ToList();
    }

    void SaveSpace(string name)
    {
        _s.Spaces[name] = CurrentSpots();
        _s.Save();
    }

    void OpenSpace(string name)
    {
        var spots = _s.Spaces.GetValueOrDefault(name) ?? new();
        foreach (var exe in spots.Select(p => p.Exe).Distinct())
            if (!All().Any(h => ExeOf(h) == exe))
                try { Process.Start(new ProcessStartInfo(exe) { UseShellExecute = true }); } catch { }
        foreach (var file in _s.SpaceFiles.GetValueOrDefault(name) ?? new())
            try { Process.Start(new ProcessStartInfo(file) { UseShellExecute = true }); } catch { }

        // give new apps time to show their window, then put everything in place
        var wait = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
        wait.Tick += (_, _) => { wait.Stop(); Refresh(); PutBack(spots); };
        wait.Start();
    }

    // writes why the bar may be hidden, then opens the file
    void Diagnose()
    {
        double d = Dpi;
        var spot = _rest.IsEmpty ? _rest : System.Windows.Rect.Offset(_rest, _base.X, _base.Y);
        var lines = new List<string>
        {
            $"windows={_items.Count} cards={_ordered.Count} shown={_shown} smartHide={L.SmartHide} autoHide={L.AutoHide}",
            $"spot={spot} screen={System.Windows.SystemParameters.PrimaryScreenWidth}x{System.Windows.SystemParameters.PrimaryScreenHeight} dpi={d}",
        };
        if (!spot.IsEmpty)
            lines.AddRange(_items.Where(i => Native.Covers(i.Hwnd, spot.Left * d, spot.Top * d, spot.Right * d, spot.Bottom * d))
                .Select(i => "covered by: " + ExeOf(i.Hwnd)));
        var file = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "stagesidebar.txt");
        System.IO.File.WriteAllLines(file, lines);
        Process.Start(new ProcessStartInfo(file) { UseShellExecute = true });
    }
}
