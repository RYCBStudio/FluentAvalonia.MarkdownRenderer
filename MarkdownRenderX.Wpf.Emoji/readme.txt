MarkdownRenderX.Wpf.Emoji — emoji shortcodes for MarkdownRenderX.Wpf
===================================================================

One line is required at startup:

    using MarkdownRenderX.Wpf.Emoji;
    EmojiExtension.Register();

Then any MarkdownRender control turns :beer: into a Unicode emoji.
Only text literals are rewritten; code blocks/inline code stay untouched.
No XAML changes, no images, no WebView.
