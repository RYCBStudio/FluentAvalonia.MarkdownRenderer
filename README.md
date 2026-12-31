# MarkdownRenderer

[English](README.md) | [简体中文](README.zh-CN.md)

[![publish](https://github.com/RYCBStudio/FluentAvalonia.MarkdownRenderer/actions/workflows/publish.yml/badge.svg)](https://github.com/RYCBStudio/FluentAvalonia.MarkdownRenderer/actions/workflows/publish.yml)

Markdown rendering components for [Avalonia](https://github.com/AvaloniaUI/Avalonia). One implementation ships as two packages — pick the one matching whether your app uses [FluentAvalonia](https://github.com/amwx/FluentAvalonia):

| Package | Dependencies | Best for | Docs |
|---|---|---|---|
| [`FluentAvalonia.MarkdownRender`](https://www.nuget.org/packages/FluentAvalonia.MarkdownRender) | `MarkdownRenderX.Avalonia` + **FluentAvaloniaUI** | Apps already using FluentAvalonia; alerts reuse its InfoBar (companion package) | [README](FluentAvalonia.MarkdownRender/README.md) |
| [`MarkdownRenderX.Avalonia`](https://www.nuget.org/packages/MarkdownRenderX.Avalonia) | Avalonia only (**no FluentAvalonia**) | Any Avalonia app; alerts are drawn in-house | [README](MarkdownRenderX.Avalonia/README.md) |
| [`MarkdownRenderX.Avalonia.KaTeX`](https://www.nuget.org/packages/MarkdownRenderX.Avalonia.KaTeX) | The dependency-free variant + **CSharpMath** | Rendering math (`$...$` / `$$...$$`) natively, no WebView | [README](MarkdownRenderX.Avalonia.KaTeX/README.md) |
| [`MarkdownRenderX.Avalonia.Emoji`](https://www.nuget.org/packages/MarkdownRenderX.Avalonia.Emoji) | The dependency-free variant + **emoji map** | `:beer:` / `:+1:` shortcodes as native Unicode emoji | [README](MarkdownRenderX.Avalonia.Emoji/README.md) |
| [`MarkdownRenderX.Avalonia.Mermaid`](https://www.nuget.org/packages/MarkdownRenderX.Avalonia.Mermaid) | The dependency-free variant + **Mermaider** | `mermaid` fenced blocks as native SVG diagrams, no WebView | [README](MarkdownRenderX.Avalonia.Mermaid/README.md) |

Both packages behave and look the same; the only difference is the FluentAvalonia dependency.

Since 12.1.3.6, `FluentAvalonia.MarkdownRender` is a **companion package built on `MarkdownRenderX.Avalonia`**. Both renderers query the same extension registry, so the KaTeX and Emoji extensions work with either one after a single `Register()` call — no duplicate registration, no adapter package.

Versions are four-part: **the first three parts match the Avalonia version targeted, the last part is the component revision** (e.g. `12.1.3.3` targets Avalonia 12.1.3).

### WPF port

The same components are also available as native WPF libraries (`net10.0-windows`, no Avalonia dependency, same layout and behaviour):

| Project | Purpose |
|---|---|
| [`MarkdownRenderX.Wpf`](https://www.nuget.org/packages/MarkdownRenderX.Wpf) | Core control: `MarkdownRender` (RichTextBox-backed text, AvalonEdit + TextMateSharp code blocks, GFM tables, alerts) |
| [`MarkdownRenderX.Wpf.KaTeX`](https://www.nuget.org/packages/MarkdownRenderX.Wpf.KaTeX) | Native math via CSharpMath.Rendering on a self-drawn WPF canvas (no WebView) |
| [`MarkdownRenderX.Wpf.Emoji`](https://www.nuget.org/packages/MarkdownRenderX.Wpf.Emoji) | `:beer:` shortcodes -> Unicode emoji |
| [`MarkdownRenderX.Wpf.Mermaid`](https://www.nuget.org/packages/MarkdownRenderX.Wpf.Mermaid) | `mermaid` fences -> bitmap (Mermaider + Svg.Skia) |
| `MarkdownRenderX.Wpf.Demo` | Showcase app; publish self-contained for a runnable package |

Theme resources load automatically on first use; `MdTheme.Mode` switches light/dark and `MarkdownClass.ChangeTheme(...)` switches the colour themes. See [MarkdownRenderX.Wpf/README.md](MarkdownRenderX.Wpf/README.md).

## Repository layout

```
FluentAvalonia.MarkdownRender/    FluentAvalonia-based component (source + package metadata)
MarkdownRenderX.Avalonia/         Dependency-free variant (in-house alerts, own color resources)
MarkdownRenderX.Avalonia.KaTeX/   Math extension: Markdig math nodes -> CSharpMath layout (embedded font)
MarkdownRenderX.Avalonia.Emoji/   Emoji extension: gemoji/GitMoji shortcodes -> Unicode (embedded 41 KB map)
MarkdownRenderX.Avalonia.Mermaid/ Mermaid extension: fenced diagrams -> Mermaider SVG -> Svg.Skia
MarkdownRenderX.Wpf/               WPF core control (same layout/behaviour, no Avalonia)
MarkdownRenderX.Wpf.KaTeX/         WPF math extension: CSharpMath.Rendering on a self-drawn canvas
MarkdownRenderX.Wpf.Emoji/         WPF emoji extension
MarkdownRenderX.Wpf.Mermaid/       WPF Mermaid extension: Mermaider + Svg.Skia bitmap
MarkdownRenderX.Wpf.Demo/          WPF showcase app (self-contained publishable package)
assets/                           Package icon sources (SVG)
Directory.Packages.props          Central package management (CPM), shared by all projects
.github/workflows/publish.yml     Release pipeline (tag push publishes all five packages)
tools/MrxSmoke/                   Headless regression probe (alerts, localization, math, emoji, Mermaid)
```

## Install-time readme

Every package ships a `readme.txt` in its root. Visual Studio opens it automatically
when the package is installed - the same mechanism CsWin32 uses - so the mandatory
`Register()` call for extensions is visible without visiting nuget.org.
`README.md` remains the NuGet gallery readme (`PackageReadmeFile`); the two files
do not conflict. Only a directly installed package triggers the popup, not a
transitive dependency.

## Build & pack

```bash
dotnet pack FluentAvalonia.MarkdownRender/FluentAvalonia.MarkdownRender.csproj -c Release -o ./artifacts
dotnet pack MarkdownRenderX.Avalonia/MarkdownRenderX.Avalonia.csproj -c Release -o ./artifacts
```

## Regression check

```bash
dotnet run --project tools/MrxSmoke -c Release
```

The probe loads the component style dictionary headlessly and asserts that styles load, alert `ControlTheme`s and per-kind colors resolve, Markdown parses into controls, and accent color keys resolve. Run it after touching themes or the alert implementation in `MarkdownRenderX.Avalonia`.

## Release

Pushing a `v*` tag triggers the pipeline, which packs and publishes **both** packages to GitHub Packages and nuget.org:

```bash
git tag -a v12.1.3.4 -m "..." && git push origin v12.1.3.4
```

nuget.org publishing uses [Trusted Publishing (OIDC)](https://learn.microsoft.com/nuget/nuget-org/trusted-publishing): `NuGet/login` exchanges an OIDC token for a short-lived API key, so no secret is stored in the repository.

## License & acknowledgements

- Original project: [AIDotNet/Markdown.AIRender](https://github.com/AIDotNet/Markdown.AIRender), MIT licensed
- This repository: RYCBStudio, MIT licensed (see [LICENSE](LICENSE))

The original copyright and permission notice is retained as required by the MIT license.
