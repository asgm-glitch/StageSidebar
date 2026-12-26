using System.Windows;
using System.Windows.Controls;
using Forms = System.Windows.Forms;

namespace StageSidebar;

public partial class MainWindow
{
    Item? _target;
    double _near; // how far the hidden bar leans out as the mouse approaches

    // the card follows the mouse and the card under it lights up
    void Drag(Item it, System.Windows.Input.MouseEventArgs e)
    {
        if (_drag != it) return;
        var at = e.GetPosition(Root);
        var by = at - _dragStart;
        if (by.Length < 8) return;
        (it.Dx.X, it.Dy.X) = (by.X, by.Y);
        _target = _ordered.FirstOrDefault(o => o != it && o.Home.Contains(at));
        Animate();
    }

    void SoundBadges()
    {
        var states = Sound.States();
        bool changed = false;
        foreach (var it in _items)
        {
            var state = states.GetValueOrDefault(it.App.ToLowerInvariant());
            if (it.Audio.Tag is int old && old == state && it.Audio.Child != null) continue;
            if (it.Audio.Tag == null && state == 0) continue;
            it.Audio.Tag = state;
            changed = true;
            it.Audio.Child = new TextBlock { Text = state == 2 ? "\uE74F" : "\uE767", FontFamily = new("Segoe MDL2 Assets"), FontSize = 11, Foreground = System.Windows.Media.Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        }
        if (changed) Animate();
    }

    Forms.ToolStripMenuItem SpacesMenu()
    {
        var menu = new Forms.ToolStripMenuItem("مساحات العمل");
        menu.DropDownItems.Add("...");
        menu.DropDownOpening += (_, _) =>
        {
            menu.DropDownItems.Clear();
            menu.DropDownItems.Add("مساحة جديدة...", null, (_, _) => NewSpace());
            foreach (var name in new[] { "شغل", "مذاكرة" }.Union(_s.Spaces.Keys))
            {
                var space = new Forms.ToolStripMenuItem(name);
                space.DropDownItems.Add("افتح", null, (_, _) => OpenSpace(name));
                space.DropDownItems.Add("احفظ النوافذ المفتوحة", null, (_, _) => SaveSpace(name));
                space.DropDownItems.Add("اختار ملفات تتفتح معاها...", null, (_, _) => AddFiles(name));
                space.DropDownItems.Add("إعادة تسمية...", null, (_, _) =>
                {
                    var to = Ask("الاسم الجديد");
                    if (to == null || _s.Spaces.ContainsKey(to) || !_s.Spaces.Remove(name, out var spots)) return;
                    _s.Spaces[to] = spots;
                    if (_s.SpaceFiles.Remove(name, out var files)) _s.SpaceFiles[to] = files;
                    _s.Save();
                });
                space.DropDownItems.Add("مسح", null, (_, _) => { _s.Spaces.Remove(name); _s.SpaceFiles.Remove(name); _s.Save(); });
                menu.DropDownItems.Add(space);
            }
        };
        return menu;
    }

    // a small map of where the windows were
    static System.Drawing.Bitmap Sketch(List<Spot> spots)
    {
        var screen = Forms.SystemInformation.VirtualScreen;
        var map = new System.Drawing.Bitmap(96, 54);
        using var g = System.Drawing.Graphics.FromImage(map);
        g.Clear(System.Drawing.Color.FromArgb(23, 33, 43));
        if (screen.Width <= 0 || screen.Height <= 0) return map;
        foreach (var p in spots)
        {
            var r = new System.Drawing.Rectangle((p.X - screen.X) * 96 / screen.Width, (p.Y - screen.Y) * 54 / screen.Height, p.W * 96 / screen.Width, p.H * 54 / screen.Height);
            g.FillRectangle(System.Drawing.Brushes.SteelBlue, r);
            g.DrawRectangle(System.Drawing.Pens.White, r);
        }
        return map;
    }
}
