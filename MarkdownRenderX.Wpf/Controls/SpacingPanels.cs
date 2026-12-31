using System.Windows;
using System.Windows.Controls;

namespace MarkdownRenderX.Wpf.Controls;

/// <summary>
///     带 <c>Spacing</c> 的 StackPanel。
///     <para>
///         Avalonia 的 <c>StackPanel.Spacing</c> / <c>WrapPanel.ItemSpacing</c> 在 WPF 没有对应物，
///         这里补一个等价实现，保证移植后间距与原版一致。
///     </para>
/// </summary>
public class StackPanel : System.Windows.Controls.StackPanel
{
    public static readonly DependencyProperty SpacingProperty = DependencyProperty.Register(
        nameof(Spacing), typeof(double), typeof(StackPanel),
        new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.AffectsMeasure));

    /// <summary>相邻子元素之间的间距</summary>
    public double Spacing
    {
        get => (double)GetValue(SpacingProperty);
        set => SetValue(SpacingProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var spacing = Spacing;
        var horizontal = Orientation == Orientation.Horizontal;
        var total = 0d;
        var max = 0d;
        var count = 0;

        foreach (UIElement child in InternalChildren)
        {
            if (child is null)
            {
                continue;
            }

            child.Measure(availableSize);
            var desired = child.DesiredSize;
            total += horizontal ? desired.Width : desired.Height;
            max = Math.Max(max, horizontal ? desired.Height : desired.Width);
            count++;
        }

        if (count > 1)
        {
            total += spacing * (count - 1);
        }

        return horizontal ? new Size(total, max) : new Size(max, total);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var spacing = Spacing;
        var horizontal = Orientation == Orientation.Horizontal;
        var offset = 0d;

        foreach (UIElement child in InternalChildren)
        {
            if (child is null)
            {
                continue;
            }

            var desired = child.DesiredSize;
            if (horizontal)
            {
                var height = Math.Max(desired.Height, finalSize.Height);
                child.Arrange(new Rect(offset, 0, desired.Width, height));
                offset += desired.Width + spacing;
            }
            else
            {
                var width = Math.Max(desired.Width, finalSize.Width);
                child.Arrange(new Rect(0, offset, width, desired.Height));
                offset += desired.Height + spacing;
            }
        }

        return finalSize;
    }
}

/// <summary>
///     兼容 Avalonia <c>WrapPanel.ItemSpacing</c> 的容器。
///     <para>
///         原实现只用它做「前缀 + 内容」的横向排布与列表项的纵向堆叠，不依赖真正的折行，
///         因此这里等价映射到带间距的 <see cref="StackPanel" />，行为与原版一致。
///     </para>
/// </summary>
public class WrapPanel : StackPanel
{
    /// <summary>相邻子元素之间的间距（等价于 Avalonia 的 ItemSpacing）</summary>
    public double ItemSpacing
    {
        get => Spacing;
        set => Spacing = value;
    }
}
