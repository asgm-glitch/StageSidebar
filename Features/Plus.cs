using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace StageSidebar;

public class GroupStyle
{
    public string Name { get; set; } = "";
    public string? Color { get; set; } // null: pick one, "": none
}

public partial class MainWindow
{
    [DllImport("user32.dll")] static extern void keybd_event(byte key, byte scan, uint flags, UIntPtr extra);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int max);
    [DllImport("shell32.dll")] static extern int SHQueryUserNotificationState(out int state);

    bool _snapping;
    readonly HashSet<IntPtr> _ruled = new();

    // ---- Windows' own snap, so the divider between the two apps is the real one
    async Task SnapPairAsync(IntPtr left, IntPtr right, IntPtr target)
    {
        if (_snapping) return;
        _snapping = true;
        try
        {
            if (Native.Visible(left, out var a) && Native.Visible(right, out var b)
                && Math.Abs(a.Right - b.Left) <= 4)
            {
                Native.Raise(left, false);
                Native.Raise(right, false);
            }
            else
            {
                // wait until the keyboard is free, or the shortcut gets mixed up
                for (int i = 0; i < 40 && (GetAsyncKeyState(0x11) < 0 || GetAsyncKeyState(0x12) < 0 || GetAsyncKeyState(0x10) < 0); i++)
                    await Task.Delay(50);
                await SnapOne(left, 0x25);
                await SnapOne(right, 0x27);
            }
            Native.SetForegroundWindow(target);
        }
        catch (Exception ex) { AppLog.Error("SnapPair", ex); }
        finally { _snapping = false; }
    }

    async Task SnapOne(IntPtr h, byte arrow)
    {
        var a = System.Windows.Forms.Screen.FromHandle(h).WorkingArea;
        // back to a normal (not snapped) window in the middle first
        Native.PlaceAt(new() { h }, a.X + a.Width / 4, a.Y + a.Height / 4, a.Width / 2, a.Height / 2);
        Native.SetForegroundWindow(h);
        await Task.Delay(200);
        if (Native.GetForegroundWindow() != h) return; // never send the shortcut to another window
        keybd_event(0x5B, 0, 0, UIntPtr.Zero);
        keybd_event(arrow, 0, 1, UIntPtr.Zero);
        keybd_event(arrow, 0, 3, UIntPtr.Zero);
        keybd_event(0x5B, 0, 2, UIntPtr.Zero);
        await Task.Delay(350);
    }

    void OpenGroup(List<IntPtr> list, IntPtr target)
    {
        var screens = list.GroupBy(h => System.Windows.Forms.Screen.FromHandle(h).DeviceName)
            .Select(g => g.ToList()).ToList();
        if (screens.Count > 1) // different monitors: split only those that share one
        {
            foreach (var same in screens)
                if (same.Count > 1) Native.Split(same, same[0]);
                else
                {
                    if (Native.IsIconic(same[0])) Native.ShowWindow(same[0], Native.SW_RESTORE);
                    Native.Raise(same[0], false);
                }
            Native.SetForegroundWindow(target);
        }
        else if (list.Count == 2)
        {
            var ordered = list.OrderBy(h => Native.Visible(h, out var r) ? r.Left : 0).ToList();
            _ = SnapPairAsync(ordered[0], ordered[1], target);
        }
        else Native.Split(list, target);
    }

    // ---- group name and colour, remembered by the programs in it
    string GroupKey(IntPtr h)
    {
        var g = StageOf(h);
        if (g == null) return "";
        return string.Join("+", g.Select(x => _keys.GetValueOrDefault(x, "")).Where(x => x != "").OrderBy(x => x));
    }

    static readonly string[] Palette = { "#2DD4BF", "#FBBF24", "#FB7185", "#A78BFA", "#60A5FA", "#4ADE80", "#F97316", "#F472B6" };

    GroupStyle? StyleOf(IntPtr h)
    {
        var key = GroupKey(h);
        if (key == "") return null;
        if (!_s.GroupStyles.TryGetValue(key, out var style)) _s.GroupStyles[key] = style = new();
        if (style.Color == null && _s.AutoColor)
        {
            var used = _stages.Where(g => g.Count > 0).Select(g => _s.GroupStyles.GetValueOrDefault(GroupKey(g.First()))?.Color).ToList();
            style.Color = Palette.FirstOrDefault(c => !used.Contains(c)) ?? Palette[_stages.Count % Palette.Length];
            _s.Save();
        }
        return style;
    }

    [DllImport("user32.dll")] static extern bool IsWindow(IntPtr h);

    // a group needs two windows: closed ones leave, and a lone window is no longer a group
    void PruneGroups()
    {
        bool changed = false;
        foreach (var g in _stages.ToList())
        {
            if (g.All(h => IsWindow(h) && Native.IsWindowVisible(h))) continue;
            var old = GroupKey(g.First());
            g.RemoveWhere(h => !IsWindow(h) || !Native.IsWindowVisible(h));
            if (g.Count < 2) _stages.Remove(g);
            else if (_s.GroupStyles.TryGetValue(old, out var style)) _s.GroupStyles.TryAdd(GroupKey(g.First()), style);
            changed = true;
        }
        if (!changed) return;
        _s.Stages = _stages.Select(g => g.Select(h => (long)h).ToList()).ToList();
        _s.Save();
    }

    void EditGroup(IntPtr h, string? name, string? color)
    {
        var key = GroupKey(h);
        if (key == "") return;
        if (!_s.GroupStyles.TryGetValue(key, out var style)) _s.GroupStyles[key] = style = new();
        if (name != null) style.Name = name;
        if (color != null) style.Color = color;
        _s.Save();
        Arrange();
    }

    static string? Ask(string question)
    {
        var box = new TextBox { Margin = new Thickness(0, 8, 0, 8), Padding = new Thickness(6) };
        var ok = new Button { Content = "تمام", IsDefault = true };
        var panel = new StackPanel { Margin = new Thickness(16) };
        panel.Children.Add(new TextBlock { Text = question });
        panel.Children.Add(box);
        panel.Children.Add(ok);
        var w = new Window
        {
            Title = "Stage Sidebar", Content = panel, Width = 300, SizeToContent = SizeToContent.Height, Topmost = true,
            FlowDirection = FlowDirection.RightToLeft, WindowStartupLocation = WindowStartupLocation.CenterScreen,
        };
        w.SetResourceReference(Window.BackgroundProperty, "Back");
        w.SetResourceReference(Window.ForegroundProperty, "Fore");
        ok.Click += (_, _) => w.DialogResult = true;
        w.Loaded += (_, _) => { w.Activate(); box.Focus(); };
        return w.ShowDialog() == true && box.Text.Trim() != "" ? box.Text.Trim() : null;
    }

    // ---- "these apps always together": applied to every new window
    void AddRule(IntPtr h)
    {
        var g = StageOf(h);
        if (g == null) return;
        var apps = g.Select(x => _keys.GetValueOrDefault(x, "")).Where(x => x != "").Distinct().ToList();
        if (apps.Count < 2) return;
        _s.Rules.RemoveAll(r => r.Intersect(apps).Any());
        _s.Rules.Add(apps);
        _s.Save();
    }

    void ApplyRules()
    {
        foreach (var it in _items.Where(i => !_ruled.Contains(i.Hwnd)).ToList())
        {
            _ruled.Add(it.Hwnd);
            var rule = _s.Rules.FirstOrDefault(r => r.Contains(it.App));
            if (rule == null || StageOf(it.Hwnd) != null) continue;
            var mate = _items.FirstOrDefault(o => o.App != it.App && rule.Contains(o.App));
            if (mate == null) continue;
            Join(it.Hwnd, mate.Hwnd);
        }
    }

    // ---- extra right-click entries
    void PlusMenu(ContextMenu menu, Item it)
    {
        MenuItem Sub(string text, ItemsControl to, Action? run = null)
        {
            var m = new MenuItem { Header = text };
            if (run != null) m.Click += (_, _) => run();
            to.Items.Add(m);
            return m;
        }
        Sub("كتم / تشغيل الصوت", menu, () => Sound.ToggleMute(it.App));
        Sub("طلّع كل نوافذ التطبيق", menu, () =>
        {
            var all = _items.Where(i => i.App == it.App).Select(i => i.Hwnd).ToList();
            OpenGroup(all, it.Hwnd);
        });
        var group = Sub("المجموعة", menu);
        Sub("اسم المجموعة...", group, () => { var n = Ask("اسم المجموعة"); if (n != null) EditGroup(it.Hwnd, n, null); });
        foreach (var (label, hex) in new[] { ("زمردي", "#2DD4BF"), ("ذهبي", "#FBBF24"), ("وردي", "#FB7185"), ("بنفسجي", "#A78BFA"), ("من غير لون", "") })
            Sub(label, group, () => EditGroup(it.Hwnd, null, hex));
        Sub("لون تاني...", group, () =>
        {
            using var d = new System.Windows.Forms.ColorDialog { FullOpen = true };
            if (d.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                EditGroup(it.Hwnd, null, $"#{d.Color.R:X2}{d.Color.G:X2}{d.Color.B:X2}");
        });
        Sub("خليهم مع بعض دايمًا", group, () => AddRule(it.Hwnd));
        Sub("امسح كل القواعد التلقائية", group, () => { _s.Rules.Clear(); _s.Save(); });
    }

    // ---- desktop click and presentations
    bool OnDesktop()
    {
        var name = new StringBuilder(64);
        GetClassName(Native.GetForegroundWindow(), name, name.Capacity);
        return name.ToString() is "Progman" or "WorkerW";
    }

    void ClearStage()
    {
        if (!_s.StageMode || !_s.DesktopClears || !OnDesktop()) return;
        foreach (var it in _items)
            if (!Native.IsIconic(it.Hwnd)) Native.ShowWindow(it.Hwnd, Native.SW_MINIMIZE);
        _onStage.Clear();
    }

    bool Presenting() => _s.HideInGames && SHQueryUserNotificationState(out var s) == 0 && s is 3 or 4;

    // ---- workspaces with any name
    void NewSpace()
    {
        var name = Ask("اسم مساحة العمل الجديدة (هتحفظ النوافذ المفتوحة)");
        if (name != null) SaveSpace(name);
    }

    void Welcome()
    {
        if (_s.Welcomed) return;
        _s.Welcomed = true;
        _s.Save();
        MessageBox.Show("أهلًا!\n\n• اسحب مصغّر على التاني تعمل مجموعة.\n• كليك يمين: الصوت، اسم المجموعة ولونها، والقواعد.\n• Ctrl+Alt+Space للبحث.\n• الإعدادات من الترس أو أيقونة الساعة.",
            "Stage Sidebar", MessageBoxButton.OK, MessageBoxImage.Information, MessageBoxResult.OK,
            MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign);
    }
}
