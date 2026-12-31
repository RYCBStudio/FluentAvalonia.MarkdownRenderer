using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using MarkdownRenderX.Wpf.Helper;

namespace MarkdownRenderX.Wpf.Controls.MarkdownRender;

/// <summary>
///     Markdown 链接控件。
///     <para>
///         使用主题强调色（<c>MdAccentTextFillColor*</c>，见主题字典），
///         并在按下 / 悬停时播放「下划线从左向右迅速划过」的动画。
///     </para>
/// </summary>
public class MarkdownLink : Panel
{
    private readonly Border _underline;
    private UIElement? _linkContent;
    private bool _isPointerOver;
    private bool _isPressed;

    public MarkdownLink()
    {
        // 透明背景保证整个区域可命中
        Background = Brushes.Transparent;
        Cursor = Cursors.Hand;

        _underline = new Border
        {
            Height = 1,
            Width = 0,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Bottom
        };
        MarkdownClass.ApplyStyle(_underline, "MdLinkUnderline");
        Children.Add(_underline);

        // 文本前景色继承给内部行内元素
        SetResourceReference(TextElement.ForegroundProperty, "MdAccentTextFillColorPrimaryBrush");
    }

    #region Properties

    /// <summary>链接目标地址</summary>
    public string? Url { get; set; }

    /// <summary>链接正文内容（文本控件）</summary>
    public UIElement? LinkContent
    {
        get => _linkContent;
        set
        {
            if (_linkContent != null)
            {
                Children.Remove(_linkContent);
            }

            _linkContent = value;
            if (value != null)
            {
                Children.Insert(0, value);
            }
        }
    }

    #endregion

    #region Overrides

    protected override Size MeasureOverride(Size availableSize)
    {
        var desired = new Size();
        foreach (UIElement child in Children)
        {
            child.Measure(availableSize);
            desired = new Size(
                Math.Max(desired.Width, child.DesiredSize.Width),
                Math.Max(desired.Height, child.DesiredSize.Height));
        }

        return desired;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        foreach (UIElement child in Children)
        {
            child.Arrange(new Rect(finalSize));
        }

        return finalSize;
    }

    protected override void OnMouseEnter(MouseEventArgs e)
    {
        base.OnMouseEnter(e);
        _isPointerOver = true;
        UpdateUnderlineHeight();
        AnimateUnderline(Math.Max(ActualWidth, DesiredSize.Width));
    }

    protected override void OnMouseLeave(MouseEventArgs e)
    {
        base.OnMouseLeave(e);
        _isPointerOver = false;

        if (!_isPressed)
        {
            AnimateUnderline(0);
        }
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        _isPressed = true;
        CaptureMouse();

        // 确保按下时下划线可见（例如触摸设备等无 hover 场景）
        UpdateUnderlineHeight();
        AnimateUnderline(Math.Max(ActualWidth, DesiredSize.Width));
        e.Handled = true;
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        if (!_isPressed)
        {
            return;
        }

        _isPressed = false;
        ReleaseMouseCapture();

        if (!_isPointerOver)
        {
            AnimateUnderline(0);
        }

        if (!string.IsNullOrEmpty(Url))
        {
            UrlHelper.OpenUrl(Url);
        }

        e.Handled = true;
    }

    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);
        ResetPressedState();
    }

    #endregion

    #region Private Methods

    private void UpdateUnderlineHeight()
    {
        // 下划线粗细随字号自适应
        var fontSize = GetValue(TextElement.FontSizeProperty) is double size ? size : 14d;
        _underline.Height = Math.Max(1.0, fontSize / 12.0);
    }

    private void ResetPressedState()
    {
        if (!_isPressed)
        {
            return;
        }

        _isPressed = false;

        // 捕获丢失（如窗口失焦）后，仅在仍悬停时保留下划线
        if (!_isPointerOver)
        {
            AnimateUnderline(0);
        }
    }

    /// <summary>下划线宽度从当前值过渡到目标值（0.25s，缓出），形成「划过」效果</summary>
    private void AnimateUnderline(double target)
    {
        var animation = new DoubleAnimation
        {
            To = target,
            Duration = new Duration(TimeSpan.FromMilliseconds(250)),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };

        _underline.BeginAnimation(WidthProperty, animation);
    }

    #endregion
}
