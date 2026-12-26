using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Media3D;
using Path = System.Windows.Shapes.Path;

namespace StageSidebar;

struct Spring
{
    public double X, V, T;
    public bool Step(double dt, double w, double damping)
    {
        for (double left = dt; left > 0; left -= 0.004)
        {
            double h = Math.Min(left, 0.004);
            V += (w * w * (T - X) - 2 * damping * w * V) * h;
            X += V * h;
        }
        if (Math.Abs(T - X) > 0.002 || Math.Abs(V) > 0.02) return false;
        (X, V) = (T, 0);
        return true;
    }
}

// A window picture in perspective, like Stage Manager: soft shadow, rounded corners, glass edge
sealed class CardVisual : Canvas
{
    const int C = 30, R = 8;
    readonly Viewport3D _view = new();
    readonly OrthographicCamera _camera = new() { LookDirection = new(0, 0, -1), UpDirection = new(0, 1, 0) };
    readonly List<(MeshGeometry3D Mesh, DiffuseMaterial Paint)> _meshes = new();
    readonly Path[] _shadow = new Path[4];
    readonly Path _shade = new(), _edge = new() { StrokeThickness = 1 };
    public Point BottomLeft;

    public CardVisual()
    {
        IsHitTestVisible = false;
        for (int i = 0; i < 4; i++) Children.Add(_shadow[i] = new Path { Fill = new SolidColorBrush(Color.FromArgb(22, 0, 0, 0)) });
        var scene = new Model3DGroup();
        scene.Children.Add(new AmbientLight(Colors.White));
        var uv = new PointCollection(); var tri = new Int32Collection();
        for (int c = 0; c <= C; c++)
            for (int r = 0; r <= R; r++)
            {
                uv.Add(new Point());
                if (c == C || r == R) continue;
                int a = c * (R + 1) + r, b = a + R + 1;
                foreach (int v in new[] { a, a + 1, b, b, a + 1, b + 1 }) tri.Add(v);
            }
        for (int k = 2; k >= 0; k--) // two layers behind for groups, then the front
        {
            var mesh = new MeshGeometry3D { TriangleIndices = tri, TextureCoordinates = uv.Clone() };
            var paint = new DiffuseMaterial();
            scene.Children.Add(new GeometryModel3D(mesh, paint));
            _meshes.Add((mesh, paint));
        }
        _view.Camera = _camera;
        _view.Children.Add(new ModelVisual3D { Content = scene });
        Children.Add(_view);
        _shade.Fill = new LinearGradientBrush(Color.FromArgb(0, 0, 0, 0), Color.FromArgb(70, 0, 0, 0), 0);
        Children.Add(_shade);
        Children.Add(_edge);
    }

    // box is in canvas units; dy is how far the card sits from the middle of the screen
    public void Draw(Rect box, double degrees, double dy, double radius, Brush picture, int layers, Brush? line, double fan)
    {
        const double M = 40;
        double w = box.Width, h = box.Height, a = degrees * Math.PI / 180, d = w * 3;
        if (w < 2 || h < 2) return;
        double W = w + M * 2, H = h + M * 2, r = Math.Min(radius, Math.Min(w, h) / 2);
        SetLeft(this, box.X - M); SetTop(this, box.Y - M);
        _view.Width = W; _view.Height = H;
        _camera.Width = W; _camera.Position = new(W / 2, -H / 2, 100);

        Point Map(double x, double y)
        {
            double u = x - w / 2, s = d / (d + u * Math.Sin(a)), lean = dy * 0.45 * Math.Min(1, Math.Abs(degrees) / 10);
            return new(M + w / 2 + u * Math.Cos(a) * s, M + h / 2 + (y - h / 2 + lean) * s - lean);
        }
        double X(int c) => c <= 8 ? r * (1 - Math.Cos(c * Math.PI / 16))
            : c >= C - 8 ? w - r * (1 - Math.Cos((C - c) * Math.PI / 16))
            : r + (w - 2 * r) * (c - 8) / (C - 16);
        double Inset(double x)
        {
            double e = r - Math.Min(x, w - x);
            return e <= 0 ? 0 : r - Math.Sqrt(Math.Max(0, r * r - e * e));
        }

        var outline = new Point[(C + 1) * 2];
        for (int k = 0; k < _meshes.Count; k++)
        {
            int back = 2 - k;
            var (mesh, paint) = _meshes[k];
            paint.Brush = back > layers ? null : picture;
            paint.Color = back == 0 ? Colors.White : Color.FromRgb(150, 150, 160);
            paint.AmbientColor = paint.Color;
            var points = new Point3DCollection((C + 1) * (R + 1));
            var uv = new PointCollection((C + 1) * (R + 1));
            for (int c = 0; c <= C; c++)
            {
                double x = X(c), t = Inset(x);
                for (int j = 0; j <= R; j++)
                {
                    double y = t + (h - 2 * t) * j / R;
                    var p = Map(x, y);
                    points.Add(new(p.X + back * (-7 + 18 * fan), -(p.Y - back * (6 + 7 * fan)), -back));
                    uv.Add(new(x / w, y / h));
                }
                if (back == 0) { outline[c] = Map(x, t); outline[outline.Length - 1 - c] = Map(x, h - t); }
            }
            mesh.Positions = points; mesh.TextureCoordinates = uv;
        }
        var g = new StreamGeometry();
        using (var o = g.Open()) { o.BeginFigure(outline[0], true, true); o.PolyLineTo(outline[1..], true, true); }
        g.Freeze();
        for (int i = 0; i < 4; i++)
        {
            _shadow[i].Data = g;
            double s = 1 + (i + 1) * 0.018;
            _shadow[i].RenderTransform = new MatrixTransform(s, 0, 0, s, (1 - s) * W / 2, (1 - s) * H / 2 + 3 + i);
        }
        _shade.Data = _edge.Data = g;
        _shade.RenderTransform = new ScaleTransform(1, 1);
        _edge.Stroke = line ?? new SolidColorBrush(Color.FromArgb(55, 255, 255, 255));
        _edge.StrokeThickness = line == null ? 1 : 2;
        BottomLeft = new(box.X - M + Map(0, h).X, box.Y - M + Map(0, h).Y);
    }
}

public partial class MainWindow
{
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern uint PrivateExtractIcons(string file, int index, int cx, int cy, IntPtr[] icons, IntPtr ids, uint count, uint flags);
    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr icon);

    // the program's large icon; null lets the caller keep the window's own icon
    static ImageSource? SharpIcon(IntPtr h)
    {
        var exe = ExeOf(h);
        if (exe == "" || exe.EndsWith("ApplicationFrameHost.exe", StringComparison.OrdinalIgnoreCase)) return null;
        var one = new IntPtr[1];
        if (PrivateExtractIcons(exe, 0, 128, 128, one, IntPtr.Zero, 1, 0) != 1 || one[0] == IntPtr.Zero) return null;
        var image = System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(one[0], Int32Rect.Empty, System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions());
        DestroyIcon(one[0]);
        return image;
    }

    // shown for a minimised window that was never photographed
    static Brush Placeholder(ImageSource? icon)
    {
        var g = new DrawingGroup();
        g.Children.Add(new GeometryDrawing(new LinearGradientBrush(Color.FromRgb(52, 64, 82), Color.FromRgb(22, 30, 42), 60), null, new RectangleGeometry(new Rect(0, 0, 320, 200))));
        if (icon != null) g.Children.Add(new ImageDrawing(icon, new Rect(120, 60, 80, 80)));
        return new DrawingBrush(g);
    }

    TimeSpan _frame;
    DateTime _toggled;
    bool _wasShown;

    void Animate()
    {
        if (_animating) return;
        _animating = true;
        _frame = TimeSpan.Zero;
        CompositionTarget.Rendering += Step;
    }

    void Step(object? sender, EventArgs e)
    {
        var time = ((RenderingEventArgs)e).RenderingTime;
        if (time == _frame) return;
        double dt = _frame == TimeSpan.Zero ? 1.0 / 60 : Math.Min(0.05, (time - _frame).TotalSeconds);
        _frame = time;
        if (!Draw(dt)) return;
        _animating = false;
        CompositionTarget.Rendering -= Step;
    }

    // moves every spring one frame and draws; true when everything is still
    bool Draw(double dt)
    {
        if (_shown != _wasShown) { _wasShown = _shown; _toggled = DateTime.Now; }
        bool vertical = L.Side is Side.Left or Side.Right, done = true;
        double speed = 4200 / Math.Max(50, _s.AnimMs), away = (L.Side is Side.Left or Side.Top ? -1 : 1) * ((vertical ? Width : Height) + L.Margin);
        double since = (DateTime.Now - _toggled).TotalMilliseconds;
        int i = 0;
        foreach (var it in _ordered)
        {
            // while hidden, the cards nearest the mouse lean out the most, like a wave
            double from = ((vertical ? it.Home.Y + it.Home.Height / 2 : it.Home.X + it.Home.Width / 2) - _along) / 230;
            if (since >= i++ * 35 || _near > 0) it.In.T = _shown ? 1 : _near * (0.4 + 0.6 * Math.Exp(-from * from)); else done = false;
            bool over = it.Frame.IsMouseOver || it.Label.IsMouseOver || _drag == it || _target == it;
            if (_drag != it) done &= it.Dx.Step(dt, 18, 0.75) & it.Dy.Step(dt, 18, 0.75);
            it.Hover.T = over ? 1 : 0;
            it.Press.T = over && Mouse.LeftButton == MouseButtonState.Pressed ? 1 : 0;
            done &= it.In.Step(dt, speed, _shown ? 0.82 : 1) & it.Hover.Step(dt, 20, 0.68) & it.Press.Step(dt, 35, 0.8)
                  & it.Pos.Step(dt, 17, 0.8) & it.Born.Step(dt, 15, 0.7);

            var box = it.Home;
            if (vertical) box.Y += it.Pos.X - it.Pos.T; else box.X += it.Pos.X - it.Pos.T;
            double slide = (1 - it.In.X) * away;
            if (vertical) box.X += slide; else box.Y += slide;
            Place(it.Frame, box);

            double grow = (1 + it.Hover.X * L.HoverZoom * 0.012 - it.Press.X * 0.06) * (0.6 + 0.4 * it.Born.X);
            var big = box;
            big.Offset(it.Dx.X, it.Dy.X);
            Panel.SetZIndex(it.Card, _drag == it ? 1 : 0);
            big.Inflate(box.Width * (grow - 1) / 2, box.Height * (grow - 1) / 2);
            double angle = vertical ? (L.Side == Side.Left ? L.Tilt : -L.Tilt) * (1 - it.Hover.X * 0.85) : 0;
            double dy = vertical ? _base.Y + box.Y + box.Height / 2 - Work.Top - Work.Height / 2 : 0;
            it.Card.Draw(big, angle, dy, L.Corner, it.Bmp == null ? it.Empty : it.Picture, it.Layers, it.Tint ?? (over ? _accent : null), it.Hover.X);
            it.Card.Opacity = Math.Clamp(it.In.X * (_shown ? 1 : 1.5) * it.Born.X, 0, 1) * L.CardOpacity;

            double size = L.IconSize * (1 + it.Hover.X * 0.12);
            var at = it.Card.BottomLeft;
            Place(it.Badge, new Rect(Math.Max(1 + slide * (vertical ? 1 : 0), at.X - size * 0.24), at.Y - size * 0.78, size, size));
            it.Badge.Opacity = it.Card.Opacity;
            it.Audio.Visibility = it.Audio.Tag is int and > 0 ? Visibility.Visible : Visibility.Collapsed;
            Place(it.Audio, new Rect(big.Right - 22, big.Top + 2, 20, 20));
            Panel.SetZIndex(it.Audio, 3);
            if (it.Label.Visibility == Visibility.Visible)
                Place(it.Label, new Rect(box.X, box.Bottom + 4, box.Width, LabelH));
        }
        var gear = _gearHome;
        _gearIn.T = _shown ? 1 : _near;
        done &= _gearIn.Step(dt, speed, 0.85);
        if (vertical) gear.X += (1 - _gearIn.X) * away; else gear.Y += (1 - _gearIn.X) * away;
        Place(_gear, gear);
        return done;
    }

    Rect _gearHome;
    Spring _gearIn = new() { X = 1, T = 1 };

    void Arrange()
    {
        if (_self == IntPtr.Zero) return;
        _look = null;
        var active = Native.GetForegroundWindow();
        var current = _items.FirstOrDefault(i => i.Hwnd == active);
        if (current != null) _lastUsed[current.App] = active;

        IEnumerable<Item> shown = _items;
        if (_s.GroupByApp)
            shown = _items.GroupBy(i => i.App)
                .Select(g => g.FirstOrDefault(i => i.Hwnd == _lastUsed.GetValueOrDefault(g.Key)) ?? g.First());
        if (_s.HideActive) shown = shown.Where(i => i.Hwnd != active);
        _ordered = Sorted(shown, active);
        _extra = shown.Except(_ordered).ToList();
        ((TextBlock)_gear.Child).Text = _extra.Count > 0 ? $"+{_extra.Count}" : "⚙";

        const double Pop = 24;
        var wa = Work;
        bool vertical = L.Side is Side.Left or Side.Right;
        double titleH = L.Titles ? LabelH + 4 : 0, length = vertical ? wa.Height : wa.Width, cw = L.CardWidth;
        int n = _ordered.Count;
        double per = vertical ? cw * 0.66 + titleH : cw, room = length - GearSize - (L.Spacing + 6) * (n + 2);
        if (n > 0 && per * n > room) cw *= Math.Max(0.35, room / (per * n));
        double boxH = cw * 0.62, tileH = boxH + titleH;
        double step = (vertical ? tileH : cw) + L.Spacing + 6;
        double total = step * n + GearSize;
        double offset = Math.Max(0, L.Align switch { Align.Start => Gap, Align.End => length - total - Gap, _ => (length - total) / 2 });
        double thick = (vertical ? cw : tileH) + Pop * 2;
        Width = vertical ? thick : wa.Width;
        Height = vertical ? wa.Height : thick;
        _base.X = L.Side == Side.Right ? wa.Right - thick - L.Margin : wa.Left + (vertical ? L.Margin : 0);
        _base.Y = L.Side == Side.Bottom ? wa.Bottom - thick - L.Margin : wa.Top + (vertical ? 0 : L.Margin);
        Left = _base.X; Top = _base.Y;
        _gear.Visibility = _s.ShowGear || _extra.Count > 0 ? Visibility.Visible : Visibility.Collapsed;

        foreach (var it in _items.Except(_ordered))
            { it.Card.Visibility = it.Frame.Visibility = it.Label.Visibility = it.Badge.Visibility = it.Audio.Visibility = Visibility.Collapsed; it.Audio.Tag = null; }

        _rest = Rect.Empty;
        foreach (var it in _ordered)
        {
            double ar = it.Bmp == null ? 1.6 : (double)it.Bmp.PixelWidth / it.Bmp.PixelHeight;
            double bw = Math.Min(cw, boxH * ar), bh = bw / ar;
            it.Home = new Rect(Pop + (vertical ? 0 : offset) + (cw - bw) / 2, (vertical ? offset : Pop) + (boxH - bh) / 2, bw, bh);
            var tile = new Rect(vertical ? Pop : offset, vertical ? offset : Pop, cw, tileH);
            _rest.Union(tile);
            double along = vertical ? offset : offset;
            bool fresh = it.Card.Visibility != Visibility.Visible || !Root.Children.Contains(it.Card);
            it.Pos.T = along;
            if (fresh) { it.Pos.X = along; it.Born = new Spring { T = 1 }; }
            offset += step;

            it.Card.Visibility = it.Frame.Visibility = Visibility.Visible;
            if (!Root.Children.Contains(it.Card)) Root.Children.Add(it.Card);
            var style = StyleOf(it.Hwnd);
            var group = StageOf(it.Hwnd);
            int same = group?.Count(v => _items.Any(i => i.Hwnd == v)) ?? (_s.GroupByApp ? _items.Count(i => i.App == it.App) : 1);
            it.Layers = _s.Stacks ? Math.Clamp(same - 1, 0, 2) : 0;
            it.Tint = string.IsNullOrEmpty(style?.Color) ? null : Paint(style!.Color!);
            it.Label.Visibility = L.Titles || !string.IsNullOrEmpty(style?.Name) ? Visibility.Visible : Visibility.Collapsed;
            it.Title.Text = !string.IsNullOrEmpty(style?.Name) ? "⧉ " + style!.Name : Native.GetTitle(it.Hwnd);
            it.Badge.Visibility = L.ShowIcons ? Visibility.Visible : Visibility.Collapsed;
            if (it.Label.Child is DockPanel row)
                foreach (var small in row.Children.OfType<Image>()) small.Visibility = L.ShowIcons ? Visibility.Collapsed : Visibility.Visible;
            Panel.SetZIndex(it.Badge, 2); Panel.SetZIndex(it.Label, 1);
        }
        _gearHome = new Rect(vertical ? Pop + (cw - GearSize) / 2 : offset, vertical ? offset : Pop + (tileH - GearSize) / 2, GearSize, GearSize);
        Colorize();
        Draw(0);
        Animate();
    }
}
