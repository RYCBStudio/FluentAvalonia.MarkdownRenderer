using System.Windows;
using System.Windows.Media;
using CSharpMath.Rendering.FrontEnd;
using System.Drawing;
using Color = System.Drawing.Color;
using Size = System.Windows.Size;
using WBrush = System.Windows.Media.Brush;
using WColor = System.Windows.Media.Color;

namespace MarkdownRenderX.Wpf.KaTeX;

/// <summary>
///     WPF 原生公式控件：把 LaTeX 交给 CSharpMath 排版，再通过
///     <see cref="WpfMathCanvas" /> 绘制到 WPF <see cref="DrawingContext" />。
/// </summary>
public class MathView : FrameworkElement
{
    static MathView()
    {
        // 独立使用（不经过 MarkdownRender）时也保证 MdMathTextColor 等主题键可用
        MarkdownThemeResources.EnsureLoaded();
    }

    public static readonly DependencyProperty LaTeXProperty = DependencyProperty.Register(
        nameof(LaTeX), typeof(string), typeof(MathView),
        new FrameworkPropertyMetadata(string.Empty,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty FontSizeProperty = DependencyProperty.Register(
        nameof(FontSize), typeof(double), typeof(MathView),
        new FrameworkPropertyMetadata(16d,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty TextColorProperty = DependencyProperty.Register(
        nameof(TextColor), typeof(WBrush), typeof(MathView),
        new FrameworkPropertyMetadata(System.Windows.Media.Brushes.Black, FrameworkPropertyMetadataOptions.AffectsRender));

    private Size _desiredSize;
    private bool _hasError;

    public string LaTeX
    {
        get => (string)GetValue(LaTeXProperty);
        set => SetValue(LaTeXProperty, value);
    }

    public double FontSize
    {
        get => (double)GetValue(FontSizeProperty);
        set => SetValue(FontSizeProperty, value);
    }

    public WBrush TextColor
    {
        get => (WBrush)GetValue(TextColorProperty);
        set => SetValue(TextColorProperty, value);
    }

    /// <summary>最近一次排版失败的原因；成功时为 null</summary>
    public string? ErrorMessage { get; private set; }

    protected override Size MeasureOverride(Size availableSize)
    {
        var latex = LaTeX;
        if (string.IsNullOrWhiteSpace(latex))
        {
            ErrorMessage = null;
            _hasError = false;
            _desiredSize = default;
            return _desiredSize;
        }

        try
        {
            var painter = CreatePainter();
            var bounds = painter.Measure(float.NaN);
            ErrorMessage = painter.ErrorMessage;
            _hasError = !string.IsNullOrEmpty(ErrorMessage);
            var width = Math.Max(0, bounds.Width);
            var height = Math.Max(0, bounds.Height);
            _desiredSize = new Size(width, height);
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
            _hasError = true;
            _desiredSize = default;
        }

        return _desiredSize;
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);

        if (string.IsNullOrWhiteSpace(LaTeX) || _desiredSize.Width <= 0 || _desiredSize.Height <= 0)
        {
            return;
        }

        try
        {
            var painter = CreatePainter();
            var canvas = new WpfMathCanvas(
                drawingContext,
                (float)Math.Max(ActualWidth, _desiredSize.Width),
                (float)Math.Max(ActualHeight, _desiredSize.Height))
            {
                DefaultColor = ToDrawingColor(TextColor)
            };
            // 必须用按对齐定位的 Draw 重载：Draw(canvas, x, y) 把 y 当基线，会把分子/上标画到控件外
            painter.Draw(canvas, CSharpMath.Rendering.FrontEnd.TextAlignment.TopLeft);
            if (!_hasError)
            {
                ErrorMessage = painter.ErrorMessage;
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    private WpfMathPainter CreatePainter()
    {
        var painter = new WpfMathPainter();
        painter.LaTeX = LaTeX ?? string.Empty;
        painter.FontSize = (float)Math.Max(1, FontSize);
        painter.TextColor = ToDrawingColor(TextColor);
        painter.ErrorColor = Color.Red;
        painter.ErrorFontSize = (float)Math.Max(8, FontSize * 0.75);
        return painter;
    }

    private static Color ToDrawingColor(WBrush? brush)
    {
        if (brush is SolidColorBrush scb)
        {
            var c = scb.Color;
            return Color.FromArgb(c.A, c.R, c.G, c.B);
        }

        return Color.Black;
    }
}


/// <summary>把 CSharpMath 的 <see cref="MathPainter{TCanvas,TColor}" /> 绑定到 WPF 画布与 <see cref="Color" />。</summary>
internal sealed class WpfMathPainter : MathPainter<WpfMathCanvas, Color>
{
    public override Color WrapColor(Color color) => color;

    public override Color UnwrapColor(Color color) => color;

    public override ICanvas WrapCanvas(WpfMathCanvas canvas) => canvas;
}
