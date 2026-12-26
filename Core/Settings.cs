using System.IO;
using System.Text.Json;
using Microsoft.Win32;

namespace StageSidebar;

public enum Side { Left, Right, Top, Bottom }
public enum Align { Start, Center, End }

public partial class Settings
{
    public Side Side { get; set; } = Side.Left;
    public Align Align { get; set; } = Align.Center;
    public double CardWidth { get; set; } = 180;
    public double Margin { get; set; } = 10;
    public bool AutoHide { get; set; } = true;
    public double HideDelayMs { get; set; } = 600;
    public bool Titles { get; set; }
    public double Tilt { get; set; } = 28;
    public double Corner { get; set; } = 10;
    public double CardOpacity { get; set; } = 1;
    public double HoverZoom { get; set; } = 8;
    public double Spacing { get; set; } = 12;
    public double IconSize { get; set; } = 34;
    public double FontSize { get; set; } = 11;
    public double AnimMs { get; set; } = 280;
    public double RefreshSec { get; set; } = 1.5;
    public bool ShowIcons { get; set; } = true;
    public bool Stacks { get; set; } = true;
    public bool ShowGear { get; set; } = true;
    public bool Preview { get; set; } = true;
    public bool HideIcons { get; set; }
    public List<List<string>> GroupApps { get; set; } = new();
    public bool Recent { get; set; }
    public double MaxCards { get; set; }
    public bool Wheel { get; set; } = true;
    public Dictionary<string, List<Spot>> Spaces { get; set; } = new();
    public bool StageMode { get; set; }
    public double StageWidth { get; set; } = 0.7;
    public double StageHeight { get; set; } = 0.85;
    public bool HideActive { get; set; }
    public string CardColor { get; set; } = "#17212B";
    public string TextColor { get; set; } = "#F1F5F9";
    public string AccentColor { get; set; } = "#2DD4BF";
    public bool ThemeApplied { get; set; }
    public Dictionary<string, GroupStyle> GroupStyles { get; set; } = new();
    public List<List<string>> Rules { get; set; } = new();
    public bool DesktopClears { get; set; } = true;
    public bool HideInGames { get; set; } = true;
    public bool AutoMax { get; set; }
    public double PreviewWidth { get; set; } = 400;
    public bool AutoColor { get; set; } = true;
    public bool Fly { get; set; } = true;
    public bool Live { get; set; } = true;
    public bool ProximityReveal { get; set; }
    public bool AllScreens { get; set; } = true;
    public bool MirrorScreens { get; set; } // every bar lists the windows of all screens
    public bool UseWgc { get; set; } = true;
    public bool PeekMinimized { get; set; }
    public bool V24 { get; set; }
    public bool ListDefaults { get; set; }
    public List<Arrangement> History { get; set; } = new();
    public Dictionary<string, List<string>> SpaceFiles { get; set; } = new();
    public bool Welcomed { get; set; }
    public bool MinimizeOthers { get; set; }
    public bool GroupByApp { get; set; } = true;
    public bool SmartHide { get; set; } = true;
    public List<string> Excluded { get; set; } = new();
    public List<List<long>> Stages { get; set; } = new();
    public List<string> Pinned { get; set; } = new();

    static readonly string FilePath = Path.Combine(AppLog.LogDirectory, "settings.json");

    public static Settings Load()
    {
        var s = Read(FilePath);
        if (s == null)
        {
            try { if (File.Exists(FilePath)) File.Copy(FilePath, FilePath + ".corrupt", true); }
            catch (Exception ex) { AppLog.Error("Settings.BackupCorrupt", ex); }
            s = Read(FilePath + ".bak") ?? new();
        }
        if (!s.ThemeApplied) // the app's own theme, once
        {
            (s.CardColor, s.TextColor, s.AccentColor, s.ThemeApplied) = ("#17212B", "#F1F5F9", "#2DD4BF", true);
        }
        if (!s.ListDefaults) (s.Recent, s.AutoMax, s.ListDefaults) = (true, true, true); // once
        if (!s.V24) (s.AutoMax, s.PeekMinimized, s.V24) = (false, false, true); // show every window
        return s;
    }

    static Settings? Read(string path)
    {
        try { return JsonSerializer.Deserialize<Settings>(File.ReadAllText(path)); }
        catch { return null; }
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            var temp = FilePath + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(this));
            if (File.Exists(FilePath)) File.Replace(temp, FilePath, FilePath + ".bak");
            else File.Move(temp, FilePath);
        }
        catch (Exception ex) { AppLog.Error("Settings.Save", ex); }
    }

    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

    public static bool RunAtStartup
    {
        get { using var k = Registry.CurrentUser.OpenSubKey(RunKey); return k?.GetValue("StageSidebar") != null; }
        set
        {
            using var k = Registry.CurrentUser.CreateSubKey(RunKey);
            if (value) k.SetValue("StageSidebar", $"\"{Environment.ProcessPath}\"");
            else k.DeleteValue("StageSidebar", false);
        }
    }
}
