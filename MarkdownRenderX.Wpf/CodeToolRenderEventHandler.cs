using System.Windows.Controls;
using Markdig.Syntax;
using MarkdownRenderX.Wpf.Controls;
using MarkdownRenderX.Wpf.Controls.MarkdownRender;
using StackPanel = MarkdownRenderX.Wpf.Controls.StackPanel;
using WrapPanel = MarkdownRenderX.Wpf.Controls.WrapPanel;

namespace MarkdownRenderX.Wpf;

public delegate void CodeToolRenderEventHandler(StackPanel headerPanel, StackPanel stackPanel,
    FencedCodeBlock fencedCodeBlock);
