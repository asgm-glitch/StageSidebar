using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace StageSidebar;

public class Arrangement
{
    public DateTime Time { get; set; }
    public List<Spot> Spots { get; set; } = new();
}

public class ThemeFile
{
    public string Card { get; set; } = "";
    public string Text { get; set; } = "";
    public string Accent { get; set; } = "";
}

public partial class MainWindow
{
    // ---- the picture flies from its card to the middle of the screen
    void Fly(Item? it)
    {
        if (!_s.Fly || !_shown || it?.Bmp == null || !it.Frame.IsVisible) return;
        var wa = Work;
        double w = wa.Width * _s.StageWidth, h = wa.Height * _s.StageHeight;
        var ghost = new Window
        {
            WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, AllowsTransparency = true,
            Background = System.Windows.Media.Brushes.Transparent, ShowInTaskbar = false, ShowActivated = false, Topmost = true,
            Content = new Image { Source = it.Bmp, Stretch = System.Windows.Media.Stretch.Uniform },
            Left = _base.X + Canvas.GetLeft(it.Frame), Top = _base.Y + Canvas.GetTop(it.Frame),
            Width = it.Frame.Width, Height = it.Frame.Height,
        };
        var handle = new WindowInteropHelper(ghost).EnsureHandle();
        Native.SetWindowLong(handle, Native.GWL_EXSTYLE,
            Native.GetWindowLong(handle, Native.GWL_EXSTYLE) | Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE);
        ghost.Show();
        DoubleAnimation To(double value) => new(value, TimeSpan.FromMilliseconds(260))
        { EasingFunction = new CubicEase(), FillBehavior = FillBehavior.HoldEnd };
        ghost.BeginAnimation(Window.LeftProperty, To(wa.Left + (wa.Width - w) / 2));
        ghost.BeginAnimation(Window.TopProperty, To(wa.Top + (wa.Height - h) / 2));
        ghost.BeginAnimation(FrameworkElement.WidthProperty, To(w));
        ghost.BeginAnimation(FrameworkElement.HeightProperty, To(h));
        var end = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
        end.Tick += (_, _) => { end.Stop(); ghost.Close(); };
        end.Start();
    }

    // ---- history of screen arrangements (kept after closing the app)
    List<Spot> CurrentSpots()
    {
        var spots = new List<Spot>();
        foreach (var h in All())
        {
            var exe = ExeOf(h);
            if (exe == "" || Native.IsIconic(h) || !WindowBox(h, out var r)) continue;
            spots.Add(new Spot { Exe = exe, X = r.L, Y = r.T, W = r.R - r.L, H = r.B - r.T, Max = Native.IsZoomed(h) });
        }
        return spots;
    }

    static string Sign(List<Spot> spots) =>
        string.Join("|", spots.Select(p => $"{p.Exe},{p.X},{p.Y},{p.W},{p.H}").OrderBy(x => x));

    void Remember()
    {
        var now = CurrentSpots();
        if (now.Count == 0 || (_s.History.Count > 0 && Sign(_s.History[^1].Spots) == Sign(now))) return;
        _s.History.Add(new Arrangement { Time = DateTime.Now, Spots = now });
        if (_s.History.Count > 20) _s.History.RemoveAt(0);
        _s.Save();
    }

    void PutBack(List<Spot> spots)
    {
        var free = All();
        foreach (var p in spots)
        {
            var h = free.FirstOrDefault(x => ExeOf(x) == p.Exe);
            if (h == IntPtr.Zero) continue;
            free.Remove(h);
            Native.PlaceAt(new() { h }, p.X, p.Y, p.W, p.H);
            if (p.Max) Native.ShowWindow(h, 3);
        }
    }

    void GoBack()
    {
        var now = Sign(CurrentSpots());
        var old = _s.History.LastOrDefault(a => Sign(a.Spots) != now);
        if (old != null) PutBack(old.Spots);
    }

    static void DisposeMenuImages(Forms.ToolStripItemCollection items)
    {
        foreach (Forms.ToolStripItem item in items)
        {
            item.Image?.Dispose();
            item.Image = null;
        }
    }

    Forms.ToolStripMenuItem HistoryMenu()
    {
        var menu = new Forms.ToolStripMenuItem("سجل أشكال الشاشة");
        menu.DropDownItems.Add("(فاضي)");
        menu.DropDownOpening += (_, _) =>
        {
            DisposeMenuImages(menu.DropDownItems);
            menu.DropDownItems.Clear();
            menu.DropDownItems.Add("احفظ الشكل الحالي", null, (_, _) => Remember());
            foreach (var a in Enumerable.Reverse(_s.History))
            {
                var names = string.Join("، ", a.Spots.Select(p => Path.GetFileNameWithoutExtension(p.Exe)).Distinct().Take(3));
                menu.DropDownItems.Add($"{a.Time:dd/MM HH:mm}  {names}", Sketch(a.Spots), (_, _) => PutBack(a.Spots));
            }
        };
        menu.Disposed += (_, _) => DisposeMenuImages(menu.DropDownItems);
        return menu;
    }

    // ---- files that open with a workspace
    void AddFiles(string name)
    {
        var d = new Microsoft.Win32.OpenFileDialog { Multiselect = true, Title = "ملفات تتفتح مع مساحة " + name };
        if (d.ShowDialog() != true) return;
        _s.SpaceFiles[name] = d.FileNames.ToList();
        _s.Save();
    }

    // ---- share a theme on its own
    void ExportTheme()
    {
        var d = new Microsoft.Win32.SaveFileDialog { FileName = "my-theme.json", Filter = "JSON|*.json" };
        if (d.ShowDialog() == true)
            File.WriteAllText(d.FileName, JsonSerializer.Serialize(new ThemeFile { Card = _s.CardColor, Text = _s.TextColor, Accent = _s.AccentColor }));
    }

    void ImportTheme()
    {
        var d = new Microsoft.Win32.OpenFileDialog { Filter = "JSON|*.json" };
        if (d.ShowDialog() != true) return;
        try
        {
            var t = JsonSerializer.Deserialize<ThemeFile>(File.ReadAllText(d.FileName));
            if (t == null) return;
            (_s.CardColor, _s.TextColor, _s.AccentColor) = (t.Card, t.Text, t.Accent);
            _s.Save();
            LoadTheme();
            Arrange();
        }
        catch { MessageBox.Show("الملف ده مش ثيم صالح."); }
    }
}
