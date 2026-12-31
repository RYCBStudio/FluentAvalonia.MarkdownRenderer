# MarkdownRenderX.Wpf.KaTeX

Math extension for [`MarkdownRenderX.Wpf`](../MarkdownRenderX.Wpf/README.md): renders `$...$` (inline) and `$$...$$` (display) as native vector formulas using **CSharpMath.Rendering** on a self-drawn WPF canvas — no WebView, no browser, no JavaScript.

## Usage

```csharp
using MarkdownRenderX.Wpf.KaTeX;

// once at startup
KaTeXExtension.Register();
```

That's it — no XAML changes for the host once the core package theme is loaded (done automatically). Existing `MarkdownRender` instances pick it up.

Under the hood the extension hooks the core `IMarkdownNodeRenderer` registry, turns Markdig math nodes into a WPF `MathView` control and applies the built-in LaTeX compatibility layer (`KaTeXPreprocessor`, `LaTeXCommandMapper`, `LaTeXEnvironmentRewriter`, `LaTeXMacroExpander`) so common KaTeX constructs (`align`, `\dfrac`, `\textcolor`, `\newcommand`, ...) typeset correctly even though CSharpMath supports only the LaTeX math core.

Latin Modern Math (GUST Font License, unmodified) is embedded in the assembly, so no system math font is required. Formulas inside `\text{...}` that contain Chinese rely on a system CJK font detected at runtime (`KaTeXFonts.AddSupplementalFont(path)` registers one explicitly; `.ttc` collections are not supported by the font parser).

See `THIRD_PARTY_NOTICES.md` for third-party licences. Chinese README: see the Avalonia [`KaTeX` README](../../MarkdownRenderX.Avalonia.KaTeX/README.zh-CN.md) — compatibility layer behaviour is shared.
