namespace StageSidebar;

// everything each screen can set on its own; a new screen starts as a copy of the general values
public class ScreenLook
{
    public Side Side { get; set; }
    public Align Align { get; set; }
    public double CardWidth { get; set; }
    public double Margin { get; set; }
    public double Spacing { get; set; }
    public double Tilt { get; set; }
    public double Corner { get; set; }
    public double CardOpacity { get; set; }
    public double HoverZoom { get; set; }
    public double IconSize { get; set; }
    public double MaxCards { get; set; }
    public bool Titles { get; set; }
    public bool ShowIcons { get; set; }
    public bool AutoHide { get; set; }
    public bool SmartHide { get; set; }
    public double HideDelayMs { get; set; }
    public bool ProximityReveal { get; set; }
    public double Reach { get; set; } = 220;
    public double Depth { get; set; } = 0.65;
}

public partial class Settings
{
    public Dictionary<string, ScreenLook> Screens { get; set; } = new();

    public ScreenLook LookFor(string screen)
    {
        if (Screens.TryGetValue(screen, out var look)) return look;
        look = new ScreenLook();
        foreach (var p in typeof(ScreenLook).GetProperties())
            if (typeof(Settings).GetProperty(p.Name) is { } general) p.SetValue(look, general.GetValue(this));
        return Screens[screen] = look;
    }
}
