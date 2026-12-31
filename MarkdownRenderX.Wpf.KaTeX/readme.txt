MarkdownRenderX.Wpf.KaTeX — native math formulas for MarkdownRenderX.Wpf
=======================================================================

One line is required at startup:

    using MarkdownRenderX.Wpf.KaTeX;
    KaTeXExtension.Register();

Then any MarkdownRender control renders $...$ (inline) and $$...$$ (display)
formulas natively (CSharpMath + WPF canvas, no WebView).

- No StyleInclude / XAML change required once MarkdownRenderX.Wpf is used.
- Latin Modern Math is embedded; Chinese inside \text{...} uses a detected
  system CJK font.
- A LaTeX compatibility layer rewrites align/macros/colours/decoration commands
  that CSharpMath does not support natively.

Docs: README.md in this package / repository.
