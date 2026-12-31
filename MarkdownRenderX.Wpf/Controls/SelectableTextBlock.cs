using System.Collections;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using MarkdownRenderX.Wpf.Controls.MarkdownRender;

namespace MarkdownRenderX.Wpf.Controls;

/// <summary>
///     行内元素集合。
///     <para>
///         Avalonia 允许把 <c>Control</c> 直接加进 <c>InlineCollection</c>（隐式包成
///         <c>InlineUIContainer</c>），WPF 必须显式包装，因此这里用一层外观：
///         既能 <c>Add(Inline)</c>，也能 <c>Add(UIElement)</c>，最终在渲染前统一落地。
///     </para>
/// </summary>
public sealed class MdInlineCollection : IList<object>
{
    private readonly List<object> _items = new();
    private readonly Action? _changed;

    internal MdInlineCollection(Action? changed = null) => _changed = changed;

    public int Count => _items.Count;

    public bool IsReadOnly => false;

    public object this[int index]
    {
        get => _items[index];
        set
        {
            _items[index] = value;
            _changed?.Invoke();
        }
    }

    public void Add(object item)
    {
        _items.Add(item);
        _changed?.Invoke();
    }

    public void AddRange(IEnumerable<object> items)
    {
        _items.AddRange(items);
        _changed?.Invoke();
    }

    public void Clear()
    {
        _items.Clear();
        _changed?.Invoke();
    }

    public bool Contains(object item) => _items.Contains(item);

    public void CopyTo(object[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);

    public IEnumerator<object> GetEnumerator() => _items.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => _items.GetEnumerator();

    public int IndexOf(object item) => _items.IndexOf(item);

    public void Insert(int index, object item)
    {
        _items.Insert(index, item);
        _changed?.Invoke();
    }

    public bool Remove(object item)
    {
        var removed = _items.Remove(item);
        if (removed)
        {
            _changed?.Invoke();
        }

        return removed;
    }

    public void RemoveAt(int index)
    {
        _items.RemoveAt(index);
        _changed?.Invoke();
    }
}

/// <summary>
///     可选中的文本块。
///     <para>
///         对应 Avalonia 的 <c>SelectableTextBlock</c>：支持行内元素（Run / Span / Bold …）、
///         自动换行、按内容自动撑高，并且文本可被鼠标选中、复制。
///         WPF 的 <c>TextBlock</c> 不可选中，因此这里以只读 <see cref="RichTextBox" /> 承载。
///     </para>
/// </summary>
public class SelectableTextBlock : ContentControl
{
    private readonly RichTextBox _editor;
    private readonly Paragraph _paragraph;
    private bool _dirty = true;

    public SelectableTextBlock()
    {
        _paragraph = new Paragraph { Margin = new Thickness(0) };
        var document = new FlowDocument { PagePadding = new Thickness(0) };
        document.Blocks.Add(_paragraph);

        _editor = new RichTextBox
        {
            IsReadOnly = true,
            BorderThickness = new Thickness(0),
            Background = Brushes.Transparent,
            Padding = new Thickness(0),
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            IsTabStop = false,
            Focusable = true,
            Document = document
        };

        // 让 RichTextBox 跟随外层控件继承来的前景色与字体设置
        // （ContentControl 的属性不会自动穿透到内部的内容控件）
        _editor.SetBinding(TextElement.ForegroundProperty,
            new System.Windows.Data.Binding(nameof(Foreground)) { Source = this });
        _editor.SetBinding(TextElement.FontFamilyProperty,
            new System.Windows.Data.Binding(nameof(FontFamily)) { Source = this });
        _editor.SetBinding(TextElement.FontSizeProperty,
            new System.Windows.Data.Binding(nameof(FontSize)) { Source = this });
        _editor.SetBinding(TextElement.FontWeightProperty,
            new System.Windows.Data.Binding(nameof(FontWeight)) { Source = this });
        _editor.SetBinding(TextElement.FontStyleProperty,
            new System.Windows.Data.Binding(nameof(FontStyle)) { Source = this });

        Content = _editor;
        Inlines = new MdInlineCollection(MarkDirty);
        Classes = new ClassList(cls => MarkdownClass.ApplyStyle(this, cls));
        HorizontalContentAlignment = HorizontalAlignment.Stretch;
        VerticalContentAlignment = VerticalAlignment.Top;
    }

    /// <summary>行内元素集合（可加入 Inline 或 UIElement）</summary>
    public MdInlineCollection Inlines { get; }

    /// <summary>纯文本内容；设置后等价于单个 Run</summary>
    public string Text
    {
        get => _paragraph.Inlines.Count == 0
            ? string.Empty
            : new TextRange(_paragraph.ContentStart, _paragraph.ContentEnd).Text;
        set
        {
            Inlines.Clear();
            Inlines.Add(new Run(value ?? string.Empty));
            MarkDirty();
        }
    }

    public static readonly DependencyProperty TextWrappingProperty = DependencyProperty.Register(
        nameof(TextWrapping), typeof(TextWrapping), typeof(SelectableTextBlock),
        new PropertyMetadata(TextWrapping.Wrap, OnTextWrappingChanged));

    public static readonly DependencyProperty TextAlignmentProperty = DependencyProperty.Register(
        nameof(TextAlignment), typeof(TextAlignment), typeof(SelectableTextBlock),
        new PropertyMetadata(TextAlignment.Left, OnTextAlignmentChanged));

    public static readonly DependencyProperty LineHeightProperty = DependencyProperty.Register(
        nameof(LineHeight), typeof(double), typeof(SelectableTextBlock),
        new PropertyMetadata(double.NaN, OnLineHeightChanged));

    /// <summary>文本换行方式（NoWrap 时按内容宽度单行排布）</summary>
    public TextWrapping TextWrapping
    {
        get => (TextWrapping)GetValue(TextWrappingProperty);
        set => SetValue(TextWrappingProperty, value);
    }

    /// <summary>行高（NaN 表示由字体自动决定）</summary>
    public double LineHeight
    {
        get => (double)GetValue(LineHeightProperty);
        set => SetValue(LineHeightProperty, value);
    }

    private static void OnTextWrappingChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is SelectableTextBlock block)
        {
            block._editor.Document.PageWidth = (TextWrapping)e.NewValue == TextWrapping.NoWrap
                ? double.PositiveInfinity
                : double.NaN;
            block.MarkDirty();
        }
    }

    private static void OnTextAlignmentChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is SelectableTextBlock block)
        {
            block._paragraph.TextAlignment = (TextAlignment)e.NewValue;
            block._editor.Document.TextAlignment = (TextAlignment)e.NewValue;
        }
    }

    private static void OnLineHeightChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is SelectableTextBlock block)
        {
            block._paragraph.LineHeight = (double)e.NewValue;
        }
    }

    /// <summary>文本对齐方式</summary>
    public TextAlignment TextAlignment
    {
        get => (TextAlignment)GetValue(TextAlignmentProperty);
        set => SetValue(TextAlignmentProperty, value);
    }

    /// <summary>
    ///     兼容 Avalonia 写法的类名集合（<c>Classes = { "markdown" }</c>）。
    ///     WPF 没有类选择器，样式通过 <see cref="MarkdownClass" /> 按资源键套用；
    ///     这里在类名加入时立即套用对应 <c>Style</c>。
    /// </summary>
    public IList<string> Classes { get; }

    private sealed class ClassList : IList<string>
    {
        private readonly List<string> _inner = new();
        private readonly Action<string> _onAdd;

        public ClassList(Action<string> onAdd) => _onAdd = onAdd;

        public string this[int index]
        {
            get => _inner[index];
            set => _inner[index] = value;
        }

        public int Count => _inner.Count;

        public bool IsReadOnly => false;

        public void Add(string item)
        {
            _inner.Add(item);
            _onAdd(item);
        }

        public void Clear() => _inner.Clear();

        public bool Contains(string item) => _inner.Contains(item);

        public void CopyTo(string[] array, int arrayIndex) => _inner.CopyTo(array, arrayIndex);

        public IEnumerator<string> GetEnumerator() => _inner.GetEnumerator();

        public int IndexOf(string item) => _inner.IndexOf(item);

        public void Insert(int index, string item)
        {
            _inner.Insert(index, item);
            _onAdd(item);
        }

        public bool Remove(string item) => _inner.Remove(item);

        public void RemoveAt(int index) => _inner.RemoveAt(index);

        IEnumerator IEnumerable.GetEnumerator() => _inner.GetEnumerator();
    }

    private void MarkDirty() => _dirty = true;

    /// <summary>把集合里的元素落地到真实 InlineCollection</summary>
    private void Flush()
    {
        if (!_dirty)
        {
            return;
        }

        _dirty = false;
        _paragraph.Inlines.Clear();

        foreach (var item in Inlines)
        {
            switch (item)
            {
                case Inline inline:
                    _paragraph.Inlines.Add(inline);
                    break;
                case UIElement element:
                {
                    // InlineUIContainer 子元素默认 Stretch 会撑满整行导致后续文本被迫换行，
                    // Avalonia 的 InlineUI 语义是「内容宽度参与行内排版」，这里改为左上对齐。
                    if (element is FrameworkElement fe && fe.HorizontalAlignment == HorizontalAlignment.Stretch)
                    {
                        fe.HorizontalAlignment = HorizontalAlignment.Left;
                    }

                    _paragraph.Inlines.Add(new InlineUIContainer(element));
                    break;
                }
                case null:
                    break;
                default:
                    _paragraph.Inlines.Add(new Run(item.ToString() ?? string.Empty));
                    break;
            }
        }
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        Flush();

        // WPF 的 RichTextBox 无论内容长短，DesiredSize.Width 总是等于约束宽度
        //（无限宽时退化为 10px）。直接用它会导致：
        //   1. 放进 Grid Auto 列 / 水平 StackPanel 时宽度塌缩，文字被挤成一字一行；
        //   2. 作为 InlineUIContainer 子元素时被撑满整行，强制换行。
        // 因此这里先按内容估算自然宽度：
        //   - 无限宽：以自然宽度为约束测量，并报告自然宽度；
        //   - 有限宽：仍以真实可用宽度测量（让 FlowDocument 按最终宽度排版），
        //     但把 DesiredSize.Width 收敛为 min(自然宽度, 可用宽度)。
        var natural = MeasureNaturalWidth();
        if (natural <= 0)
        {
            return base.MeasureOverride(availableSize);
        }

        // +16 吸收 FormattedText 测量与 RichTextBox 排版之间的留白/舍入差，避免临界换行
        var naturalWidth = natural + 16;

        if (double.IsInfinity(availableSize.Width))
        {
            var constrained = base.MeasureOverride(new Size(naturalWidth, availableSize.Height));
            return new Size(naturalWidth, constrained.Height);
        }

        var measured = base.MeasureOverride(availableSize);
        return new Size(Math.Min(naturalWidth, availableSize.Width), measured.Height);
    }

    /// <summary>
    ///     估算段落内容的自然宽度：文本用 FormattedText 量，行内控件用其 DesiredSize。
    /// </summary>
    private double MeasureNaturalWidth()
    {
        var maxWidth = 0.0;
        var lineWidth = 0.0;

        void Visit(InlineCollection inlines)
        {
            foreach (var inline in inlines)
            {
                switch (inline)
                {
                    case Run run:
                        lineWidth += MeasureTextWidth(run);
                        break;
                    case LineBreak:
                        maxWidth = Math.Max(maxWidth, lineWidth);
                        lineWidth = 0;
                        break;
                    case Span span:
                        Visit(span.Inlines);
                        break;
                    case InlineUIContainer { Child: UIElement child }:
                        child.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                        lineWidth += child.DesiredSize.Width;
                        break;
                }
            }
        }

        Visit(_paragraph.Inlines);
        maxWidth = Math.Max(maxWidth, lineWidth);
        return maxWidth;
    }

    private double MeasureTextWidth(Run run)
    {
        var text = run.Text;
        if (string.IsNullOrEmpty(text))
        {
            return 0;
        }

        var family = run.FontFamily ?? FontFamily;
        var size = run.FontSize > 0 ? run.FontSize : (FontSize > 0 ? FontSize : 12);
        var typeface = new Typeface(
            family,
            run.FontStyle,
            run.FontWeight,
            run.FontStretch);

        var formatted = new FormattedText(
            text,
            System.Globalization.CultureInfo.CurrentUICulture,
            FlowDirection.LeftToRight,
            typeface,
            size,
            Brushes.Black,
            1.0);

        return formatted.WidthIncludingTrailingWhitespace;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        Flush();
        return base.ArrangeOverride(finalSize);
    }
}
