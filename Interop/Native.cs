using System.Runtime.InteropServices;
using System.Text;

namespace StageSidebar;

internal static class Native
{
    public const int GWL_STYLE = -16;
    public const int GWL_EXSTYLE = -20;
    public const int WS_EX_TOOLWINDOW = 0x00000080;
    public const int WS_EX_APPWINDOW = 0x00040000;
    public const int WS_EX_NOACTIVATE = 0x08000000;
    public const uint GW_OWNER = 4;

    public const int SW_MINIMIZE = 6;
    public const int SW_RESTORE = 9;

    public const uint SWP_NOZORDER = 0x0004;
    public const uint SWP_SHOWWINDOW = 0x0040;

    public const int DWMWA_CLOAKED = 14;

    public const int DWM_TNP_RECTDESTINATION = 0x1;
    public const int DWM_TNP_OPACITY = 0x4;
    public const int DWM_TNP_VISIBLE = 0x8;
    public const int DWM_TNP_SOURCECLIENTAREAONLY = 0x10;

    public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    public struct RECT
    {
        public int Left, Top, Right, Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct SIZE
    {
        public int cx, cy;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct DWM_THUMBNAIL_PROPERTIES
    {
        public int dwFlags;
        public RECT rcDestination;
        public RECT rcSource;
        public byte opacity;
        [MarshalAs(UnmanagedType.Bool)] public bool fVisible;
        [MarshalAs(UnmanagedType.Bool)] public bool fSourceClientAreaOnly;
    }

    // ---- user32 ----
    [DllImport("user32.dll")]
    public static extern bool EnumWindows(EnumWindowsProc cb, IntPtr lParam);

    [DllImport("user32.dll")]
    public static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll")]
    public static extern bool IsIconic(IntPtr hWnd);

    [DllImport("user32.dll")]
    public static extern bool IsZoomed(IntPtr hWnd);

    [DllImport("user32.dll")]
    public static extern IntPtr GetWindow(IntPtr hWnd, uint uCmd);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
    public static extern int GetWindowLong(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int maxCount);

    [DllImport("user32.dll")]
    public static extern int GetWindowTextLength(IntPtr hWnd);

    [DllImport("user32.dll", EntryPoint = "ShowWindowAsync")]
    public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll")]
    public static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter,
        int x, int y, int cx, int cy, uint uFlags);

    // ---- dwmapi ----
    [DllImport("dwmapi.dll")]
    public static extern int DwmRegisterThumbnail(IntPtr dest, IntPtr src, out IntPtr thumb);

    [DllImport("dwmapi.dll")]
    public static extern int DwmUnregisterThumbnail(IntPtr thumb);

    [DllImport("dwmapi.dll")]
    public static extern int DwmUpdateThumbnailProperties(IntPtr thumb, ref DWM_THUMBNAIL_PROPERTIES props);

    [DllImport("dwmapi.dll")]
    public static extern int DwmQueryThumbnailSourceSize(IntPtr thumb, out SIZE size);

    [DllImport("dwmapi.dll")]
    public static extern int DwmGetWindowAttribute(IntPtr hWnd, int attr, out int value, int size);

    // ---- extras ----
    [StructLayout(LayoutKind.Sequential)]
    public struct POINT { public int X, Y; }

    [DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
    public static extern int SetWindowLong(IntPtr hWnd, int nIndex, int value);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] public static extern bool GetCursorPos(out POINT p);
    [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h, uint msg, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr h, int id, uint mods, uint vk);
    [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr h, int id);
    [DllImport("user32.dll")] public static extern int SetWindowRgn(IntPtr h, IntPtr rgn, bool redraw);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out int pid);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] static extern int GetSystemMetrics(int index);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int max);
    [DllImport("gdi32.dll")] public static extern IntPtr CreateRectRgn(int l, int t, int r, int b);
    [DllImport("gdi32.dll")] public static extern IntPtr CreateRoundRectRgn(int l, int t, int r, int b, int w, int h);
    [DllImport("gdi32.dll")] public static extern int CombineRgn(IntPtr dest, IntPtr a, IntPtr b, int mode);
    [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr obj);

    public static bool IsFullScreen(string? screen = null)
    {
        var h = GetForegroundWindow();
        if (screen != null && System.Windows.Forms.Screen.FromHandle(h).DeviceName != screen) return false;
        var name = new StringBuilder(64);
        GetClassName(h, name, name.Capacity);
        if (name.ToString() is "Progman" or "WorkerW") return false; // desktop
        // a maximised window with a title bar is not full screen
        if (IsZoomed(h) && (GetWindowLong(h, GWL_STYLE) & 0x00C00000) == 0x00C00000) return false;
        return GetWindowRect(h, out var r)
            && System.Windows.Forms.Screen.FromHandle(h).Bounds is var s
            && r.Left <= s.Left && r.Top <= s.Top && r.Right >= s.Right && r.Bottom >= s.Bottom;
    }

    public delegate void WinEventProc(IntPtr hook, uint ev, IntPtr hwnd, int idObject, int idChild, uint thread, uint time);
    [DllImport("user32.dll")] public static extern IntPtr SetWinEventHook(uint min, uint max, IntPtr mod, WinEventProc proc, uint pid, uint tid, uint flags);
    [DllImport("user32.dll")] public static extern bool UnhookWinEvent(IntPtr hook);
    [DllImport("user32.dll")] static extern IntPtr SendMessageTimeout(IntPtr h, uint msg, IntPtr w, IntPtr l, uint flags, uint ms, out IntPtr result);
    [DllImport("user32.dll", EntryPoint = "GetClassLongPtrW")] static extern IntPtr GetClassLongPtr(IntPtr h, int index);

    [DllImport("user32.dll")] static extern bool IsHungAppWindow(IntPtr h);

    public static IntPtr GetIcon(IntPtr h)
    {
        SendMessageTimeout(h, 0x7F, 2, 0, 2, 50, out var icon);
        if (icon == IntPtr.Zero) SendMessageTimeout(h, 0x7F, 1, 0, 2, 50, out icon);
        if (icon == IntPtr.Zero) icon = GetClassLongPtr(h, -14);
        return icon != IntPtr.Zero ? icon : GetClassLongPtr(h, -34);
    }

    public static string AppKey(IntPtr h)
    {
        GetWindowThreadProcessId(h, out int pid);
        try
        {
            using var p = System.Diagnostics.Process.GetProcessById(pid);
            return p.ProcessName == "ApplicationFrameHost" ? MainWindow.AppId(h) ?? GetTitle(h) : p.ProcessName;
        }
        catch { return GetTitle(h); }
    }

    public static bool Covers(IntPtr h, double l, double t, double r, double b)
    {
        var name = new StringBuilder(64);
        GetClassName(h, name, name.Capacity);
        if (name.ToString() is "Progman" or "WorkerW" or "Shell_TrayWnd" || IsIconic(h)) return false;
        return GetWindowRect(h, out var w) && w.Left < r && w.Right > l && w.Top < b && w.Bottom > t;
    }

    [DllImport("user32.dll")] static extern bool GetLayeredWindowAttributes(IntPtr h, out uint key, out byte alpha, out uint flags);

    [DllImport("user32.dll")] public static extern void SwitchToThisWindow(IntPtr h, bool altTab);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    public static bool CtrlDown() => GetAsyncKeyState(0x11) < 0;

    [DllImport("user32.dll")] static extern bool PrintWindow(IntPtr h, IntPtr dc, uint flags);
    [DllImport("dwmapi.dll", EntryPoint = "DwmGetWindowAttribute")] static extern int DwmFrame(IntPtr h, int attr, out RECT r, int size);

    public static System.Windows.Media.Imaging.BitmapSource? Snapshot(IntPtr h, int max = 400, bool allowWgc = true)
    {
        if (IsIconic(h) || IsHungAppWindow(h) || !GetWindowRect(h, out var w)) return null;
        if (allowWgc && Wgc.Grab(h) is { } shot)
        {
            System.Windows.Media.Imaging.BitmapSource small = shot.PixelWidth > max
                ? new System.Windows.Media.Imaging.TransformedBitmap(shot, new System.Windows.Media.ScaleTransform((double)max / shot.PixelWidth, (double)max / shot.PixelWidth)) : shot;
            var ready = new System.Windows.Media.Imaging.CachedBitmap(small, System.Windows.Media.Imaging.BitmapCreateOptions.None, System.Windows.Media.Imaging.BitmapCacheOption.OnLoad);
            ready.Freeze();
            return ready;
        }
        int width = w.Right - w.Left, height = w.Bottom - w.Top;
        if (width <= 0 || height <= 0) return null;
        using var bmp = new System.Drawing.Bitmap(width, height);
        using (var g = System.Drawing.Graphics.FromImage(bmp))
        {
            var dc = g.GetHdc();
            bool ok = PrintWindow(h, dc, 2); // PW_RENDERFULLCONTENT
            g.ReleaseHdc(dc);
            if (!ok) return null;
        }
        var hbmp = bmp.GetHbitmap();
        try
        {
            System.Windows.Media.Imaging.BitmapSource img = System.Windows.Interop.Imaging.CreateBitmapSourceFromHBitmap(
                hbmp, IntPtr.Zero, System.Windows.Int32Rect.Empty, System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions());
            // cut the invisible resize borders
            if (DwmFrame(h, 9, out var f, 16) == 0)
            {
                int x = Math.Max(0, f.Left - w.Left), y = Math.Max(0, f.Top - w.Top);
                int cw = Math.Min(width - x, f.Right - f.Left), ch = Math.Min(height - y, f.Bottom - f.Top);
                if (cw > 0 && ch > 0) img = new System.Windows.Media.Imaging.CroppedBitmap(img, new System.Windows.Int32Rect(x, y, cw, ch));
            }
            if (img.PixelWidth > max) // small textures draw faster and shimmer less
                img = new System.Windows.Media.Imaging.TransformedBitmap(img, new System.Windows.Media.ScaleTransform((double)max / img.PixelWidth, (double)max / img.PixelWidth));
            var done = new System.Windows.Media.Imaging.CachedBitmap(img, System.Windows.Media.Imaging.BitmapCreateOptions.None, System.Windows.Media.Imaging.BitmapCacheOption.OnLoad);
            done.Freeze();
            return done;
        }
        finally { DeleteObject(hbmp); }
    }

    // NOSIZE | NOMOVE | NOACTIVATE; going topmost and back raises a window without keeping it there
    public static void Raise(IntPtr h, bool stayOnTop)
    {
        SetWindowPos(h, (IntPtr)(-1), 0, 0, 0, 0, 0x13);
        if (!stayOnTop) SetWindowPos(h, (IntPtr)(-2), 0, 0, 0, 0, 0x13);
    }

    // true when the window's centre is on the primary screen
    public static bool OnScreen(IntPtr h, double width, double height)
    {
        if (!GetWindowRect(h, out var r)) return false;
        int x = (r.Left + r.Right) / 2, y = (r.Top + r.Bottom) / 2;
        return x >= 0 && y >= 0 && x < width && y < height;
    }

    public static void PlaceAt(List<IntPtr> list, int x, int y, int w, int h)
    {
        int cols = list.Count <= 3 ? Math.Max(1, list.Count) : (int)Math.Ceiling(Math.Sqrt(list.Count));
        int rows = Math.Max(1, (list.Count + cols - 1) / cols);
        int each = w / cols, tall = h / rows;
        for (int i = 0; i < list.Count; i++)
        {
            // restore straight into the target rectangle, so the app lays itself out once
            var p = new PLACEMENT { length = Marshal.SizeOf<PLACEMENT>(), showCmd = 1 };
            int left = x + i % cols * each, top = y + i / cols * tall;
            p.normal = new RECT { Left = left, Top = top, Right = left + each, Bottom = top + tall };
            SetWindowPlacement(list[i], ref p);
            SetWindowPos(list[i], IntPtr.Zero, left, top, each, tall, 0x34); // + FRAMECHANGED forces a redraw
            Raise(list[i], false);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct PLACEMENT { public int length, flags, showCmd; public POINT min, max; public RECT normal; }
    [DllImport("user32.dll")] public static extern bool GetWindowPlacement(IntPtr h, ref PLACEMENT p);
    [DllImport("user32.dll")] public static extern bool SetWindowPlacement(IntPtr h, ref PLACEMENT p);

    // splits the whole screen the chosen window is on between the group
    public static void Split(List<IntPtr> list, IntPtr target)
    {
        var a = System.Windows.Forms.Screen.FromHandle(target).WorkingArea;
        // keep whoever is already on the left on the left
        var ordered = list.OrderBy(h => GetWindowRect(h, out var r) ? r.Left : 0).ThenBy(h => (long)h).ToList();
        // already side by side and filling the screen: keep the sizes the user chose
        if (Tiled(ordered, a.Left, a.Right)) foreach (var h in ordered) Raise(h, false);
        else
        {
            PlaceAt(ordered, a.X, a.Y, a.Width, a.Height);
            // close the gaps made by the invisible resize borders
            int cols = ordered.Count <= 3 ? Math.Max(1, ordered.Count) : (int)Math.Ceiling(Math.Sqrt(ordered.Count));
            int rows = Math.Max(1, (ordered.Count + cols - 1) / cols);
            int each = a.Width / cols, tall = a.Height / rows;
            for (int i = 0; i < ordered.Count; i++)
            {
                int c = i % cols, r = i / cols;
                Fit(ordered[i], a.X + c * each, a.Y + r * tall,
                    c == cols - 1 ? a.Width - c * each : each, r == rows - 1 ? a.Height - r * tall : tall);
            }
        }
        SetForegroundWindow(target);
    }

    static bool Tiled(List<IntPtr> list, int left, int right)
    {
        int edge = left;
        foreach (var h in list)
        {
            if (!Visible(h, out var r) || Math.Abs(r.Left - edge) > 4) return false;
            edge = r.Right;
        }
        return Math.Abs(edge - right) <= 4;
    }

    // the rectangle the user actually sees (without the invisible borders)
    public static bool Visible(IntPtr h, out RECT r)
    {
        r = default;
        if (IsIconic(h) || !IsWindowVisible(h)) return false;
        return DwmFrame(h, 9, out r, 16) == 0 || GetWindowRect(h, out r);
    }

    // puts the visible edges of a window exactly on the given rectangle
    public static void Fit(IntPtr h, int x, int y, int w, int height)
    {
        int l = 0, t = 0, r = 0, b = 0;
        if (GetWindowRect(h, out var o) && DwmFrame(h, 9, out var v, 16) == 0)
        {
            static int Edge(int n) => n is >= 0 and <= 32 ? n : 0;
            l = Edge(v.Left - o.Left); t = Edge(v.Top - o.Top);
            r = Edge(o.Right - v.Right); b = Edge(o.Bottom - v.Bottom);
        }
        SetWindowPos(h, IntPtr.Zero, x - l, y - t, w + l + r, height + t + b, 0x14); // no z-order, no activate
    }

    // ---- helpers ----
    public static string GetTitle(IntPtr hWnd)
    {
        int len = GetWindowTextLength(hWnd);
        if (len <= 0) return string.Empty;
        var sb = new StringBuilder(len + 1);
        GetWindowText(hWnd, sb, sb.Capacity);
        return sb.ToString();
    }

    /// <summary>Returns the windows that appear in Alt+Tab (roughly), front to back.</summary>
    public static List<IntPtr> GetAppWindows(IntPtr exclude)
    {
        var result = new List<IntPtr>();
        EnumWindows((h, _) =>
        {
            if (h == exclude) return true;
            GetWindowThreadProcessId(h, out int pid);
            if (pid == Environment.ProcessId) return true; // our own windows
            if (!IsWindowVisible(h)) return true;
            if (GetWindow(h, GW_OWNER) != IntPtr.Zero) return true;

            int ex = GetWindowLong(h, GWL_EXSTYLE);
            if ((ex & (WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE)) != 0 && (ex & WS_EX_APPWINDOW) == 0) return true;
            // Invisible (alpha 0) or tiny helper windows
            if ((ex & 0x80000) != 0 && GetLayeredWindowAttributes(h, out uint _, out byte alpha, out uint flags)
                && (flags & 2) != 0 && alpha == 0) return true;
            if (!IsIconic(h) && GetWindowRect(h, out var size) && (size.Right - size.Left < 80 || size.Bottom - size.Top < 50)) return true;

            // Skip "ghost" windows of suspended UWP apps / other virtual desktops
            DwmGetWindowAttribute(h, DWMWA_CLOAKED, out int cloaked, sizeof(int));
            if (cloaked != 0) return true;

            if (string.IsNullOrWhiteSpace(GetTitle(h))) return true;

            result.Add(h);
            return true;
        }, IntPtr.Zero);
        return result;
    }
}
