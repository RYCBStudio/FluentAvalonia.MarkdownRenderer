MarkdownRenderX.Wpf.Mermaid — diagram blocks for MarkdownRenderX.Wpf
===================================================================

One line is required at startup:

    using MarkdownRenderX.Wpf.Mermaid;
    MermaidExtension.Register();

Then any MarkdownRender control renders ```mermaid fenced blocks as native
bitmaps (Mermaider layout + Svg.Skia drawing, no WebView).
No XAML changes required. Parse failures fall back to a plain code block.
