using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using Path = System.Windows.Shapes.Path;

namespace StageSidebar;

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
