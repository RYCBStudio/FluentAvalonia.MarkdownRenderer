using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Markdig;
using Markdig.Extensions.Alerts;
using Markdig.Extensions.Tables;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using MarkdownRenderX.Wpf.Controls.Images;
using MarkdownRenderX.Wpf.i18n;
using TextMateSharp.Grammars;
using Inline = System.Windows.Documents.Inline;
using Block = Markdig.Syntax.Block;
using Table = Markdig.Extensions.Tables.Table;
using TableRow = Markdig.Extensions.Tables.TableRow;
using TableCell = Markdig.Extensions.Tables.TableCell;

using MarkdownRenderX.Wpf.Extensibility;
using MarkdownRenderX.Wpf.Controls;
using MarkdownRenderX.Wpf.Controls.MarkdownRender;
using StackPanel = MarkdownRenderX.Wpf.Controls.StackPanel;
using WrapPanel = MarkdownRenderX.Wpf.Controls.WrapPanel;

namespace MarkdownRenderX.Wpf.Controls.MarkdownRender;

public partial class MarkdownRender : ContentControl, INotifyPropertyChanged
{
    #region Constructor

    public MarkdownRender()
    {
        MarkdownThemeResources.EnsureLoaded();

        // 对应 Avalonia 版从 FluentTheme 继承的前景色：浅色 Grey9 #1c1f23 / 深色 Grey9 #f9f9f9
        SetResourceReference(ForegroundProperty, "Grey9");

        // 如果有初始 Value
        if (!string.IsNullOrEmpty((string?)GetValue(ValueProperty)))
        {
            // 先记录
            _oldMarkdown = (string?)GetValue(ValueProperty);
            // 初次解析
            _parsedDocument = Markdown.Parse(_oldMarkdown!, MarkdownPipeline);
        }

        TextWrapping = TextWrapping.Wrap;
    }

    #endregion

    #region Theme Handling

    private void ThemeChanged(object? sender, EventArgs e)
    {
        // 主题改变时也做一次刷新
        if (_parsedDocument != null)
        {
            // 这里简单处理：直接全量刷新
            RebuildAll(_parsedDocument);
        }
    }

    #endregion

    #region INotifyPropertyChanged Support

    protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

    #endregion

    #region Dependency Property

    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(nameof(Value), typeof(string), typeof(MarkdownRender),
            new PropertyMetadata(string.Empty, OnValueChanged));

    public static readonly DependencyProperty TextWrappingProperty =
        DependencyProperty.Register(nameof(TextWrapping), typeof(TextWrapping), typeof(MarkdownRender),
            new FrameworkPropertyMetadata(TextWrapping.Wrap, OnTextWrappingChanged));

    private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is MarkdownRender render)
        {
            render.OnPropertyChanged(nameof(Value));
            render.RenderDocumentSafeAppend();
        }
    }

    private static void OnTextWrappingChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is MarkdownRender render && e.NewValue is TextWrapping)
        {
            render.RenderDocumentSafeAppend();
        }
    }

    #endregion

    #region Fields

    // 记录上一次完整的 Markdown 文本
    private string? _oldMarkdown = string.Empty;

    // 当前解析后的 MarkdownDocument
    private MarkdownDocument? _parsedDocument;


    // Markdig 管道配置，启用 HTML 块支持
    private static readonly MarkdownPipeline MarkdownPipeline = new MarkdownPipelineBuilder()
        .UseAdvancedExtensions()
        .Build();

    #endregion

    #region Events

    /// <summary>
    ///     用于处理代码块中可能的额外工具渲染，外部可以订阅并自定义渲染逻辑。
    /// </summary>
    public event CodeToolRenderEventHandler? CodeToolRenderEvent;

    /// <summary>
    ///     复制按钮触发事件
    /// </summary>
    public event EventHandler? CopyClick;

    /// <summary>
    ///     标准的 PropertyChanged 事件
    /// </summary>
    public new event PropertyChangedEventHandler? PropertyChanged;

    #endregion

    #region Properties

    public string? Value
    {
        get => (string?)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public TextWrapping TextWrapping
    {
        get => (TextWrapping)GetValue(TextWrappingProperty);
        set => SetValue(TextWrappingProperty, value);
    }

    #endregion

    #region Overrides

    protected override void OnInitialized(EventArgs e)
    {
        base.OnInitialized(e);

        if (_parsedDocument == null && !string.IsNullOrEmpty((string?)GetValue(ValueProperty)))
        {
            _oldMarkdown = (string?)GetValue(ValueProperty);
            _parsedDocument = Markdown.Parse(_oldMarkdown!, MarkdownPipeline);
        }

        // 初次渲染：可直接做全量渲染或安全增量
        RenderDocumentSafeAppend();

        // 订阅主题变化事件
        MdTheme.Changed += ThemeChanged;
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        // 模板相关操作（如果有需要的话）
    }

    #endregion

    #region Parsing & Rendering (Safe Append)

    /// <summary>
    ///     主入口：尝试从“安全边界”处做增量更新，如果不适用则直接全量渲染。
    /// </summary>
    private void RenderDocumentSafeAppend()
    {
        var newMarkdown = (string?)GetValue(ValueProperty) ?? string.Empty;

        // 先做完整解析，避免上下文丢失
        var newDoc = Markdown.Parse(newMarkdown, MarkdownPipeline);

        // 如果 oldMarkdown 是 newMarkdown 的前缀，而且长度更短 => 说明是“尾部追加”的可能性
        if (!string.IsNullOrEmpty(_oldMarkdown)
            && newMarkdown.StartsWith(_oldMarkdown)
            && newMarkdown.Length > _oldMarkdown.Length)
        {
            // 试图找一个安全边界
            var boundaryIndex = FindSafeBoundary(_oldMarkdown);
            // 如果找不到边界，或在末尾 => 无法安全部分渲染，直接全量
            if (boundaryIndex < 0 || boundaryIndex >= _oldMarkdown.Length)
            {
                RebuildAll(newDoc);
            }
            else
            {
                // 从该边界开始替换 UI
                RebuildFromBoundary(boundaryIndex, newDoc);
            }
        }
        else
        {
            // 否则就全量渲染
            RebuildAll(newDoc);
        }

        // 更新当前状态
        _oldMarkdown = newMarkdown;
        _parsedDocument = newDoc;
    }

    /// <summary>
    ///     找到一个“安全边界”，这里以“最后一次换行符”作为示例。
    ///     你也可以改成找“最后一段空行”或“Markdig AST 的最近安全块”。
    /// </summary>
    private int FindSafeBoundary(string oldMarkdown)
    {
        // 简单找最后一次换行符
        // 如果想要更安全，可以找“```”或空行(\n\n)等
        var idx = oldMarkdown.LastIndexOf('\n');
        return idx; // -1表示没找到换行
    }

    /// <summary>
    ///     将整个 newDoc 重新生成 UI（全量刷新）。
    /// </summary>
    private void RebuildAll(MarkdownDocument newDoc)
    {
        if (newDoc == null || newDoc.Count == 0)
        {
            Content = null;
            return;
        }

        var container = new StackPanel
        {
            Spacing = 6,
            HorizontalAlignment = HorizontalAlignment.Stretch, // 确保拉伸
            Margin = new Thickness(5) // 添加一些边距
        };

        foreach (var block in newDoc)
        {
            var newControl = ConvertBlock(block);
            if (newControl != null)
            {
                // 确保所有控件都能拉伸
                if (newControl is FrameworkElement control)
                {
                    control.HorizontalAlignment = HorizontalAlignment.Stretch;
                }

                container.Children.Add(newControl);
            }
        }

        // 使用ScrollViewer包装内容
        Content = new ScrollViewer
        {
            Content = container,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, // 禁用水平滚动
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Padding = new Thickness(5)
        };
    }

    /// <summary>
    ///     从 boundaryIndex 对应的区域开始，清理旧UI，然后用 newDoc 中对应的块重新生成。
    /// </summary>
    private void RebuildFromBoundary(int boundaryIndex, MarkdownDocument newDoc)
    {
        // 如果当前 Content 不是 StackPanel，就干脆全量渲染
        if (Content is not StackPanel container)
        {
            RebuildAll(newDoc);
            return;
        }

        // 找到“旧文档”里 boundaryIndex 所在的块下标
        var blockIndex = FindBlockIndexByOffset(_parsedDocument, boundaryIndex);

        // 如果找不到有效的 blockIndex，就全量
        if (blockIndex < 0)
        {
            RebuildAll(newDoc);
            return;
        }

        // 移除 container 中从 blockIndex 之后的所有子控件
        for (var i = container.Children.Count - 1; i >= blockIndex; i--)
        {
            container.Children.RemoveAt(i);
        }

        // 然后把 newDoc 中 blockIndex 之后的那些块转换添加进来
        for (var i = blockIndex; i < newDoc.Count; i++)
        {
            var ctrl = ConvertBlock(newDoc[i]);
            if (ctrl != null)
            {
                container.Children.Add(ctrl);
            }
        }
    }

    /// <summary>
    ///     根据给定的偏移量 boundaryIndex，找出旧文档 _parsedDocument 中对应的块索引。
    ///     这里需要依赖 Markdig 的 SourceSpan 或 Lines 信息来计算。
    /// </summary>
    private int FindBlockIndexByOffset(MarkdownDocument? oldDoc, int boundaryIndex)
    {
        if (oldDoc == null)
        {
            return -1;
        }

        // Markdig 的 Block 有一个 Span 属性 (SourceSpan) 记录文本范围
        // 这里就简单找第一个“Span.End >= boundaryIndex”的 block
        for (var i = 0; i < oldDoc.Count; i++)
        {
            var block = oldDoc[i];
            if (block.Span.End >= boundaryIndex)
            {
                return i;
            }
        }

        // 如果 boundaryIndex 超过了所有 block 的范围，返回 -1
        return -1;
    }

    #endregion

    #region Block & Inline Convert (基本与原代码一致)

    private FrameworkElement? ConvertBlock(Block block)
    {
        // 扩展点：已注册的节点渲染器优先接管
        if (MarkdownRendererRegistry.TryRender(block) is { } customBlock)
        {
            return customBlock;
        }

        return block switch
        {
            ParagraphBlock paragraph => CreateParagraph(paragraph),
            HeadingBlock heading => CreateHeading(heading),
            FencedCodeBlock codeBlock => CreateCodeBlock(codeBlock),
            ListBlock listBlock => CreateList(listBlock),
            AlertBlock alertBlock => HtmlBlockRenderer.RenderAlertBlock(alertBlock) ?? CreateQuote(alertBlock),
            QuoteBlock quoteBlock => CreateQuote(quoteBlock),
            Table table => CreateTable(table),
            HtmlBlock htmlBlock => HtmlBlockRenderer.RenderHtmlBlock(htmlBlock) ?? new SelectableTextBlock
            {
                IsEnabled = true,
                Classes = { "markdown" },
                Margin = new Thickness(0),
                Background = Brushes.Transparent,
                TextWrapping = TextWrapping.Wrap,
                Text = htmlBlock.ToString()
            },
            ThematicBreakBlock => new Border
            {
                BorderBrush = Brushes.Gray,
                BorderThickness = new Thickness(0, 0, 0, 1),
                Margin = new Thickness(0, 5, 0, 5)
            },
            LinkReferenceDefinitionGroup => new SelectableTextBlock(),
            _ => new SelectableTextBlock
            {
                IsEnabled = true,
                Classes = { "markdown" },
                Margin = new Thickness(0),
                Background = Brushes.Transparent,
                TextWrapping = TextWrapping.Wrap,
                Text = block.ToString()
            }
        };
    }

    private FrameworkElement CreateParagraph(ParagraphBlock paragraph)
    {
        var container = new SelectableTextBlock
        {
            TextWrapping = TextWrapping,
            HorizontalAlignment = HorizontalAlignment.Stretch, // 添加这个
            Margin = new Thickness(0, 2, 0, 2) // 添加一些边距
        };

        if (paragraph.Inline != null)
        {
            var controls = ConvertInlineContainer(paragraph.Inline);
            foreach (var control in controls)
            {
                if (control is Inline inline)
                {
                    container.Inlines.Add(inline);
                }
                else if (control is FrameworkElement childControl)
                {
                    // 对于嵌套的控件，也需要设置TextWrapping
                    if (childControl is SelectableTextBlock textBlock)
                    {
                        textBlock.TextWrapping = TextWrapping;
                    }

                    container.Inlines.Add(childControl);
                }
            }
        }

        return container;
    }

    private FrameworkElement CreateHeading(HeadingBlock headingBlock)
    {
        var mdClassName = headingBlock.Level <= 6 ? $"MdH{headingBlock.Level}" : "MdHn";

        // 整个标题使用单个文本块，保证其中的链接、行内代码等非纯文本部分
        // 也能继承标题的字号与字重
        var textBlock = new SelectableTextBlock
        {
            TextWrapping = TextWrapping.WrapWithOverflow,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
        textBlock.AddMdClass(mdClassName);

        if (headingBlock.Inline != null)
        {
            foreach (var item in ConvertInlineContainer(headingBlock.Inline))
            {
                switch (item)
                {
                    case Inline inline:
                        textBlock.Inlines.Add(inline);
                        break;
                    case FrameworkElement ctrl:
                        textBlock.Inlines.Add(ctrl);
                        break;
                }
            }
        }

        return textBlock;
    }

    private FrameworkElement CreateCodeBlock(FencedCodeBlock fencedCodeBlock)
    {
        var border = new Border
        {
            BorderBrush = Brushes.Gray,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(5),
            Margin = new Thickness(0, 5, 0, 5)
        };

        var stackPanel = new StackPanel { Orientation = Orientation.Vertical };

        // 头部面板：语言标签 + Copy 按钮
        var headerPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 0, 0, 5)
        };

        // 如果 CodeToolRenderEvent == null，走默认处理，否则交给外部
        if (fencedCodeBlock.Lines.Count > 0 && CodeToolRenderEvent == null)
        {
            var languageText = new SelectableTextBlock
            {
                Text = fencedCodeBlock.Info,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 2, 10, 0)
            };

            var copyButton = new Button
            {
                Content = MdStrings.Copy,
                FontSize = 12,
                Height = 24,
                Padding = new Thickness(3),
                Margin = new Thickness(0)
            };
            MarkdownClass.ApplyStyle(copyButton, "MdCopyButton");

            copyButton.Click += (sender, e) =>
            {
                CopyClick?.Invoke(this, e);
                try
                {
                    Clipboard.SetText(fencedCodeBlock.Lines.ToString());
                }
                catch
                {
                    // 剪贴板被占用时静默失败
                }

                MdNotification.Show(this, MdStrings.CopySucceeded, MdStrings.CopySucceeded);
            };

            headerPanel.Children.Add(languageText);
            headerPanel.Children.Add(copyButton);
            stackPanel.Children.Add(headerPanel);

            // 添加代码高亮控件 (假设你有 CodeRender.CodeRender)
            if (!MdTheme.IsDark)
            {
                stackPanel.Children.Add(CodeRender.CodeRender.Render(
                    fencedCodeBlock.Lines.ToString(),
                    fencedCodeBlock.Info ?? "text",
                    ThemeName.LightPlus));
            }
            else
            {
                stackPanel.Children.Add(CodeRender.CodeRender.Render(
                    fencedCodeBlock.Lines.ToString(),
                    fencedCodeBlock.Info ?? "text",
                    ThemeName.DarkPlus));
            }
        }
        else
        {
            // 如果有外部订阅 CodeToolRenderEvent，则交给外部自定义
            stackPanel.Children.Add(headerPanel);
            CodeToolRenderEvent?.Invoke(headerPanel, stackPanel, fencedCodeBlock);
        }

        border.Child = stackPanel;
        return border;
    }


    private FrameworkElement CreateList(ListBlock listBlock)
    {
        var panel = new StackPanel
        {
            Orientation = Orientation.Vertical,
            HorizontalAlignment = HorizontalAlignment.Stretch, // 改为拉伸
            Spacing = 4
        };

        var orderIndex = 1;

        foreach (var item in listBlock)
        {
            if (item is ListItemBlock listItemBlock)
            {
                var itemPanel = new WrapPanel() // 改为StackPanel更简单
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    ItemSpacing = 5
                };

                var prefix = listBlock.IsOrdered ? $"{orderIndex++}." : "• ";

                var prefixBlock = new SelectableTextBlock
                {
                    Text = prefix,
                    TextWrapping = TextWrapping,
                    FontWeight = FontWeights.Bold,
                    VerticalAlignment = VerticalAlignment.Top
                };

                itemPanel.Children.Add(prefixBlock);

                var contentPanel = new WrapPanel
                {
                    Orientation = Orientation.Vertical, HorizontalAlignment = HorizontalAlignment.Stretch
                };

                foreach (var subControl in listItemBlock.Select(ConvertBlock))
                {
                    if (subControl != null)
                    {
                        if (subControl is SelectableTextBlock textBlock)
                        {
                            textBlock.TextWrapping = TextWrapping;
                        }

                        contentPanel.Children.Add(subControl);
                    }
                }

                itemPanel.Children.Add(contentPanel);
                panel.Children.Add(itemPanel);
            }
        }

        return panel;
    }


    private FrameworkElement CreateQuote(QuoteBlock quoteBlock)
    {
        var border = new Border();
        border.AddMdClass(MarkdownClassConst.MdQuoteBorder);

        var stackPanel = new StackPanel { Orientation = Orientation.Vertical };

        var headerPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 0, 0, 5)
        };

        stackPanel.Children.Add(headerPanel);
        border.Child = stackPanel;

        foreach (var block in quoteBlock)
        {
            var control = ConvertBlock(block);
            if (control != null)
            {
                stackPanel.Children.Add(control);
            }
        }

        return border;
    }

    /// <summary>
    ///     将 Markdig 的表格块（GFM 管道表 / 网格表）渲染为 Avalonia 的 Grid。
    ///     支持表头行、列对齐（左 / 中 / 右）、单元格内联样式以及列合并（ColumnSpan）。
    /// </summary>
    private FrameworkElement CreateTable(Table table)
    {
        var rows = table.OfType<TableRow>().ToList();
        var columnCount = GetTableColumnCount(table, rows);

        // 无法解析出列数：退化为纯文本，避免出现空白的 Grid
        if (columnCount <= 0)
        {
            return new SelectableTextBlock
            {
                IsEnabled = true,
                Classes = { "markdown" },
                Margin = new Thickness(0),
                Background = Brushes.Transparent,
                TextWrapping = TextWrapping.Wrap,
                Text = table.ToString()
            };
        }

        var grid = new Grid { HorizontalAlignment = HorizontalAlignment.Left };
        for (var i = 0; i < columnCount; i++)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        }

        for (var rowIndex = 0; rowIndex < rows.Count; rowIndex++)
        {
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var runningColumn = 0;
            foreach (var cell in rows[rowIndex].OfType<TableCell>())
            {
                // Markdig 仅在部分解析路径下填充 ColumnIndex，未填充时按顺序累加
                var column = Math.Clamp(cell.ColumnIndex >= 0 ? cell.ColumnIndex : runningColumn, 0, columnCount - 1);
                runningColumn = column + Math.Max(1, cell.ColumnSpan);

                var cellControl = CreateTableCell(table, cell, rows[rowIndex].IsHeader, column);
                Grid.SetRow(cellControl, rowIndex);
                Grid.SetColumn(cellControl, column);
                Grid.SetColumnSpan(cellControl, Math.Clamp(cell.ColumnSpan, 1, columnCount - column));
                Grid.SetRowSpan(cellControl, Math.Clamp(cell.RowSpan, 1, rows.Count - rowIndex));

                grid.Children.Add(cellControl);
            }
        }

        var tableBorder = new Border
        {
            Child = grid,
            HorizontalAlignment = HorizontalAlignment.Left
        };
        MarkdownClass.ApplyStyle(tableBorder, MarkdownClassConst.MdTable);
        // 表格过宽时允许横向滚动，避免挤压或裁切正文
        return new ScrollViewer
        {
            Content = tableBorder,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
    }

    /// <summary>
    ///     根据列定义（或其缺失时的单元格数量）推断表格的列数。
    /// </summary>
    private static int GetTableColumnCount(Table table, List<TableRow> rows)
    {
        if (table.ColumnDefinitions is { Count: > 0 })
        {
            return table.ColumnDefinitions.Count;
        }

        var maxColumnCount = 0;
        foreach (var row in rows)
        {
            var count = 0;
            foreach (var cell in row.OfType<TableCell>())
            {
                count += Math.Max(1, cell.ColumnSpan);
            }

            maxColumnCount = Math.Max(maxColumnCount, count);
        }

        return maxColumnCount;
    }

    /// <summary>
    ///     渲染单个表格单元格，并按列定义应用对齐方式。
    /// </summary>
    private FrameworkElement CreateTableCell(Table table, TableCell cell, bool isHeader, int columnIndex)
    {
        var alignment = GetColumnAlignment(table, columnIndex);

        var panel = new StackPanel
        {
            Orientation = Orientation.Vertical,
            VerticalAlignment = VerticalAlignment.Top,
            HorizontalAlignment = alignment switch
            {
                TableColumnAlign.Center => HorizontalAlignment.Center,
                TableColumnAlign.Right => HorizontalAlignment.Right,
                _ => HorizontalAlignment.Left
            }
        };

        foreach (var block in cell)
        {
            var control = ConvertBlock(block);
            if (control == null)
            {
                continue;
            }

            switch (control)
            {
                case SelectableTextBlock textBlock:
                    textBlock.TextWrapping = TextWrapping.Wrap;
                    textBlock.TextAlignment = ToTextAlignment(alignment);
                    textBlock.Margin = new Thickness(0);
                    if (isHeader)
                    {
                        textBlock.FontWeight = FontWeights.Bold;
                    }

                    break;
                case TextBlock plainTextBlock:
                    plainTextBlock.TextAlignment = ToTextAlignment(alignment);
                    if (isHeader)
                    {
                        plainTextBlock.FontWeight = FontWeights.Bold;
                    }

                    break;
            }

            panel.Children.Add(control);
        }

        // 空单元格也要占位，保证网格线连续
        if (panel.Children.Count == 0)
        {
            panel.Children.Add(new SelectableTextBlock
            {
                Text = string.Empty,
                TextWrapping = TextWrapping.Wrap,
                FontWeight = isHeader ? FontWeights.Bold : FontWeights.Normal
            });
        }

        var cellBorder = new Border { Child = panel };
        MarkdownClass.ApplyStyle(cellBorder,
            isHeader ? MarkdownClassConst.MdTableHeaderCell : MarkdownClassConst.MdTableCell);
        return cellBorder;
    }

    private static TableColumnAlign? GetColumnAlignment(Table table, int columnIndex)
    {
        if (table.ColumnDefinitions == null || columnIndex < 0 || columnIndex >= table.ColumnDefinitions.Count)
        {
            return null;
        }

        return table.ColumnDefinitions[columnIndex]?.Alignment;
    }

    private static TextAlignment ToTextAlignment(TableColumnAlign? alignment) => alignment switch
    {
        TableColumnAlign.Center => TextAlignment.Center,
        TableColumnAlign.Right => TextAlignment.Right,
        _ => TextAlignment.Left
    };

    #endregion

    #region Inline Handling

    private List<object> ConvertInlineContainer(ContainerInline containerInline)
    {
        var results = new List<object>();
        var child = containerInline?.FirstChild;

        while (child != null)
        {
            var controls = ConvertInline(child);
            results.AddRange(controls);
            child = child.NextSibling;
        }

        return PostProcessHtmlMarkers(results);
    }

    private List<object> ConvertInline(Markdig.Syntax.Inlines.Inline mdInline)
    {
        // 扩展点：优先返回 Inline（文本可选中可复制），其次 FrameworkElement（作为 InlineUIContainer 插入段落）
        if (MarkdownRendererRegistry.TryRenderInline(mdInline) is { } customInline)
        {
            return [customInline];
        }

        switch (mdInline)
        {
            case EmphasisInline emphasisInline:
                return CreateEmphasisInline(emphasisInline);

            case LinkDelimiterInline linkDelimiterInline:
                return CreateLinkDelimiterInline(linkDelimiterInline);

            case CodeInline codeInline:
                return [CreateCodeInline(codeInline)];

            case LinkInline { IsImage: true } linkImg:
            {
                var img = CreateImageInline(linkImg);
                return img != null ? [img] : [];
            }
            case LinkInline linkInline:
                return [CreateHyperlinkInline(linkInline)];

            case LineBreakInline _:
                return [new LineBreak()];

            case LiteralInline literalInline:
                return [new Run(literalInline.Content.ToString())];

            case HtmlInline htmlInline:
                return [new HtmlTagMarker(htmlInline.Tag)];

            default:
                // 其它情况：简单转成文字
                return [new Run(mdInline.ToString())];
        }
    }

    private List<object> CreateLinkDelimiterInline(LinkDelimiterInline linkDelimiterInline)
    {
        // 用一个 Avalonia 的 Run 显示文本
        if (linkDelimiterInline.FirstChild is LiteralInline literalInline)
        {
            return [new Run(literalInline.Content.Text)];
        }

        return [new Run(linkDelimiterInline.FirstChild?.ToPositionText())];
    }


    private List<object> CreateEmphasisInline(EmphasisInline emphasis)
    {
        var results = new List<object>();
        var controls = ConvertInlineContainer(emphasis);

        foreach (var c in controls)
        {
            if (c is Inline inline)
            {
                if (results.LastOrDefault() is Span lastSpan)
                {
                    lastSpan.Inlines.Add(inline);
                }
                else
                {
                    var spanNew = new Span { Inlines = { inline } };
                    ApplyEmphasisStyle(spanNew, emphasis);
                    results.Add(spanNew);
                }
            }
            else if (c is FrameworkElement ctrl)
            {
                results.Add(ctrl);
            }
        }

        return results;
    }

    /// <summary>
    ///     UseAdvancedExtensions 把粗体/斜体与下标(~)、上标(^)、高亮(==)、删除线(~~)、
    ///     插入(++) 统一解析为 EmphasisInline，必须按 DelimiterChar 区分：
    ///     否则 H~2~O 会被错渲染成斜体、==key== 成粗体。
    /// </summary>
    private static void ApplyEmphasisStyle(Span span, EmphasisInline emphasis)
    {
        switch (emphasis.DelimiterChar)
        {
            case '~' when emphasis.DelimiterCount == 1:
                span.BaselineAlignment = BaselineAlignment.Subscript;
                break;
            case '^':
                span.BaselineAlignment = BaselineAlignment.Superscript;
                break;
            case '=':
            {
                var dark = MdTheme.IsDark;
                span.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(dark ? "#665C15" : "#FFF2A8"));
                span.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(dark ? "#F9F9F9" : "#1C1F23"));
                break;
            }
            case '~':
                span.TextDecorations = TextDecorations.Strikethrough;
                break;
            case '+':
                span.TextDecorations = TextDecorations.Underline;
                break;
            default:
                if (emphasis.DelimiterCount == 2)
                {
                    span.FontWeight = FontWeights.Bold;
                }
                else if (emphasis.DelimiterCount == 1)
                {
                    span.FontStyle = FontStyles.Italic;
                }

                break;
        }
    }

    private object CreateCodeInline(CodeInline codeInline)
    {
        var code = new SelectableTextBlock
        {
            Text = codeInline.Content, FontFamily = new FontFamily("Consolas"), Classes = { "MdCode" }
        };
        var codeBorder = new Border { Child = code };
        MarkdownClass.ApplyStyle(codeBorder, "MdCodeBorder");
        return codeBorder;
    }

    private FrameworkElement? CreateImageInline(LinkInline linkInline)
    {
        if (!string.IsNullOrEmpty(linkInline.Url))
        {
            return new ImagesRender { Value = linkInline.Url };
        }

        return null;
    }

    /// <summary>
    ///     Markdown 内联 HTML 标签的占位标记，供 <see cref="PostProcessHtmlMarkers" /> 配对处理
    /// </summary>
    private sealed record HtmlTagMarker(string Tag);

    private static readonly Regex HtmlTagNameRegex = MyRegex();

    private static readonly HashSet<string> HtmlVoidTags =
        new(StringComparer.OrdinalIgnoreCase) { "br", "hr", "img", "input", "wbr" };

    /// <summary>
    ///     配对处理内联 HTML 开/闭标签标记，把中间的内容包装成对应的样式控件，支持嵌套。
    /// </summary>
    private static List<object> PostProcessHtmlMarkers(List<object> items)
    {
        if (!items.Exists(i => i is HtmlTagMarker))
        {
            return items;
        }

        var output = new List<object>(items.Count);
        var stack = new Stack<(string Name, string Attrs, int Index)>();

        foreach (var item in items)
        {
            if (item is not HtmlTagMarker marker)
            {
                output.Add(item);
                continue;
            }

            var tag = marker.Tag.Trim();
            var nameMatch = HtmlTagNameRegex.Match(tag);
            if (!nameMatch.Success)
            {
                continue;
            }

            var name = nameMatch.Groups[1].Value.ToLowerInvariant();
            var isClose = tag.StartsWith("</");
            var attrs = tag[nameMatch.Length..].TrimEnd('>');

            if (isClose)
            {
                // 仅处理与栈顶匹配的闭合标签，忽略不匹配的
                if (stack.Count > 0 && stack.Peek().Name == name)
                {
                    var (openName, openAttrs, openIndex) = stack.Pop();
                    var content = output.GetRange(openIndex + 1, output.Count - openIndex - 1);
                    output.RemoveRange(openIndex, output.Count - openIndex);

                    var wrapped = HtmlBlockRenderer.WrapInlineHtmlContent(openName, openAttrs, content);
                    switch (wrapped)
                    {
                        case Inline inline:
                            output.Add(inline);
                            break;
                        case FrameworkElement control:
                            output.Add(control);
                            break;
                        default:
                            // 无需包装的标签：内容原样保留
                            output.AddRange(content);
                            break;
                    }
                }

                continue;
            }

            // 空元素标签
            if (HtmlVoidTags.Contains(name) || tag.EndsWith("/>"))
            {
                if (name == "br")
                {
                    output.Add(new LineBreak());
                }

                continue;
            }

            stack.Push((name, attrs, output.Count));
            output.Add(marker);
        }

        // 清理未闭合标签残留的标记
        output.RemoveAll(o => o is HtmlTagMarker);
        return output;
    }

    private object CreateHyperlinkInline(LinkInline linkInline)
    {
        var content = new SelectableTextBlock { TextWrapping = TextWrapping.Wrap };
        var hasContent = false;

        foreach (var item in ConvertInlineContainer(linkInline))
        {
            switch (item)
            {
                case Inline inline:
                    content.Inlines.Add(inline);
                    hasContent = true;
                    break;
                case FrameworkElement control:
                    content.Inlines.Add(control);
                    hasContent = true;
                    break;
            }
        }

        if (!hasContent)
        {
            // 如果没有内容，就简单换行
            return new LineBreak();
        }

        return new MarkdownLink
        {
            Url = linkInline.Url,
            LinkContent = content
        };
    }

    [GeneratedRegex(@"^</?\s*([a-zA-Z][a-zA-Z0-9]*)", RegexOptions.Compiled)]
    private static partial Regex MyRegex();

    #endregion
}
