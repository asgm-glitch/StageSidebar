using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace StageSidebar;

public partial class MainWindow
{
    [DllImport("user32.dll", EntryPoint = "FindWindowExW", CharSet = CharSet.Unicode)]
    static extern IntPtr FindChild(IntPtr parent, IntPtr after, string cls, string? title);

    readonly Popup _peek = new() { AllowsTransparency = true, StaysOpen = true };
    Item? _hovered;
    int _ticks, _clock;
    bool _iconsHidden, _restored;

    void SetupMore()
    {
        _iconsHidden = IsMain && _s.HideIcons; // the first poll restores them if a crash left them hidden
        var poll = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        poll.Tick += (_, _) =>
        {
            Peek();
            SetIcons(_s.StageMode && _s.HideIcons && !OnDesktop());
            if (IsMain && !_restored && All().Count > 0) RestoreGroups();
            if (IsMain && ++_clock % 480 == 0) Remember(); // every 2 minutes
        };
        poll.Start();
        Closed += (_, _) => poll.Stop();
        Closed += (_, _) => SetIcons(false);

        var items = _tray.ContextMenuStrip!.Items;
        items.Insert(1, new Forms.ToolStripMenuItem("رجّعني للترتيب اللي فات", null, (_, _) => GoBack()));
        items.Insert(2, HistoryMenu());
        items.Insert(3, new Forms.ToolStripMenuItem("لون التمييز من الخلفية", null, (_, _) => WallpaperColor()));
        items.Insert(3, new Forms.ToolStripMenuItem("تصدير الإعدادات", null, (_, _) => Export()));
        items.Insert(4, new Forms.ToolStripMenuItem("استيراد الإعدادات", null, (_, _) => Import()));
    }

    // large preview with minimise / close buttons
    void Peek()
    {
        if (_peek.IsOpen && _peek.Child.IsMouseOver) return;
        var over = _s.Preview && _drag == null && !_menuOpen ? _ordered.FirstOrDefault(i => i.Frame.IsMouseOver) : null;
        if (over != _hovered) { _hovered = over; _ticks = 0; _peek.IsOpen = false; return; }
        if (over?.Bmp == null || ++_ticks != 3) return;

        var h = over.Hwnd;
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = System.Windows.HorizontalAlignment.Center };
        void Add(string icon, string tip, Action run)
        {
            var b = new Button { Content = icon, ToolTip = tip, FontFamily = new FontFamily("Segoe MDL2 Assets"), Margin = new System.Windows.Thickness(4), Padding = new System.Windows.Thickness(12, 2, 12, 2) };
            b.Click += (_, _) => { _peek.IsOpen = false; run(); };
            buttons.Children.Add(b);
        }
        Add("\uE921", "تصغير", () => Native.ShowWindow(h, Native.SW_MINIMIZE));
        Add("\uE8BB", "قفل", () => CloseApp(h));
        Add("\uE74F", "كتم الصوت", () => Sound.ToggleMute(over.App));

        var panel = new StackPanel();
        var picture = new Image
        {
            Source = over.Bmp,
            Width = _s.PreviewWidth,
            MaxHeight = System.Windows.SystemParameters.WorkArea.Height * 0.75,
        };
        panel.Children.Add(picture);
        panel.Children.Add(buttons);
        _peek.Child = new Border { Background = _card, CornerRadius = new System.Windows.CornerRadius(12), Padding = new System.Windows.Thickness(8), Child = panel };
        _peek.PopupAnimation = PopupAnimation.Fade;
        var zoom = new ScaleTransform(0.92, 0.92);
        var smooth = new System.Windows.Media.Animation.DoubleAnimation(1, TimeSpan.FromMilliseconds(220)) { EasingFunction = new System.Windows.Media.Animation.CubicEase() };
        var card = (Border)_peek.Child;
        card.RenderTransform = zoom;
        card.RenderTransformOrigin = new System.Windows.Point(0.5, 0.5);
        zoom.BeginAnimation(ScaleTransform.ScaleXProperty, smooth);
        zoom.BeginAnimation(ScaleTransform.ScaleYProperty, smooth);
        _peek.PlacementTarget = over.Frame;
        _peek.Placement = L.Side switch
        {
            Side.Left => PlacementMode.Right,
            Side.Right => PlacementMode.Left,
            Side.Top => PlacementMode.Bottom,
            _ => PlacementMode.Top,
        };
        _peek.IsOpen = true;

        // Fetch high-res snapshot off the UI thread so WGC never blocks animations
        int initialWidth = (int)(_s.PreviewWidth * Dpi);
        _ = RefreshPreviewAsync(h, initialWidth, over, picture);

        if (!_s.Live) return;
        var live = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        bool busy = false;
        live.Tick += async (_, _) =>
        {
            if (!_peek.IsOpen || _hovered != over) { live.Stop(); return; }
            if (busy || (DateTime.Now - _movedAt).TotalMilliseconds < 300) return;
            busy = true;
            try { await RefreshPreviewAsync(h, (int)(_s.PreviewWidth * Dpi), over, picture); }
            finally { busy = false; }
        };
        live.Start();
    }

    async Task RefreshPreviewAsync(IntPtr h, int width, Item over, Image picture)
    {
        try
        {
            var frame = await Task.Run(() => Native.Snapshot(h, width));
            if (frame != null && _peek.IsOpen && _hovered == over)
                picture.Source = frame;
        }
        catch (Exception ex) { AppLog.Error("RefreshPreview", ex); }
    }

    void SetIcons(bool hide)
    {
        if (hide == _iconsHidden) return;
        // the icon list lives under Progman, or under one of the WorkerW windows
        var view = FindChild(FindChild(IntPtr.Zero, IntPtr.Zero, "Progman", null), IntPtr.Zero, "SHELLDLL_DefView", null);
        for (var w = FindChild(IntPtr.Zero, IntPtr.Zero, "WorkerW", null); view == IntPtr.Zero && w != IntPtr.Zero; w = FindChild(IntPtr.Zero, w, "WorkerW", null))
            view = FindChild(w, IntPtr.Zero, "SHELLDLL_DefView", null);
        if (view == IntPtr.Zero) return;
        Native.ShowWindow(FindChild(view, IntPtr.Zero, "SysListView32", null), hide ? 0 : 5);
        _iconsHidden = hide;
    }

    // drag a card out onto the window in front: they become a group
    void DropOnStage(Item it)
    {
        var fg = Native.GetForegroundWindow();
        if (fg == it.Hwnd || _items.All(i => i.Hwnd != fg)) return;
        Join(fg, it.Hwnd);
        SaveStages();
        Click(it);
    }

    void RememberGroups() => _s.GroupApps = _stages
        .Select(g => g.Select(ExeOf).Where(e => e != "").ToList())
        .Where(g => g.Count > 1).ToList();

    // after a reboot window handles change, so groups are found again by program
    void RestoreGroups()
    {
        _restored = true;
        var free = All().Where(h => StageOf(h) == null).ToList();
        foreach (var apps in _s.GroupApps)
        {
            var found = new List<IntPtr>();
            foreach (var exe in apps)
            {
                var h = free.FirstOrDefault(x => ExeOf(x) == exe);
                if (h == IntPtr.Zero) continue;
                free.Remove(h);
                found.Add(h);
            }
            foreach (var h in found.Skip(1)) Join(h, found[0]);
        }
        Arrange();
    }

    void WallpaperColor()
    {
        try
        {
            var path = Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Control Panel\Desktop", "WallPaper", "") as string;
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return;
            using var source = new System.Drawing.Bitmap(path);
            using var one = new System.Drawing.Bitmap(source, 1, 1);
            var c = one.GetPixel(0, 0);
            _s.AccentColor = $"#{c.R:X2}{c.G:X2}{c.B:X2}";
            _s.Save();
            LoadTheme();
            Arrange();
        }
        catch (Exception ex) { AppLog.Error("WallpaperColor", ex); }
    }

    void Export()
    {
        var d = new Microsoft.Win32.SaveFileDialog { FileName = "stagesidebar-settings.json", Filter = "JSON|*.json" };
        if (d.ShowDialog() == true) File.WriteAllText(d.FileName, JsonSerializer.Serialize(_s));
    }

    void Import()
    {
        var d = new Microsoft.Win32.OpenFileDialog { Filter = "JSON|*.json" };
        if (d.ShowDialog() != true) return;
        try
        {
            var other = JsonSerializer.Deserialize<Settings>(File.ReadAllText(d.FileName));
            if (other == null) return;
            foreach (var prop in typeof(Settings).GetProperties().Where(x => x.CanWrite))
                prop.SetValue(_s, prop.GetValue(other));
            _s.Save();
            LoadTheme();
            Refresh();
        }
        catch (Exception ex)
        {
            AppLog.Error("ImportSettings", ex);
            System.Windows.MessageBox.Show("الملف ده مش إعدادات صالحة.");
        }
    }
}
