using System.Diagnostics;
using System.Runtime.InteropServices;

namespace StageSidebar;

// Mutes one program through the Windows volume mixer (Core Audio)
static class Sound
{
    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class Enumerator { }

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IDevices
    {
        int EnumAudioEndpoints(int flow, int mask, out IntPtr list);
        int GetDefaultAudioEndpoint(int flow, int role, out IDevice device);
    }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IDevice
    {
        int Activate(ref Guid iid, int context, IntPtr args, [MarshalAs(UnmanagedType.IUnknown)] out object made);
    }

    [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IManager
    {
        int GetAudioSessionControl(IntPtr id, int flags, out IntPtr control);
        int GetSimpleAudioVolume(IntPtr id, int flags, out IntPtr volume);
        int GetSessionEnumerator(out ISessions sessions);
    }

    [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ISessions
    {
        int GetCount(out int count);
        int GetSession(int index, [MarshalAs(UnmanagedType.IUnknown)] out object session);
    }

    [ComImport, Guid("bfb7ff88-7239-4fc9-8fa2-07c950be9c6d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ISession
    {
        int GetState(out int state);
        int GetDisplayName(out IntPtr name);
        int SetDisplayName(IntPtr name, IntPtr context);
        int GetIconPath(out IntPtr path);
        int SetIconPath(IntPtr path, IntPtr context);
        int GetGroupingParam(out Guid group);
        int SetGroupingParam(IntPtr group, IntPtr context);
        int RegisterAudioSessionNotification(IntPtr events);
        int UnregisterAudioSessionNotification(IntPtr events);
        int GetSessionIdentifier(out IntPtr id);
        int GetSessionInstanceIdentifier(out IntPtr id);
        int GetProcessId(out int pid);
    }

    [ComImport, Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IVolume
    {
        int SetMasterVolume(float level, IntPtr context);
        int GetMasterVolume(out float level);
        int SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, IntPtr context);
        int GetMute([MarshalAs(UnmanagedType.Bool)] out bool mute);
    }

    static void ReleaseCom(object? obj)
    {
        if (obj != null && Marshal.IsComObject(obj)) Marshal.ReleaseComObject(obj);
    }

    // 1 = playing, 2 = muted; keyed by lower-case process name
    public static Dictionary<string, int> States()
    {
        var found = new Dictionary<string, int>();
        object? devices = null, device = null, made = null, sessions = null;
        try
        {
            devices = new Enumerator();
            ((IDevices)devices).GetDefaultAudioEndpoint(0, 1, out var dev);
            device = dev;
            var iid = typeof(IManager).GUID;
            dev.Activate(ref iid, 23, IntPtr.Zero, out made);
            ((IManager)made).GetSessionEnumerator(out var enumSessions);
            sessions = enumSessions;
            enumSessions.GetCount(out int count);
            for (int i = 0; i < count; i++)
            {
                object? session = null;
                try
                {
                    enumSessions.GetSession(i, out session);
                    ((ISession)session).GetProcessId(out int pid);
                    ((ISession)session).GetState(out int state);
                    ((IVolume)session).GetMute(out bool muted);
                    if (!muted && state != 1) continue;
                    try { using var p = Process.GetProcessById(pid); found[p.ProcessName.ToLowerInvariant()] = muted ? 2 : 1; }
                    catch (ArgumentException) { }
                }
                finally { ReleaseCom(session); }
            }
        }
        catch { }
        finally
        {
            ReleaseCom(sessions);
            ReleaseCom(made);
            ReleaseCom(device);
            ReleaseCom(devices);
        }
        return found;
    }

    public static void ToggleMute(string app)
    {
        object? devices = null, device = null, made = null, sessions = null;
        try
        {
            devices = new Enumerator();
            ((IDevices)devices).GetDefaultAudioEndpoint(0, 1, out var dev);
            device = dev;
            var iid = typeof(IManager).GUID;
            dev.Activate(ref iid, 23, IntPtr.Zero, out made);
            ((IManager)made).GetSessionEnumerator(out var enumSessions);
            sessions = enumSessions;
            enumSessions.GetCount(out int count);
            bool? mute = null;
            for (int i = 0; i < count; i++)
            {
                object? session = null;
                try
                {
                    enumSessions.GetSession(i, out session);
                    ((ISession)session).GetProcessId(out int pid);
                    try
                    {
                        using var p = Process.GetProcessById(pid);
                        if (!p.ProcessName.Equals(app, StringComparison.OrdinalIgnoreCase)) continue;
                    }
                    catch (ArgumentException) { continue; }
                    var volume = (IVolume)session;
                    if (mute == null) { volume.GetMute(out bool now); mute = !now; }
                    volume.SetMute(mute.Value, IntPtr.Zero);
                }
                finally { ReleaseCom(session); }
            }
        }
        catch { } // no audio device
        finally
        {
            ReleaseCom(sessions);
            ReleaseCom(made);
            ReleaseCom(device);
            ReleaseCom(devices);
        }
    }
}
