using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace StageSidebar;

public partial class MainWindow
{
    [StructLayout(LayoutKind.Sequential)] struct Key { public Guid Id; public int Pid; }
    [StructLayout(LayoutKind.Explicit, Size = 24)] struct Variant { [FieldOffset(0)] public ushort Type; [FieldOffset(8)] public IntPtr Text; }
    [ComImport, Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IStore { int GetCount(out int n); int GetAt(int i, out Key k); [PreserveSig] int GetValue(ref Key k, out Variant v); }
    [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IImages { [PreserveSig] int GetImage(Native.SIZE size, int flags, out IntPtr bitmap); }
    [StructLayout(LayoutKind.Sequential)] struct Header { public int Size, Width, Height; public short Planes, Bits; public int A, B, C, D, E, F; }

    [DllImport("shell32.dll")] static extern int SHGetPropertyStoreForWindow(IntPtr h, ref Guid iid, out IStore store);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHCreateItemFromParsingName(string name, IntPtr ctx, ref Guid iid, out IImages item);
    [DllImport("ole32.dll")] static extern int PropVariantClear(ref Variant v);
    [DllImport("gdi32.dll")] static extern int GetDIBits(IntPtr dc, IntPtr bmp, uint start, uint lines, byte[] bits, ref Header info, uint usage);
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr dc);
    [DllImport("user32.dll")] static extern bool SetLayeredWindowAttributes(IntPtr h, uint key, byte alpha, uint flags);
    [DllImport("user32.dll")] static extern bool IsHungAppWindow(IntPtr h);
    [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint access, bool inherit, uint pid);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr p, int flags, StringBuilder name, ref int size);

    // works for programs running as administrator too
    static string ExeOf(IntPtr h)
    {
        WindowPid(h, out var pid);
        var process = OpenProcess(0x1000, false, pid);
        if (process == IntPtr.Zero) return "";
        var name = new StringBuilder(1024);
        int size = name.Capacity;
        bool ok = QueryFullProcessImageName(process, 0, name, ref size);
        CloseHandle(process);
        if (!ok) return "";
        var exe = name.ToString();
        return exe.EndsWith("ApplicationFrameHost.exe", StringComparison.OrdinalIgnoreCase) && AppId(h) is { } app
            ? "shell:AppsFolder\\" + app : exe;
    }

    internal static string? AppId(IntPtr h)
    {
        IStore? store = null;
        try
        {
            var iid = typeof(IStore).GUID;
            if (SHGetPropertyStoreForWindow(h, ref iid, out store) != 0 || store == null) return null;
            var key = new Key { Id = new("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"), Pid = 5 };
            if (store.GetValue(ref key, out var v) != 0) return null;
            var id = v.Type == 31 ? Marshal.PtrToStringUni(v.Text) : null;
            PropVariantClear(ref v);
            return id;
        }
        catch { return null; }
        finally
        {
            if (store != null && Marshal.IsComObject(store)) Marshal.ReleaseComObject(store);
        }
    }

    // Store apps (Settings, Photos, WhatsApp...) keep their icon under their app id
    static ImageSource? StoreIcon(IntPtr h)
    {
        IImages? item = null;
        try
        {
            var id = AppId(h);
            var itemId = typeof(IImages).GUID;
            if (id == null || SHCreateItemFromParsingName("shell:AppsFolder\\" + id, IntPtr.Zero, ref itemId, out item) != 0
                || item == null || item.GetImage(new Native.SIZE { cx = 128, cy = 128 }, 4, out var bitmap) != 0) return null;
            var info = new Header { Size = 40, Width = 128, Height = -128, Planes = 1, Bits = 32 };
            var bits = new byte[128 * 128 * 4];
            var dc = GetDC(IntPtr.Zero);
            int lines = GetDIBits(dc, bitmap, 0, 128, bits, ref info, 0);
            ReleaseDC(IntPtr.Zero, dc);
            Native.DeleteObject(bitmap);
            return lines == 0 ? null : BitmapSource.Create(128, 128, 96, 96, PixelFormats.Pbgra32, null, bits, 512);
        }
        catch { return null; }
        finally
        {
            if (item != null && Marshal.IsComObject(item)) Marshal.ReleaseComObject(item);
        }
    }

    // last resort, so no card is ever left without an icon
    static ImageSource LetterIcon(string name)
    {
        var g = new DrawingGroup();
        g.Children.Add(new GeometryDrawing(new SolidColorBrush(Color.FromRgb(45, 90, 120)), null, new RectangleGeometry(new Rect(0, 0, 64, 64), 14, 14)));
        var text = new FormattedText(name.Length > 0 ? name[..1].ToUpper() : "?", System.Globalization.CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight, new Typeface("Segoe UI"), 36, Brushes.White, 1);
        g.Children.Add(new GeometryDrawing(Brushes.White, null, text.BuildGeometry(new Point(32 - text.Width / 2, 32 - text.Height / 2))));
        return new DrawingImage(g);
    }

    // ---- pictures of every window, including ones never opened since the bar started
    static readonly Dictionary<IntPtr, (int Style, Native.PLACEMENT Place)> _peeking = new();
    static bool _peekBusy;
    int _next;
    static bool _paused;
    Native.POINT _lastMouse;
    DateTime _movedAt;
    // capturing while the pointer moves makes it flicker, and a hidden bar needs no pictures
    bool CanCapture => !_paused && _shown && (DateTime.Now - _movedAt).TotalMilliseconds > 700;

    static string PeekFile => System.IO.Path.Combine(AppLog.LogDirectory, "peek.txt");

    static void RecoverPeek()
    {
        try
        {
            if (!System.IO.File.Exists(PeekFile)) return;
            var a = System.IO.File.ReadAllText(PeekFile).Split('|');
            var h = (IntPtr)long.Parse(a[0]);
            WindowPid(h, out var pid);
            if (IsWindow(h) && pid == uint.Parse(a[1]))
            {
                SetLayeredWindowAttributes(h, 0, 255, 2);
                Native.SetWindowLong(h, Native.GWL_EXSTYLE, int.Parse(a[2]));
                Native.ShowWindow(h, 7); // back to minimised
            }
            System.IO.File.Delete(PeekFile);
        }
        catch (Exception ex) { AppLog.Error("RecoverPeek", ex); }
    }

    async Task CaptureNextAsync()
    {
        if (!CanCapture || (!IsMain && _s.MirrorScreens) || _peekBusy || _drag != null || Presenting() || Native.IsFullScreen() || System.Windows.Input.Mouse.LeftButton == System.Windows.Input.MouseButtonState.Pressed) return;
        _peekBusy = true;
        try
        {
            var hidden = _s.PeekMinimized ? _items.FirstOrDefault(i => i.Bmp == null && !i.Tried && Native.IsIconic(i.Hwnd)) : null;
            if (hidden != null) { await Peek(hidden); Arrange(); }
            else if (_items.Count > 0) await CaptureAsync(_items[_next++ % _items.Count]); // background windows stay fresh
        }
        catch (Exception ex) { AppLog.Error("CaptureNext", ex); }
        finally { _peekBusy = false; }
    }

    // restores a minimised window almost fully transparent, photographs it, then puts it back
    async Task Peek(Item it)
    {
        var h = it.Hwnd;
        it.Tried = true;
        int style = Native.GetWindowLong(h, Native.GWL_EXSTYLE);
        if ((style & 0x80000) != 0 || IsHungAppWindow(h)) return; // already layered: leave it alone
        var place = new Native.PLACEMENT { length = Marshal.SizeOf<Native.PLACEMENT>() };
        if (!Native.GetWindowPlacement(h, ref place)) return;
        WindowPid(h, out var pid);
        // written first, so a killed app can repair the window on its next start
        try { System.IO.File.WriteAllText(PeekFile, $"{(long)h}|{pid}|{style}"); }
        catch { return; }
        Native.SetWindowLong(h, Native.GWL_EXSTYLE, style | 0x80000 | 0x20);
        if (!SetLayeredWindowAttributes(h, 0, 1, 2)) { Native.SetWindowLong(h, Native.GWL_EXSTYLE, style); return; }
        _peeking[h] = (style, place);
        try
        {
            Native.ShowWindow(h, 4); // show without taking the focus
            await Task.Delay(450);
            if (!Native.IsIconic(h)) SetShot(it, await Task.Run(() => Native.Snapshot(h, 560)));
        }
        catch (Exception ex) { AppLog.Error("Peek", ex); }
        finally
        {
            PutAway(h);
            await Task.Delay(300);
            Reveal(h);
        }
    }

    void PutAway(IntPtr h)
    {
        if (!_peeking.TryGetValue(h, out var p) || Native.GetForegroundWindow() == h) return; // the user opened it meanwhile
        var place = p.Place;
        place.showCmd = 7;
        place.flags |= 4;
        Native.SetWindowPlacement(h, ref place);
    }

    void Reveal(IntPtr h)
    {
        if (!_peeking.Remove(h, out var p)) return;
        SetLayeredWindowAttributes(h, 0, 255, 2);
        Native.SetWindowLong(h, Native.GWL_EXSTYLE, p.Style);
        try { System.IO.File.Delete(PeekFile); } catch { }
    }
}
