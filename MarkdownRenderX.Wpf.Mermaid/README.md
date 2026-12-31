# MarkdownRenderX.Wpf.Mermaid

Mermaid diagram extension for [`MarkdownRenderX.Wpf`](../MarkdownRenderX.Wpf/README.md): renders ```` ```mermaid ```` fenced blocks as native SVG diagrams (rasterised to a bitmap via **Svg.Skia** — no WebView, browser or JavaScript).

## Usage

```csharp
using MarkdownRenderX.Wpf.Mermaid;

// once at startup
MermaidExtension.Register();
```

No `StyleInclude` needed. Parsing uses **Mermaider** (pure .NET layout); the generated SVG's CSS variables / nested `color-mix()` / `rem` units are expanded by the bundled `SvgCssFlattener` because Svg.Skia does not support them. Light and dark palettes follow `MdTheme.IsDark`; a parse failure falls back to the built-in code block instead of breaking the document.

Supports flowcharts, sequence diagrams, class/state/ER diagrams, Gantt, pie, mind maps, timelines, Kanban and more — see `THIRD_PARTY_NOTICES.md` for third-party licences.
