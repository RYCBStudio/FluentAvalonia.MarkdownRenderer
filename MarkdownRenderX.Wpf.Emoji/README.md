# MarkdownRenderX.Wpf.Emoji

Emoji shortcode extension for [`MarkdownRenderX.Wpf`](../MarkdownRenderX.Wpf/README.md): turns `:beer:` into 🍺 (GitHub gemoji + GitMoji shortcodes, 1,900+ aliases in a compact 41 KB embedded table).

## Usage

```csharp
using MarkdownRenderX.Wpf.Emoji;

// once at startup
EmojiExtension.Register();
```

No `StyleInclude`, no extra stylesheet, no images. Only `LiteralInline` text is rewritten, so inline code and fenced code blocks are never touched; unknown shortcodes are kept verbatim.

Data sources: `github/gemoji` and `carloscuesta/gitmoji` (both MIT) — see `THIRD_PARTY_NOTICES.md`.
