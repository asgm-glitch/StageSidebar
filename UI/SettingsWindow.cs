using System.Windows;
using System.Windows.Controls;

namespace StageSidebar;

public class SettingsWindow : Window
{
    readonly TabControl _tabs = new() { Margin = new Thickness(10), TabStripPlacement = Dock.Left, Padding = new Thickness(0) };
    StackPanel _page = new();
    StackPanel _p = new();

    public SettingsWindow(Settings s, Action changed, params (string Text, Action Run)[] tools)
    {
        Title = "إعدادات Stage Sidebar";
        Width = 660;
        Height = Math.Min(640, SystemParameters.WorkArea.Height);
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        FlowDirection = FlowDirection.RightToLeft;
        Topmost = true;
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = System.Windows.Media.Brushes.Transparent;
        SetResourceReference(ForegroundProperty, "Fore");
        _tabs.Background = System.Windows.Media.Brushes.Transparent;
        _tabs.BorderThickness = new Thickness(0);
                var x = new Button { Content = "✕", Width = 36, Height = 28, BorderThickness = new Thickness(0), Background = System.Windows.Media.Brushes.Transparent };
        x.Click += (_, _) => Close();
        var header = new DockPanel { Margin = new Thickness(10, 8, 10, 0), Background = System.Windows.Media.Brushes.Transparent };
        DockPanel.SetDock(x, Dock.Right);
        header.Children.Add(x);
        header.Children.Add(new TextBlock { Text = Title, FontSize = 15, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center });
        header.MouseLeftButtonDown += (_, e) => { if (e.ButtonState == System.Windows.Input.MouseButtonState.Pressed) DragMove(); };
        var root = new DockPanel();
        DockPanel.SetDock(header, Dock.Top);
        root.Children.Add(header);
        root.Children.Add(_tabs);
        var shell = new Border { Child = root, CornerRadius = new CornerRadius(20), Padding = new Thickness(4), BorderThickness = new Thickness(1), BorderBrush = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(63, 63, 70)) };
        shell.SetResourceReference(Border.BackgroundProperty, "Back");
        Content = shell;
        KeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Escape) Close(); };
        Tab("الشاشات");
        Group("الشاشات");
        Action sync = () => { };
        Check("شريط لكل شاشة", s.AllScreens, v => { s.AllScreens = v; sync(); changed(); });
        Combo("كل شريط يعرض إيه؟", new[] { "نوافذ شاشته بس", "نوافذ الشاشتين (كله)" }, s.MirrorScreens ? 1 : 0,
            i => { s.MirrorScreens = i == 1; changed(); });
        var choice = (UIElement)_p.Children[^1];
        sync = () => { choice.IsEnabled = s.AllScreens; choice.Opacity = s.AllScreens ? 1 : 0.4; };
        sync();
        var holder = new StackPanel();
        var screens = System.Windows.Forms.Screen.AllScreens;
        Combo("بتظبط أنهي شاشة؟", screens.Select((x, i) => $"شاشة {i + 1}{(x.Primary ? " (الأساسية)" : "")}").ToArray(),
            Array.FindIndex(screens, x => x.Primary), i => ShowScreen(screens[i].DeviceName));
        _page.Children.Add(holder);
        void ShowScreen(string name)
        {
            var (page, inner) = (_page, _p);
            _page = holder;
            holder.Children.Clear();
            ScreenControls(s.LookFor(name), changed);
            (_page, _p) = (page, inner);
        }
        ShowScreen(System.Windows.Forms.Screen.PrimaryScreen!.DeviceName);

        Tab("السلوك");
        Group("النوافذ والمجموعات");
        Check("تجميع نوافذ نفس التطبيق", s.GroupByApp, v => { s.GroupByApp = v; changed(); });
        Check("تصغير باقي النوافذ عند الاختيار", s.MinimizeOthers, v => { s.MinimizeOthers = v; changed(); });
        Check("اخفي النافذة النشطة من الشريط", s.HideActive, v => { s.HideActive = v; changed(); });
        Group("وضع Stage");
        Check("وضع الـ Stage: المختار في نص الشاشة", s.StageMode, v => { s.StageMode = v; changed(); });
        Slide("عرض النافذة اللي في النص (وضع Stage)", 0.4, 0.9, s.StageWidth, v => { s.StageWidth = v; changed(); });
        Slide("ارتفاع النافذة اللي في النص (وضع Stage)", 0.5, 1, s.StageHeight, v => { s.StageHeight = v; changed(); });
        Check("رتّب حسب آخر استخدام", s.Recent, v => { s.Recent = v; changed(); });
        Group("التنقل والمعاينة");
        Check("التنقل بعجلة الماوس", s.Wheel, v => { s.Wheel = v; changed(); });
        Check("معاينة كبيرة عند الوقوف على الكارت", s.Preview, v => { s.Preview = v; changed(); });
        Check("اخفي أيقونات سطح المكتب في وضع الـ Stage", s.HideIcons, v => { s.HideIcons = v; changed(); });
        Slide("حجم نافذة المعاينة", 200, 900, s.PreviewWidth, v => { s.PreviewWidth = v; changed(); });
        Check("تلوين المجموعات تلقائي", s.AutoColor, v => { s.AutoColor = v; changed(); });
        Check("صوّر النوافذ المتصغّرة كمان", s.PeekMinimized, v => { s.PeekMinimized = v; changed(); });
        Check("Windows Graphics Capture (ويندوز 11)", s.UseWgc, v => { s.UseWgc = v; changed(); });
        Check("معاينة حية", s.Live, v => { s.Live = v; changed(); });
        Check("النافذة تطير للنص (وضع Stage)", s.Fly, v => { s.Fly = v; changed(); });
        Tab("المظهر");
        Group("الحركة والصور");
        Slide("مدة حركة الشريط (ملي ثانية)", 50, 800, s.AnimMs, v => { s.AnimMs = v; changed(); });
        Slide("تحديث صور الكروت كل (ثانية)", 0.5, 10, s.RefreshSec, v => { s.RefreshSec = v; changed(); });
        Group("العناصر");
        Slide("حجم الخط", 9, 16, s.FontSize, v => { s.FontSize = v; changed(); });
        Check("كروت متكدسة للمجموعات", s.Stacks, v => { s.Stacks = v; changed(); });
        Check("زرار الإعدادات", s.ShowGear, v => { s.ShowGear = v; changed(); });
        Tab("الألوان");
        Group("الألوان");
        Label("ثيمات جاهزة");
        foreach (var (name, card, text, accent) in new[]
        {
            ("أسود ورمادي", "#1C1C1E", "#EDEDEF", "#A1A1AA"),
            ("زمرد ليلي", "#17212B", "#F1F5F9", "#2DD4BF"),
            ("ذهبي", "#1F1B16", "#FDF6E3", "#FBBF24"),
            ("بنفسجي", "#1E1B2E", "#EDE9FE", "#A78BFA"),
            ("فاتح", "#FFFFFF", "#0F172A", "#0D9488"),
        })
        {
            var theme = new Button { Content = name, Margin = new Thickness(0, 0, 0, 6) };
            theme.Click += (_, _) => { s.CardColor = card; s.TextColor = text; s.AccentColor = accent; changed(); };
            _p.Children.Add(theme);
        }
        Pick("لون الكارت والعنوان", v => { s.CardColor = v; changed(); });
        Pick("لون الخط", v => { s.TextColor = v; changed(); });
        Pick("لون التمييز", v => { s.AccentColor = v; changed(); });
        Tab("عام");
        Group("النظام");
        Check("الضغط على سطح المكتب يبعد النوافذ (وضع Stage)", s.DesktopClears, v => { s.DesktopClears = v; changed(); });
        Check("اخفي الشريط في الألعاب وعروض التقديم", s.HideInGames, v => { s.HideInGames = v; changed(); });
        Check("عدد الكروت تلقائي (لحد 6)", s.AutoMax, v => { s.AutoMax = v; changed(); });
        Group("التطبيقات المخفية");
        var reset = new Button { Content = "إظهار كل التطبيقات المخفية", Margin = new Thickness(0, 8, 0, 0) };
        reset.Click += (_, _) => { s.Excluded.Clear(); changed(); };
        _p.Children.Add(reset);
        foreach (var app in s.Excluded.ToList())
        {
            var one = new Button { Content = "رجّع " + app, Margin = new Thickness(0, 4, 0, 0) };
            one.Click += (_, _) => { s.Excluded.Remove(app); _p.Children.Remove(one); changed(); };
            _p.Children.Add(one);
        }
        Group("أدوات");
        foreach (var (text, run) in tools.Concat(new (string, Action)[]
        {
            ("امسح القواعد التلقائية", () => s.Rules.Clear()),
            ("فك تثبيت كل التطبيقات", () => s.Pinned.Clear()),
            ("رجّع ألوان المجموعات للتلقائي", () => { foreach (var g in s.GroupStyles.Values) g.Color = null; }),
            ("رجّع كل الإعدادات للأصل", () =>
            {
                if (MessageBox.Show("متأكد؟ كل إعداداتك هترجع للأصل.", Title, MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
                var fresh = new Settings { ThemeApplied = true, Welcomed = true, ListDefaults = true, Recent = true, V24 = true };
                foreach (var prop in typeof(Settings).GetProperties().Where(x => x.CanWrite && x.Name is not ("Stages" or "Spaces" or "SpaceFiles" or "History")))
                    prop.SetValue(s, prop.GetValue(fresh));
                Close();
            }),
        }))
        {
            var button = new Button { Content = text, Margin = new Thickness(0, 8, 0, 0) };
            button.Click += (_, _) => { run(); s.Save(); changed(); };
            _p.Children.Add(button);
        }
        Check("التشغيل مع بداية ويندوز", Settings.RunAtStartup, v => Settings.RunAtStartup = v);
    }

    void ScreenControls(ScreenLook l, Action changed)
    {
        Group("المكان والمقاس");
        Combo("المكان", new[] { "شمال", "يمين", "فوق", "تحت" }, (int)l.Side, i => { l.Side = (Side)i; changed(); });
        Combo("المحاذاة", new[] { "البداية", "النص", "النهاية" }, (int)l.Align, i => { l.Align = (Align)i; changed(); });
        Slide("حجم الكروت", 60, 320, l.CardWidth, v => { l.CardWidth = v; changed(); });
        Slide("البعد عن الحافة", 0, 40, l.Margin, v => { l.Margin = v; changed(); });
        Slide("المسافة بين الكروت", 0, 40, l.Spacing, v => { l.Spacing = v; changed(); });
        Slide("أقصى عدد كروت (0 = الكل)", 0, 12, l.MaxCards, v => { l.MaxCards = Math.Round(v); changed(); });
        Group("الشكل");
        Slide("ميل الكروت", 0, 45, l.Tilt, v => { l.Tilt = v; changed(); });
        Slide("استدارة الحواف", 0, 40, l.Corner, v => { l.Corner = v; changed(); });
        Slide("وضوح الكروت", 0.2, 1, l.CardOpacity, v => { l.CardOpacity = v; changed(); });
        Slide("تكبير الكارت", 0, 8, l.HoverZoom, v => { l.HoverZoom = v; changed(); });
        Slide("حجم الأيقونة", 16, 56, l.IconSize, v => { l.IconSize = v; changed(); });
        Check("أيقونة التطبيق", l.ShowIcons, v => { l.ShowIcons = v; changed(); });
        Check("اسم النافذة", l.Titles, v => { l.Titles = v; changed(); });
        Group("الإخفاء والظهور");
        Check("إخفاء تلقائي", l.AutoHide, v => { l.AutoHide = v; changed(); });
        Check("استخبى بس لما نافذة تغطي المكان", l.SmartHide, v => { l.SmartHide = v; changed(); });
        Slide("التأخير قبل الإخفاء (ملي ثانية)", 100, 2000, l.HideDelayMs, v => { l.HideDelayMs = v; changed(); });
        Check("ظهور تدريجي مع قرب الماوس", l.ProximityReveal, v => { l.ProximityReveal = v; changed(); });
        Slide("يبدأ من مسافة", 60, 400, l.Reach, v => { l.Reach = v; changed(); });
        Slide("يطلع قد إيه قبل الحافة", 0.2, 0.9, l.Depth, v => { l.Depth = v; changed(); });
    }

    void Pick(string label, Action<string> set)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        var pick = new Button { Content = "اختار", Width = 80 };
        var auto = new Button { Content = "تلقائي", Width = 80, Margin = new Thickness(8, 0, 0, 0) };
        pick.Click += (_, _) =>
        {
            using var d = new System.Windows.Forms.ColorDialog { FullOpen = true };
            if (d.ShowDialog() != System.Windows.Forms.DialogResult.OK) return;
            set($"#{d.Color.R:X2}{d.Color.G:X2}{d.Color.B:X2}");
        };
        auto.Click += (_, _) => set("");
        Label(label);
        row.Children.Add(pick);
        row.Children.Add(auto);
        _p.Children.Add(row);
    }

    void Tab(string name)
    {
        _page = new StackPanel { Margin = new Thickness(10, 0, 6, 10) };
        _page.SetResourceReference(System.Windows.Documents.TextElement.ForegroundProperty, "Fore");
        _tabs.Items.Add(new TabItem { Header = name, MinWidth = 120, Content = new ScrollViewer { Content = _page, VerticalScrollBarVisibility = ScrollBarVisibility.Auto } });
        _p = _page;
    }

    // a grey card with a title; the controls added after it go inside
    void Group(string title)
    {
        _p = new StackPanel();
        _p.Children.Add(new TextBlock { Text = title, FontSize = 13, FontWeight = FontWeights.Bold, Opacity = 0.6 });
        var card = new Border { Child = _p, CornerRadius = new CornerRadius(12), Padding = new Thickness(14, 10, 14, 14), Margin = new Thickness(0, 0, 0, 10) };
        card.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(26, 26, 28));
        _page.Children.Add(card);
    }

    void Label(string text) => _p.Children.Add(new TextBlock { Text = text, Margin = new Thickness(0, 8, 0, 4) });

    void Combo(string label, string[] items, int index, Action<int> set)
    {
        Label(label);
        var row = new WrapPanel();
        var all = new List<Button>();
        void Mark(int chosen)
        {
            for (int i = 0; i < all.Count; i++) all[i].Opacity = i == chosen ? 1 : 0.45;
        }
        for (int i = 0; i < items.Length; i++)
        {
            int n = i;
            var b = new Button { Content = items[i], Margin = new Thickness(0, 0, 6, 0) };
            b.Click += (_, _) => { Mark(n); set(n); };
            all.Add(b);
            row.Children.Add(b);
        }
        Mark(index);
        _p.Children.Add(row);
    }

    void Slide(string label, double min, double max, double value, Action<double> set)
    {
        var title = new TextBlock { Margin = new Thickness(0, 10, 0, 4) };
        void Show(double v) => title.Text = label + ":  " + (max <= 1 ? $"{v * 100:0}%" : $"{v:0.#}");
        Show(value);
        _p.Children.Add(title);
        var sl = new Slider { Minimum = min, Maximum = max, Value = value };
        sl.ValueChanged += (_, e) => { Show(e.NewValue); set(e.NewValue); };
        _p.Children.Add(sl);
    }

    void Check(string label, bool value, Action<bool> set)
    {
        var c = new CheckBox { Content = label, IsChecked = value, Margin = new Thickness(0, 10, 0, 0) };
        c.Click += (_, _) => set(c.IsChecked == true);
        _p.Children.Add(c);
    }
}
