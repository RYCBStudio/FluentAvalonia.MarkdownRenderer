using System.Drawing;
using System.Windows;
using System.Windows.Media;
using CSharpMath.Rendering.FrontEnd;
using Color = System.Drawing.Color;
using SystemPath = CSharpMath.Rendering.FrontEnd.Path;
using WPen = System.Windows.Media.Pen;
using WBrush = System.Windows.Media.Brush;
using WColor = System.Windows.Media.Color;
using WPoint = System.Windows.Point;
using WRect = System.Windows.Rect;

namespace MarkdownRenderX.Wpf.KaTeX;

/// <summary>
///     CSharpMath 的 <see cref="ICanvas" /> 在 WPF <see cref="DrawingContext" /> 上的实现。
///     全部为原生矢量绘制，不依赖 SkiaSharp 或 WebView。
/// </summary>
internal sealed class WpfMathCanvas : ICanvas
{
    private readonly DrawingContext _dc;
    private readonly Stack<(int Pushed, Color? Color, PaintStyle Style)> _saved = new();
    private int _pushed;

    public WpfMathCanvas(DrawingContext dc, float width, float height)
    {
        _dc = dc;
        Width = width;
        Height = height;
        DefaultColor = Color.Black;
        CurrentColor = null;
        CurrentStyle = PaintStyle.Fill;
    }

    public float Width { get; }

    public float Height { get; }

    public Color DefaultColor { get; set; }

    public Color? CurrentColor { get; set; }

    public PaintStyle CurrentStyle { get; set; }

    public void Save()
    {
        _saved.Push((_pushed, CurrentColor, CurrentStyle));
    }

    public void Restore()
    {
        if (_saved.Count == 0)
        {
            return;
        }

        var state = _saved.Pop();
        while (_pushed > state.Pushed)
        {
            _dc.Pop();
            _pushed--;
        }

        CurrentColor = state.Color;
        CurrentStyle = state.Style;
    }

    public void Scale(float sx, float sy)
    {
        _dc.PushTransform(new ScaleTransform(sx, sy));
        _pushed++;
    }

    public void Translate(float tx, float ty)
    {
        _dc.PushTransform(new TranslateTransform(tx, ty));
        _pushed++;
    }

    public void DrawLine(float x1, float y1, float x2, float y2, float thickness)
    {
        var brush = ResolveBrush(CurrentColor ?? DefaultColor);
        var pen = new WPen(brush, Math.Max(thickness, 0.01f));
        _dc.DrawLine(pen, new WPoint(x1, y1), new WPoint(x2, y2));
    }

    public void FillRect(float x, float y, float width, float height)
    {
        if (width <= 0 || height <= 0)
        {
            return;
        }

        var brush = ResolveBrush(CurrentColor ?? DefaultColor);
        _dc.DrawRectangle(brush, null, new WRect(x, y, width, height));
    }

    public void StrokeRect(float x, float y, float width, float height)
    {
        if (width <= 0 || height <= 0)
        {
            return;
        }

        var brush = ResolveBrush(CurrentColor ?? DefaultColor);
        var pen = new WPen(brush, 1);
        _dc.DrawRectangle(null, pen, new WRect(x, y, width, height));
    }

    public SystemPath StartNewPath() => new WpfMathPath(this, _dc);

    internal DrawingContext DrawingContext => _dc;

    internal static WBrush ResolveBrush(Color color)
    {
        var brush = new SolidColorBrush(WColor.FromArgb(color.A, color.R, color.G, color.B));
        brush.Freeze();
        return brush;
    }
}

/// <summary>
///     CSharpMath 的矢量轮廓路径在 WPF <see cref="PathGeometry" /> 上的实现。
/// </summary>
internal sealed class WpfMathPath : SystemPath
{
    private readonly WpfMathCanvas _canvas;
    private readonly DrawingContext _dc;
    private readonly PathGeometry _geometry = new();
    private PathFigure? _figure;

    public WpfMathPath(WpfMathCanvas canvas, DrawingContext dc)
    {
        _canvas = canvas;
        _dc = dc;
    }

    public override Color? Foreground { get; set; }

    public override void MoveTo(float x, float y)
    {
        _figure = new PathFigure
        {
            StartPoint = new WPoint(x, y),
            IsFilled = _canvas.CurrentStyle == PaintStyle.Fill,
            IsClosed = false
        };
        _geometry.Figures.Add(_figure);
    }

    public override void LineTo(float x, float y)
    {
        _figure?.Segments.Add(new LineSegment(new WPoint(x, y), true));
    }

    public override void Curve3(float x1, float y1, float x2, float y2)
    {
        _figure?.Segments.Add(new QuadraticBezierSegment(
            new WPoint(x1, y1), new WPoint(x2, y2), true));
    }

    public override void Curve4(float x1, float y1, float x2, float y2, float x3, float y3)
    {
        _figure?.Segments.Add(new BezierSegment(
            new WPoint(x1, y1), new WPoint(x2, y2), new WPoint(x3, y3), true));
    }

    public override void CloseContour()
    {
        if (_figure != null)
        {
            _figure.IsClosed = true;
        }
    }

    public override void Dispose()
    {
        _geometry.Freeze();
        if (_geometry.Figures.Count == 0)
        {
            return;
        }

        var color = Foreground ?? _canvas.CurrentColor ?? _canvas.DefaultColor;
        var brush = WpfMathCanvas.ResolveBrush(color);
        if (_canvas.CurrentStyle == PaintStyle.Stroke)
        {
            _dc.DrawGeometry(null, new WPen(brush, 1), _geometry);
        }
        else
        {
            _dc.DrawGeometry(brush, null, _geometry);
        }
    }
}
