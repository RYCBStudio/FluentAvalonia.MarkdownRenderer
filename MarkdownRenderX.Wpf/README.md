# MarkdownRenderX.Wpf

WPF port of [`MarkdownRenderX.Avalonia`](../MarkdownRenderX.Avalonia/README.md): a Markdown rendering control for WPF with the **same layout, interaction and behaviour** — no Avalonia dependency.

## Requirements

- Windows, .NET 10 (`net10.0-windows`), `UseWPF`
- No third-party UI framework required

## Usage

```xml
<Window xmlns:md="clr-namespace:MarkdownRenderX.Wpf.Controls.MarkdownRender;assembly=MarkdownRenderX.Wpf">
    <md:MarkdownRender x:Name="Viewer" />
</Window>
```

```csharp
Viewer.Value = "# Hello\n\n**Bold**, `code`, tables, alerts ...";
```

The control loads its own theme resources (palette + styles) into `Application.Resources` on first use, so no `StyleInclude` equivalent is needed. Themes and palettes switch at runtime:

```csharp
MdTheme.Mode = MdTheme.Variant.Dark;      // Light / Dark / Auto (follows Windows app mode)
MarkdownClass.ChangeTheme("OrangeHeart");  // "" | OrangeHeart | Inkiness | ColorfulPurple | TechnologyBlue
```

## What maps to what

| Avalonia | WPF |
|---|---|
| `SelectableTextBlock` | `SelectableTextBlock` (RichTextBox wrapper; selectable, auto-height, wraps) |
| `AvaloniaEdit` + `TextMateSharp` | **AvalonEdit** (`ICSharpCode.AvalonEdit`) + `TextMateSharp`, colouring via `DocumentColorizingTransformer` |
| `FAInfoBar` / `MdAlertBox` (`ControlTheme`) | `MdAlertBox` (`Control` + `Themes/Generic.xaml`), same colour keys `MdAlert*Brush` |
| `Classes` + selectors | style-key lookup (`MarkdownClass.Apply`) generated from the Avalonia stylesheet by `tools/gen_styles.py` |
| `SvgImage` | `Image` rasterised from SVG by `Svg.Skia` |
| `avares://.../Index.axaml` | `MarkdownThemeResources.EnsureLoaded()` (called automatically) |

## Extension packages

| Package | Adds | Registration |
|---|---|---|
| `MarkdownRenderX.Wpf.KaTeX` | `$...$` / `$$...$$` typeset by CSharpMath.Rendering on a native WPF canvas (`MathView`), embedded Latin Modern Math, LaTeX compatibility layer | `KaTeXExtension.Register();` |
| `MarkdownRenderX.Wpf.Emoji` | `:beer:` → 🍺 (gemoji + GitMoji, 41 KB embedded table) | `EmojiExtension.Register();` |
| `MarkdownRenderX.Wpf.Mermaid` | ```` ```mermaid ```` → native bitmap (Mermaider + Svg.Skia) | `MermaidExtension.Register();` |

Call `Register()` once at startup; all existing `MarkdownRender` instances pick it up. A runnable showcase lives in [`../MarkdownRenderX.Wpf.Demo`](../MarkdownRenderX.Wpf.Demo).

## Build & test

```bash
dotnet build MarkdownRenderX.Wpf/MarkdownRenderX.Wpf.csproj -c Release
dotnet run   --project MarkdownRenderX.Wpf.Demo -c Release
```

Theme styles (`Themes/Styles.xaml`) are generated from the Avalonia stylesheets: `python tools/gen_styles.py` (run from the repository root).

## Known differences

- `MdTheme.IsDark` reads the Windows `AppsUseLightTheme` setting; host apps can force `Light` / `Dark`.
- Body paragraphs explicitly use `Foreground="Black"` (`MdP`), matching the Avalonia stylesheet — use one of the coloured themes or the dark toggle with that in mind.
- Code highlighting colours come from TextMateSharp themes (`LightPlus` / `DarkPlus`), rasterising Mermaid diagrams uses `Svg.Skia` (SkiaSharp native assets required at runtime).
