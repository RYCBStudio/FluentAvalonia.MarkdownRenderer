# MarkdownRenderX.Wpf

[`MarkdownRenderX.Avalonia`](../MarkdownRenderX.Avalonia/README.zh-CN.md) 的 WPF 移植版：保持**相同的布局、交互与行为**的 WPF Markdown 渲染控件，不依赖 Avalonia。

## 环境要求

- Windows、.NET 10（`net10.0-windows`）、`UseWPF`
- 不依赖任何第三方 UI 框架

## 用法

```xml
<Window xmlns:md="clr-namespace:MarkdownRenderX.Wpf.Controls.MarkdownRender;assembly=MarkdownRenderX.Wpf">
    <md:MarkdownRender x:Name="Viewer" />
</Window>
```

```csharp
Viewer.Value = "# Hello\n\n**Bold**, `code`, tables, alerts ...";
```

控件首次使用时自动把主题资源（色板 + 样式字典）合并到 `Application.Resources`，无需手动引入样式。运行时可以切换主题：

```csharp
MdTheme.Mode = MdTheme.Variant.Dark;       // Light / Dark / Auto（跟随系统应用模式）
MarkdownClass.ChangeTheme("OrangeHeart");  // "" | OrangeHeart | Inkiness | ColorfulPurple | TechnologyBlue
```

## 对照表

| Avalonia 版 | WPF 版 |
|---|---|
| `SelectableTextBlock` | `SelectableTextBlock`（封装 RichTextBox，可选中、自动撑高、自动换行） |
| `AvaloniaEdit` + `TextMateSharp` | **AvalonEdit** + `TextMateSharp`，用 `DocumentColorizingTransformer` 上色 |
| `FAInfoBar` / `MdAlertBox`（`ControlTheme`） | `MdAlertBox`（`Control` + `Themes/Generic.xaml`），配色键 `MdAlert*Brush` 不变 |
| `Classes` + 类选择器 | 按资源键查 `Style`（`MarkdownClass.Apply`），由 `tools/gen_styles.py` 从 Avalonia 样式生成 |
| `SvgImage` | `Image`（`Svg.Skia` 将 SVG 光栅化） |
| `avares://.../Index.axaml` | `MarkdownThemeResources.EnsureLoaded()`（自动调用） |

## 扩展包

| 包 | 功能 | 注册 |
|---|---|---|
| `MarkdownRenderX.Wpf.KaTeX` | `$...$` / `$$...$$` 由 CSharpMath.Rendering 在原生 WPF 画布（`MathView`）排版，内置 Latin Modern Math 与 LaTeX 兼容层 | `KaTeXExtension.Register();` |
| `MarkdownRenderX.Wpf.Emoji` | `:beer:` → 🍺（gemoji + GitMoji，内置 41KB 短码表） | `EmojiExtension.Register();` |
| `MarkdownRenderX.Wpf.Mermaid` | ```` ```mermaid ```` → 原生位图（Mermaider + Svg.Skia） | `MermaidExtension.Register();` |

启动时各调一次 `Register()`，已有的 `MarkdownRender` 实例自动生效。完整演示见 [`../MarkdownRenderX.Wpf.Demo`](../MarkdownRenderX.Wpf.Demo)。

## 构建与验证

```bash
dotnet build MarkdownRenderX.Wpf/MarkdownRenderX.Wpf.csproj -c Release
dotnet run   --project MarkdownRenderX.Wpf.Demo -c Release
```

主题样式（`Themes/Styles.xaml`）由 Avalonia 样式表生成：在仓库根目录运行 `python tools/gen_styles.py`。

## 已知差异

- `MdTheme.IsDark` 读取 Windows 的 `AppsUseLightTheme` 设置，宿主也可强制 `Light` / `Dark`。
- 正文段落显式使用 `Foreground="Black"`（`MdP`），与 Avalonia 样式表一致。
- 代码块配色来自 TextMateSharp 主题（`LightPlus` / `DarkPlus`）；Mermaid 位图由 `Svg.Skia` 光栅化（运行需要 SkiaSharp 原生库）。
