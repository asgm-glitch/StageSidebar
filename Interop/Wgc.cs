using System.Runtime.InteropServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace StageSidebar;

// Windows Graphics Capture through raw COM (no extra packages). Returns null on any failure; PrintWindow then takes over.
static unsafe class Wgc
{
    [StructLayout(LayoutKind.Sequential)] struct Size { public int W, H; }
    [StructLayout(LayoutKind.Sequential)] struct Desc { public uint W, H, Mips, Array, Format, Samples, Quality, Usage, Bind, Cpu, Misc; }
    [StructLayout(LayoutKind.Sequential)] struct Mapped { public byte* Data; public uint Row, Depth; }

    [DllImport("d3d11.dll")] static extern int D3D11CreateDevice(nint adapter, int type, nint sw, uint flags, nint levels, uint n, uint sdk, out nint device, out int level, out nint context);
    [DllImport("d3d11.dll")] static extern int CreateDirect3D11DeviceFromDXGIDevice(nint dxgi, out nint device);
    [DllImport("combase.dll", CharSet = CharSet.Unicode)] static extern int WindowsCreateString(string s, int length, out nint h);
    [DllImport("combase.dll")] static extern int WindowsDeleteString(nint h);
    [DllImport("combase.dll")] static extern int RoGetActivationFactory(nint name, in Guid iid, out nint factory);

    static readonly object Gate = new();
    static nint _device, _context, _winrt, _items, _pools;
    public static bool Enabled = true;

    static void Check(int hr) => Marshal.ThrowExceptionForHR(hr);
    static void* Slot(nint o, int n) => (*(void***)o)[n];
    static nint As(nint o, string iid) { Check(Marshal.QueryInterface(o, new Guid(iid), out var p)); return p; }
    static nint Factory(string name, string iid)
    {
        Check(WindowsCreateString(name, name.Length, out var h));
        try { Check(RoGetActivationFactory(h, new Guid(iid), out var f)); return f; }
        finally { WindowsDeleteString(h); }
    }

    static void Init()
    {
        if (_pools != 0) return;
        Check(D3D11CreateDevice(0, 1, 0, 0x20, 0, 0, 7, out _device, out _, out _context));
        var dxgi = As(_device, "54ec77fa-1377-44e6-8c32-88fd5f44c84c");
        Check(CreateDirect3D11DeviceFromDXGIDevice(dxgi, out _winrt));
        Marshal.Release(dxgi);
        _items = Factory("Windows.Graphics.Capture.GraphicsCaptureItem", "3628E81B-3CAC-4C60-B7F4-23CE0E0C3356");
        _pools = Factory("Windows.Graphics.Capture.Direct3D11CaptureFramePool", "589B103F-6BBC-5DF5-A991-02E28B3B66D5");
    }

    static void Close(nint o)
    {
        if (o == 0) return;
        if (Marshal.QueryInterface(o, new Guid("30D5A829-7FA4-4026-83BB-D75BAE4EA99E"), out var c) == 0)
        {
            ((delegate* unmanaged<nint, int>)Slot(c, 6))(c);
            Marshal.Release(c);
        }
        Marshal.Release(o);
    }

    public static void Dispose()
    {
        lock (Gate)
        {
            foreach (var o in new[] { _pools, _items, _winrt, _context, _device })
                if (o != 0) Marshal.Release(o);
            _pools = _items = _winrt = _context = _device = 0;
        }
    }

    public static BitmapSource? Grab(nint window)
    {
        // needs a system that lets us hide the yellow capture border
        if (!Enabled || !OperatingSystem.IsWindowsVersionAtLeast(10, 0, 20348)) return null;
        lock (Gate)
        {
            nint item = 0, pool = 0, session = 0, frame = 0, surface = 0, access = 0, texture = 0, staging = 0;
            try
            {
                Init();
                var itemId = new Guid("79C3F95B-31F7-4EC2-A464-632EF5D30760");
                Check(((delegate* unmanaged<nint, nint, Guid*, nint*, int>)Slot(_items, 3))(_items, window, &itemId, &item));
                Size size;
                Check(((delegate* unmanaged<nint, Size*, int>)Slot(item, 7))(item, &size));
                Check(((delegate* unmanaged<nint, nint, int, int, Size, nint*, int>)Slot(_pools, 6))(_pools, _winrt, 87, 1, size, &pool));
                Check(((delegate* unmanaged<nint, nint, nint*, int>)Slot(pool, 10))(pool, item, &session));
                var quiet = As(session, "F2CDD966-22AE-5EA1-9596-3A289344C3BE");
                int hr = ((delegate* unmanaged<nint, byte, int>)Slot(quiet, 7))(quiet, 0);
                Marshal.Release(quiet);
                Check(hr);
                // leave the mouse pointer out of the capture (helps against flicker)
                if (Marshal.QueryInterface(session, new Guid("2C39AE40-7D2E-5044-804E-8B6799D4CF9E"), out var cursor) == 0)
                {
                    ((delegate* unmanaged<nint, byte, int>)Slot(cursor, 7))(cursor, 0);
                    Marshal.Release(cursor);
                }
                Check(((delegate* unmanaged<nint, int>)Slot(session, 6))(session));
                for (int i = 0; i < 30 && frame == 0; i++)
                {
                    Thread.Sleep(8);
                    Check(((delegate* unmanaged<nint, nint*, int>)Slot(pool, 7))(pool, &frame));
                }
                if (frame == 0) return null;
                Check(((delegate* unmanaged<nint, nint*, int>)Slot(frame, 6))(frame, &surface));
                access = As(surface, "A9B3D012-3DF2-4EE3-B8D1-8695F457D3C1");
                var textureId = new Guid("6f15aaf2-d208-4e89-9ab4-489535d34f9c");
                Check(((delegate* unmanaged<nint, Guid*, nint*, int>)Slot(access, 3))(access, &textureId, &texture));
                Desc d;
                ((delegate* unmanaged<nint, Desc*, void>)Slot(texture, 10))(texture, &d);
                d.Usage = 3; d.Cpu = 0x20000; d.Bind = 0; d.Misc = 0;
                Check(((delegate* unmanaged<nint, Desc*, nint, nint*, int>)Slot(_device, 5))(_device, &d, 0, &staging));
                ((delegate* unmanaged<nint, nint, nint, void>)Slot(_context, 47))(_context, staging, texture);
                Mapped m;
                Check(((delegate* unmanaged<nint, nint, uint, int, uint, Mapped*, int>)Slot(_context, 14))(_context, staging, 0, 1, 0, &m));
                var image = BitmapSource.Create((int)d.W, (int)d.H, 96, 96, PixelFormats.Bgr32, null, (nint)m.Data, checked((int)(m.Row * d.H)), (int)m.Row);
                ((delegate* unmanaged<nint, nint, uint, void>)Slot(_context, 15))(_context, staging, 0);
                return image;
            }
            catch { return null; }
            finally
            {
                Close(session); Close(frame); Close(pool);
                foreach (var o in new[] { staging, texture, access, surface, item }) if (o != 0) Marshal.Release(o);
            }
        }
    }
}
