using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace StageSidebar;

public partial class MainWindow : Window
{
    const double Pad = 3, LabelH = 22, Gap = 12, GearSize = 26;

    sealed class Item
    {
        public IntPtr Hwnd;
        public string App = "";
        public Spring In = new() { X = 1, T = 1 }, Hover, Press, Pos, Born;
        public CardVisual Card = new();
        public Spring Dx, Dy;
        public Border Audio = new() { Width = 20, Height = 20, CornerRadius = new CornerRadius(10), IsHitTestVisible = false, Background = new SolidColorBrush(Color.FromArgb(200, 15, 23, 32)) };
        public Rect Home;
        public Brush Empty = Brushes.Gray;
        public Brush? Tint;
        public int Layers;
        public System.Windows.Media.Imaging.BitmapSource? Bmp;
        public bool Busy, Tried;
        public ImageBrush Picture = new();
        public Border Badge = new() { IsHitTestVisible = false, RenderTransformOrigin = new Point(0.5, 0.5) };
        public TextBlock Close = new() { Text = "✕", Margin = new Thickness(0, 0, 7, 0), VerticalAlignment = VerticalAlignment.Center, Visibility = Visibility.Collapsed };
        public Border Frame = new() { CornerRadius = new CornerRadius(9) };
        public Border Label = new() { CornerRadius = new CornerRadius(8), Height = LabelH };
        public TextBlock Title = new()
        {
            Foreground = Brushes.White, FontSize = 11, Margin = new Thickness(6, 0, 6, 0),
            TextTrimming = TextTrimming.CharacterEllipsis,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
        };
    }

    static readonly Settings _s = Settings.Load();
    readonly List<Item> _items = new();
    readonly Border _gear = new()
    {
        Width = GearSize, Height = GearSize, CornerRadius = new CornerRadius(13), Cursor = Cursors.Hand,
        Child = new TextBlock { Text = "⚙", Foreground = Brushes.White, FontSize = 14,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
    };
    readonly DispatcherTimer _refresh = new() { Interval = TimeSpan.FromSeconds(3) }; // safety net only
    readonly DispatcherTimer _soon = new() { Interval = TimeSpan.FromMilliseconds(50) };
    bool _animating;
    readonly DispatcherTimer _stageSoon = new() { Interval = TimeSpan.FromMilliseconds(250) };
    HashSet<IntPtr> _onStage = new();
    readonly List<IntPtr> _hooks = new();
    readonly System.Windows.Forms.NotifyIcon _tray = new()
    {
        Icon = System.Drawing.SystemIcons.Application, Text = "Stage Sidebar",
    };
    Native.WinEventProc? _onEvent;
    List<Item> _ordered = new();
    Brush _back = Brushes.Black, _card = Brushes.Gray, _text = Brushes.White, _accent = Brushes.CornflowerBlue;
    Point _base;
    Brush _hover = Brushes.Gray, _edge = Brushes.Gray;
    readonly Dictionary<string, IntPtr> _lastUsed = new();
    static readonly Dictionary<IntPtr, string> _keys = new();
    readonly DispatcherTimer _mouse = new() { Interval = TimeSpan.FromMilliseconds(80) };
    IntPtr _self;
    static SettingsWindow? _settingsWindow;
    static SearchWindow? _searchWindow;
    bool _shown = true, _menuOpen;
    static bool _pinned;
    DateTime _lastInside = DateTime.Now;
    Rect _rest = Rect.Empty;   // where the cards sit when fully shown (never moves with the animation)
    static readonly List<HashSet<IntPtr>> _stages = new();
    Item? _drag;
    readonly DispatcherTimer _shots = new() { Interval = TimeSpan.FromSeconds(1.5) };
    Point _dragStart;
    (bool? Light, string Card, string Text, string Accent) _themeKey;

    public MainWindow() : this(null) { }

    MainWindow(string? screen)
    {
        _screen = screen;
        InitializeComponent();
        Bars.Add(this);
        _tray.Visible = IsMain;
        _gear.MouseLeftButtonUp += (_, _) => GearClick();
        _gear.ContextMenu = Menu(null);
        LoadTheme();
        Wgc.Enabled = _s.UseWgc;
        _soon.Tick += (_, _) => { _soon.Stop(); Refresh(); };
        _stageSoon.Tick += (_, _) =>
        {
            _stageSoon.Stop();
            // apps opened from the taskbar or Alt+Tab go to the stage too
            var fg = Native.GetForegroundWindow();
            if (!_s.StageMode) { _onStage.Clear(); return; }
            if (!_onStage.Contains(fg) && _items.Any(i => i.Hwnd == fg)
                && ScreenOf(fg) == Display.DeviceName)
                ShowOnStage(fg);
        };
        _tray.DoubleClick += (_, _) => OpenSettings();
        _tray.ContextMenuStrip = new System.Windows.Forms.ContextMenuStrip();
        _tray.ContextMenuStrip.Items.Add("الإعدادات", null, (_, _) => OpenSettings());
        _tray.ContextMenuStrip.Items.Add("خروج", null, (_, _) => Application.Current.Shutdown());

        SetupExtras();
        SetupMore();

        SourceInitialized += (_, _) =>
        {
            _self = new WindowInteropHelper(this).Handle;
            // No focus stealing, not in Alt+Tab
            int ex = Native.GetWindowLong(_self, Native.GWL_EXSTYLE);
            Native.SetWindowLong(_self, Native.GWL_EXSTYLE, ex | Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE);
            HwndSource.FromHwnd(_self)!.AddHook(Hook);
            if (!IsMain) return;

            bool ok = Native.RegisterHotKey(_self, 1, 0x0001 | 0x0002, 0x53); // Ctrl+Alt+S
            ok &= Native.RegisterHotKey(_self, 20, 0x0001 | 0x0002, 0x20); // Ctrl+Alt+Space
            for (int n = 1; n <= 9; n++) ok &= Native.RegisterHotKey(_self, n + 1, 0x0001 | 0x0002, (uint)(0x30 + n));
            if (!ok) _tray.ShowBalloonTip(5000, "Stage Sidebar", "بعض الاختصارات محجوزة لبرنامج تاني.", System.Windows.Forms.ToolTipIcon.Warning);

            _onEvent = (_, ev, _, obj, child, _, _) =>
            {
                if (obj != 0 || child != 0) return;
                foreach (var bar in Bars)
                {
                    if (ev == 3) { bar.ClearStage(); bar.Colorize(); bar._stageSoon.Stop(); bar._stageSoon.Start(); }
                    bar._soon.Start();
                }
            };
            foreach (var (min, max) in new (uint, uint)[] { (3, 3), (0x0B, 0x0B), (0x16, 0x17), (0x8000, 0x8003), (0x800C, 0x800C), (0x8017, 0x8018) })
                _hooks.Add(Native.SetWinEventHook(min, max, IntPtr.Zero, _onEvent, 0, 0, 2)); // skip our own windows
        };

        Loaded += (_, _) =>
        {
            Refresh();
            _refresh.Tick += (_, _) => { LoadTheme(); SyncBars(); Refresh(); };
            _mouse.Tick += (_, _) => TrackMouse();
            _refresh.Start();
            _mouse.Start();
            _shots.Tick += (_, _) =>
            {
                _shots.Interval = TimeSpan.FromSeconds(_s.RefreshSec);
                if (!CanCapture || (!IsMain && _s.MirrorScreens)) return;
                var fg = Native.GetForegroundWindow(); // only the window in use changes much
                foreach (var it in _ordered)
                    if (it.Hwnd == fg || it.Bmp == null) _ = CaptureAsync(it);
            };
            _shots.Start();
            SyncBars();
            var sweep = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
            sweep.Tick += (_, _) => _ = CaptureNextAsync();
            sweep.Start();
            var audio = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
            audio.Tick += (_, _) => SoundBadges();
            audio.Start();
            Closed += (_, _) => { sweep.Stop(); audio.Stop(); CompositionTarget.Rendering -= Step; };
            if (IsMain) foreach (var g in _s.Stages) _stages.Add(g.Select(v => (IntPtr)v).ToHashSet());
        };

        Closed += (_, _) =>
        {
            _refresh.Stop();
            _mouse.Stop();
            _shots.Stop();
            _soon.Stop();
            _stageSoon.Stop();
            _tray.Dispose();
            Bars.Remove(this);
            if (!IsMain) return;

            foreach (var h in _peeking.Keys.ToList()) { PutAway(h); Reveal(h); }
            for (int id = 1; id <= 10; id++) Native.UnregisterHotKey(_self, id);
            Native.UnregisterHotKey(_self, 20);
            foreach (var hook in _hooks) Native.UnhookWinEvent(hook);
            _hooks.Clear();
            Wgc.Dispose();
            _s.Save();
            Application.Current.Shutdown();
        };
    }

    IntPtr Hook(IntPtr h, int msg, IntPtr w, IntPtr l, ref bool handled)
    {
        if (msg == 0x0312 && w.ToInt32() == 20) { OpenSearch(); handled = true; }
        else if (msg == 0x0312 && w.ToInt32() > 1)
        {
            int n = w.ToInt32() - 2;
            var under = System.Windows.Forms.Screen.FromPoint(System.Windows.Forms.Cursor.Position).DeviceName;
            var bar = Bars.FirstOrDefault(b => b.Display.DeviceName == under) ?? this;
            if (n < bar._ordered.Count) bar.Activate(bar._ordered[n].Hwnd);
            handled = true;
        }
        else if (msg == 0x0312) // pin / unpin
        {
            _pinned = !_pinned;
            _shown = _pinned || !L.AutoHide;
            Animate();
            handled = true;
        }
        return IntPtr.Zero;
    }

    void Refresh()
    {
        var now = Native.GetAppWindows(_self).Where(h =>
        {
            if (!_keys.TryGetValue(h, out var key)) _keys[h] = key = Native.AppKey(h);
            return !key.Equals("Raycast", StringComparison.OrdinalIgnoreCase) && !_s.Excluded.Contains(key) && Mine(h);
        }).ToList();

        foreach (var gone in _keys.Keys.Where(k => !IsWindow(k)).ToList()) _keys.Remove(gone);

        // Stable order: keep existing cards where they are, append new ones
        foreach (var it in _items.Where(i => !now.Contains(i.Hwnd)).ToList())
        {
            Root.Children.Remove(it.Card);
            Root.Children.Remove(it.Audio);
            Root.Children.Remove(it.Badge);
            Root.Children.Remove(it.Frame);
            Root.Children.Remove(it.Label);
            _items.Remove(it);
        }
        foreach (var h in now.Where(h => _items.All(i => i.Hwnd != h)).ToList())
            _items.Add(Create(h));

        ApplyRules();
        PruneGroups();
        Arrange();
    }

    Item Create(IntPtr h)
    {
        var it = new Item { Hwnd = h, App = Native.AppKey(h) };
        var icon = new Image { Width = 14, Height = 14, Margin = new Thickness(6, 0, 0, 0) };
        var hicon = Native.GetIcon(h);
        if (hicon != IntPtr.Zero)
            icon.Source = System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(
                hicon, Int32Rect.Empty, System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions());
        it.Close.MouseLeftButtonUp += (_, e) => { e.Handled = true; CloseApp(h); };

        var dock = new DockPanel();
        DockPanel.SetDock(icon, Dock.Left);
        DockPanel.SetDock(it.Close, Dock.Right);
        dock.Children.Add(icon);
        dock.Children.Add(it.Close);
        dock.Children.Add(it.Title);
        it.Label.Child = dock;

        foreach (var part in new[] { it.Frame, it.Label })
        {
            part.Cursor = Cursors.Hand;
            part.MouseEnter += (_, _) => { Colorize(); Animate(); };
            part.MouseLeave += (_, _) => { Colorize(); Animate(); };
            part.MouseLeftButtonDown += (_, e) =>
            {
                if (e.OriginalSource == it.Close) return;
                _drag = it;
                _dragStart = e.GetPosition(Root);
                part.CaptureMouse();
            };
            part.MouseMove += (_, e) => Drag(it, e);
            part.LostMouseCapture += (_, _) => { if (_drag == it) _drag = null; _target = null; Animate(); };
            part.MouseLeftButtonUp += (_, e) =>
            {
                if (_drag != it) return;
                _drag = null;
                _target = null;
                part.ReleaseMouseCapture();
                Animate();
                var at = e.GetPosition(Root);
                if ((at - _dragStart).Length < 8) { Click(it); return; }
                var other = _ordered.FirstOrDefault(o => o != it && o.Home.Contains(at));
                if (other == null)
                {
                    if (at.X < 0 || at.Y < 0 || at.X > ActualWidth || at.Y > ActualHeight) DropOnStage(it);
                    return;
                }
                if (Native.CtrlDown()) Move(it, other);
                else { Join(it.Hwnd, other.Hwnd); Click(other); } // split right away
                SaveStages();
            };
            // hold a dragged file over a card to bring its window up
            var wait = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
            wait.Tick += (_, _) => { wait.Stop(); Native.SwitchToThisWindow(h, true); };
            part.AllowDrop = true;
            part.DragEnter += (_, _) => wait.Start();
            part.DragLeave += (_, _) => wait.Stop();
            part.Drop += (_, _) => wait.Stop();
            part.MouseDown += (_, e) => { if (e.ChangedButton == MouseButton.Middle) CloseApp(h); };
            part.ContextMenu = Menu(it);
        }
        var art = SharpIcon(h) ?? StoreIcon(h) ?? icon.Source ?? LetterIcon(it.App);
        icon.Source = art;
        var badge = new Image { Source = art };
        RenderOptions.SetBitmapScalingMode(badge, BitmapScalingMode.HighQuality);
        it.Badge.Child = badge;
        it.Empty = Placeholder(art);
        var twin = Bars.SelectMany(b => b._items).FirstOrDefault(o => o.Hwnd == h && o.Bmp != null);
        if (twin != null) it.Picture.ImageSource = it.Bmp = twin.Bmp;
        else _ = CaptureAsync(it);
        return it;
    }

    // Colors only: instant feedback
    void Colorize()
    {
        var active = Native.GetForegroundWindow();
        foreach (var it in _items)
        {
            bool hover = it.Frame.IsMouseOver || it.Label.IsMouseOver;
            it.Frame.Background = Paint("#01000000");
            it.Title.FontSize = _s.FontSize;

            it.Label.Background = Paint("#01000000");
            it.Title.Foreground = it.Close.Foreground = it.Hwnd == active ? _accent : _text;
            it.Close.Visibility = hover ? Visibility.Visible : Visibility.Collapsed;
        }
        _gear.Background = _card;
        ((TextBlock)_gear.Child).Foreground = _text;
    }

    void LoadTheme()
    {
        using var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
            @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
        bool light = k?.GetValue("AppsUseLightTheme") is 1;
        var key = ((bool?)light, _s.CardColor, _s.TextColor, _s.AccentColor);
        if (_themeKey == key) return;
        _themeKey = key;

        Brush Grad(string a, string b) => new LinearGradientBrush(
            (Color)ColorConverter.ConvertFromString(a), (Color)ColorConverter.ConvertFromString(b), 90);
        _card = light ? Grad("#FFFFFF", "#E9E9EF") : Grad("#2E2E38", "#1B1B22");
        _hover = light ? Grad("#FFFFFF", "#DCE6FA") : Grad("#444456", "#272733");
        _edge = Paint(light ? "#FFC9C9D2" : "#FF4A4A58");
        _text = Paint(light ? "#FF1A1A1A" : "#FFFFFFFF");
        _accent = SystemParameters.WindowGlassBrush;
        Brush Own(string hex, Brush auto) { try { return hex == "" ? auto : Paint(hex); } catch { return auto; } }
        _card = Own(_s.CardColor, _card);
        _text = Own(_s.TextColor, _text);
        _accent = Own(_s.AccentColor, _accent);
    }

    // Click on the active app of a group moves to its next window
    void Click(Item it)
    {
        var group = _items.Where(i => i.App == it.App).ToList();
        if (_s.GroupByApp && group.Count > 1 && Native.GetForegroundWindow() == it.Hwnd)
            it = group[(group.IndexOf(it) + 1) % group.Count];
        _lastUsed[it.App] = it.Hwnd;
        var stage = StageOf(it.Hwnd);
        if (stage == null || _s.StageMode) Activate(it.Hwnd);
        else
        {
            var linked = stage.Where(h => _items.Any(i => i.Hwnd == h)).ToList();
            if (linked.Count > 1) OpenGroup(linked, it.Hwnd);
            else Activate(it.Hwnd);
        }
        Arrange();
    }

    static async Task CaptureAsync(Item it)
    {
        if (it.Busy) return;
        it.Busy = true;
        try { SetShot(it, await Task.Run(() => Native.Snapshot(it.Hwnd, 560))); }
        catch (Exception ex) { AppLog.Error("Capture", ex); }
        finally { it.Busy = false; }
    }

    static void SetShot(Item it, System.Windows.Media.Imaging.BitmapSource? bmp)
    {
        if (bmp == null) return; // minimized: keep the last one
        it.Picture.ImageSource = it.Bmp = bmp;
        foreach (var other in Bars.SelectMany(b => b._items))
            if (other != it && other.Hwnd == it.Hwnd) other.Picture.ImageSource = other.Bmp = bmp;
    }

    void SaveStages()
    {
        _s.Stages = _stages.Select(g => g.Select(h => (long)h).ToList()).ToList();
        RememberGroups();
        _s.Save();
        Arrange();
    }

    HashSet<IntPtr>? StageOf(IntPtr h) => _stages.FirstOrDefault(g => g.Contains(h));

    void Join(IntPtr a, IntPtr b)
    {
        var from = StageOf(a);
        var to = StageOf(b);
        if (to == null) _stages.Add(to = new() { b });
        if (from == to) return;
        if (from != null) { to.UnionWith(from); _stages.Remove(from); }
        to.Add(a);
    }

    void Move(Item a, Item b)
    {
        _s.Recent = false; // a manual order wins over "recently used"
        int to = _items.IndexOf(b);
        _items.Remove(a);
        _items.Insert(to, a);
    }

    List<Item> _extra = new();

    void GearClick()
    {
        if (_extra.Count == 0) { OpenSettings(); return; }
        var menu = new ContextMenu { FlowDirection = FlowDirection.RightToLeft, PlacementTarget = _gear };
        foreach (var it in _extra)
        {
            var m = new MenuItem { Header = Native.GetTitle(it.Hwnd) };
            m.Click += (_, _) => Activate(it.Hwnd);
            menu.Items.Add(m);
        }
        var settings = new MenuItem { Header = "الإعدادات" };
        settings.Click += (_, _) => OpenSettings();
        menu.Items.Add(new Separator());
        menu.Items.Add(settings);
        menu.Opened += (_, _) => _menuOpen = true;
        menu.Closed += (_, _) => _menuOpen = false;
        menu.IsOpen = true;
    }

    void OpenSearch()
    {
        if (_searchWindow != null) { _searchWindow.Activate(); return; }
        _searchWindow = new SearchWindow(All(), Activate);
        _searchWindow.Closed += (_, _) => _searchWindow = null;
        _searchWindow.Show();
    }

    static void Toggle(List<string> list, string key)
    {
        if (!list.Remove(key)) list.Add(key);
    }

    ContextMenu Menu(Item? it)
    {
        var menu = new ContextMenu { FlowDirection = FlowDirection.RightToLeft };
        void Add(string text, Action run)
        {
            var m = new MenuItem { Header = text };
            m.Click += (_, _) => run();
            menu.Items.Add(m);
        }
        if (it != null)
        {
            Add("تصغير النافذة", () => Native.ShowWindow(it.Hwnd, Native.SW_MINIMIZE));
            Add("إغلاق النافذة", () => CloseApp(it.Hwnd));
            Add("ثبّت / فك تثبيت التطبيق في الأول", () => { Toggle(_s.Pinned, it.App); _s.Save(); Arrange(); });
            Add("اخفي التطبيق ده من الشريط", () => { Toggle(_s.Excluded, it.App); _s.Save(); Refresh(); });
            Add("فك المجموعة", () => { var g = StageOf(it.Hwnd); if (g != null) _stages.Remove(g); SaveStages(); });
            var join = new MenuItem { Header = "اجمع مع" };
            menu.Items.Add(join);
            menu.Opened += (_, _) =>
            {
                join.Items.Clear();
                foreach (var o in _items.Where(o => o != it))
                {
                    var m = new MenuItem { Header = Native.GetTitle(o.Hwnd) };
                    m.Click += (_, _) => { Join(it.Hwnd, o.Hwnd); SaveStages(); Click(o); };
                    join.Items.Add(m);
                }
            };
            PlusMenu(menu, it);
            menu.Items.Add(new Separator());
        }
        Add("الإعدادات", OpenSettings);
        Add("خروج", () => Application.Current.Shutdown());
        menu.Opened += (_, _) =>
        {
            _menuOpen = true;
            Native.SetForegroundWindow(_self);
            if (PresentationSource.FromVisual(menu) is HwndSource src) Native.Raise(src.Handle, true);
        };
        menu.Closed += (_, _) => _menuOpen = false;
        return menu;
    }

    void OpenSettings()
    {
        if (!IsMain) { Bars.First(b => b.IsMain).OpenSettings(); return; }
        if (_settingsWindow != null) { _settingsWindow.Activate(); return; }
        _settingsWindow = new SettingsWindow(_s, () =>
        {
            Wgc.Enabled = _s.UseWgc;
            SyncBars();
            foreach (var bar in Bars)
            {
                bar._shown = true;
                bar._lastInside = DateTime.Now;
                bar.LoadTheme();
                bar.Refresh();
                bar.Animate();
            }
        },
        ("لون التمييز من خلفية سطح المكتب", WallpaperColor),
        ("تصدير الإعدادات", Export),
        ("استيراد الإعدادات", Import),
        ("تصدير الثيم", ExportTheme),
        ("استيراد ثيم", ImportTheme));
        _settingsWindow.Closed += (_, _) => { _settingsWindow = null; _s.Save(); };
        _settingsWindow.Topmost = true;
        _settingsWindow.Show();
    }

    double Dpi => VisualTreeHelper.GetDpi(this).DpiScaleX;

    static Brush Paint(string hex) => (Brush)new BrushConverter().ConvertFromString(hex)!;

    void Place(Border b, Rect r)
    {
        Canvas.SetLeft(b, r.X);
        Canvas.SetTop(b, r.Y);
        b.Width = r.Width;
        b.Height = r.Height;
        if (!Root.Children.Contains(b)) Root.Children.Add(b);
    }

    // ------------------------------------------------------------ auto hide

    void TrackMouse()
    {
        Native.GetCursorPos(out var now);
        if (!now.Equals(_lastMouse)) { _lastMouse = now; _movedAt = DateTime.Now; }
        if (_paused || Presenting()) { Visibility = Visibility.Hidden; return; }
        Visibility = Visibility.Visible;
        bool show = true;
        double near = 0;
        if (L.AutoHide && !_pinned && !_menuOpen && _settingsWindow == null)
        {
            Native.GetCursorPos(out var p);
            double dpi = VisualTreeHelper.GetDpi(this).DpiScaleX;
            double mx = p.X / dpi, my = p.Y / dpi;
            var screen = Whole;
            bool here = screen.Contains(mx, my);

            bool atEdge = L.Side switch
            {
                Side.Left => here && mx <= screen.Left + 2,
                Side.Right => here && mx >= screen.Right - 3,
                Side.Top => here && my <= screen.Top + 2,
                _ => here && my >= screen.Bottom - 3,
            };

            var area = _rest;
            if (!area.IsEmpty)
            {
                area.Offset(_base.X, _base.Y);
                area.Inflate(L.Margin + Gap, L.Margin + Gap);
            }

            // Don't pop up over full-screen games or videos
            if ((_shown && area.Contains(mx, my)) || (atEdge && !Native.IsFullScreen(Display.DeviceName)))
                _lastInside = DateTime.Now;

            // Smart hide: visible only while NO window (focused or not) sits where the cards rest
            if (L.SmartHide && !_rest.IsEmpty)
            {
                var spot = _rest;
                spot.Offset(_base.X, _base.Y);
                if (!_items.Any(w => !_peeking.ContainsKey(w.Hwnd) && Native.Covers(w.Hwnd, spot.Left * dpi, spot.Top * dpi, spot.Right * dpi, spot.Bottom * dpi)))
                    _lastInside = DateTime.Now;
            }

            show = (DateTime.Now - _lastInside).TotalMilliseconds < L.HideDelayMs;

            double gap = !here ? 999 : L.Side switch { Side.Left => mx - screen.Left, Side.Right => screen.Right - mx, Side.Top => my - screen.Top, _ => screen.Bottom - my };
            if (L.ProximityReveal && !show && !Native.IsFullScreen(Display.DeviceName))
            {
                double k = Math.Clamp(1 - gap / L.Reach, 0, 1);
                near = k * k * (3 - 2 * k) * L.Depth; // eases in and out
                _along = L.Side is Side.Left or Side.Right ? my - _base.Y : mx - _base.X;
            }
            _mouse.Interval = TimeSpan.FromMilliseconds(L.ProximityReveal && !show ? 25 : 80);
        }

        bool changed = show != _shown || near != _near || near > 0;
        _near = near;
        _shown = show;
        if (changed) Animate();
    }

    // ------------------------------------------------------------ actions

    /// <summary>Brings the window forward without moving or resizing it.</summary>
    void Activate(IntPtr target)
    {
        if (_s.StageMode) { HomeOf(target).ShowOnStage(target); return; }
        if (Native.IsIconic(target)) Native.ShowWindow(target, Native.SW_RESTORE);
        Native.SetForegroundWindow(target);
        Colorize();

        if (_s.MinimizeOthers)
        {
            var screen = ScreenOf(target);
            foreach (var it in _items)
                if (it.Hwnd != target && StageOf(target)?.Contains(it.Hwnd) != true && !Native.IsIconic(it.Hwnd)
                    && (!_s.AllScreens || ScreenOf(it.Hwnd) == screen))
                    Native.ShowWindow(it.Hwnd, Native.SW_MINIMIZE);
        }
    }

    // The chosen window (or its group) takes the centre of the screen, the others step aside
    void ShowOnStage(IntPtr target)
    {
        if (!_onStage.Contains(target)) Fly(_items.FirstOrDefault(i => i.Hwnd == target));
        _onStage = StageOf(target)?.ToHashSet() ?? new() { target };
        var members = StageOf(target)?.Where(h => _items.Any(i => i.Hwnd == h)).ToList() ?? new() { target };
        double d = VisualTreeHelper.GetDpi(this).DpiScaleX;
        var wa = Work;

        foreach (var it in _items)
            if (!members.Contains(it.Hwnd) && !Native.IsIconic(it.Hwnd)
                && ScreenOf(it.Hwnd) == Display.DeviceName)
            {
                // Avoid blocking the UI thread with WGC sleep loops; fall back to PrintWindow if no cached shot yet
                if (it.Bmp == null) SetShot(it, Native.Snapshot(it.Hwnd, 400, allowWgc: false));
                Native.ShowWindow(it.Hwnd, Native.SW_MINIMIZE);
            }

        double w = wa.Width * _s.StageWidth, height = wa.Height * _s.StageHeight;
        if (L.Side is Side.Left or Side.Right)
            w = Math.Min(w, wa.Width - 2 * (L.CardWidth + L.Margin + 30)); // fixed room for the dock
        if (members.Count > 1) // a group shares the whole screen
        {
            OpenGroup(members, target);
            Colorize();
            return;
        }
        Native.PlaceAt(members, (int)((wa.X + (wa.Width - w) / 2) * d), (int)((wa.Y + (wa.Height - height) / 2) * d),
            (int)(w * d), (int)(height * d));
        Native.SetForegroundWindow(target);
        Colorize();
    }

    static void CloseApp(IntPtr h) => Native.PostMessage(h, 0x0010, IntPtr.Zero, IntPtr.Zero); // WM_CLOSE
}
