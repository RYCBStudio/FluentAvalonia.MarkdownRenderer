MarkdownRenderX.Wpf — WPF port of MarkdownRenderX.Avalonia
==========================================================

Quick start
-----------
1. Add a namespace in XAML:
       xmlns:md="clr-namespace:MarkdownRenderX.Wpf.Controls.MarkdownRender;assembly=MarkdownRenderX.Wpf"
2. Use the control:
       <md:MarkdownRender x:Name="Viewer" />
3. Assign Markdown in code: Viewer.Value = "# Hello";

Theme resources (palette + styles) are merged into Application.Resources
automatically on first use. Switch theme with MdTheme.Mode (Light / Dark /
Auto) and MarkdownClass.ChangeTheme("OrangeHeart") etc.

Optional extensions (call Register() once at startup):
  MarkdownRenderX.Wpf.KaTeX    -> KaTeXExtension.Register();
  MarkdownRenderX.Wpf.Emoji    -> EmojiExtension.Register();
  MarkdownRenderX.Wpf.Mermaid  -> MermaidExtension.Register();

Note: KaTeX and Mermaid extensions work through the core control; they
need no StyleInclude or XAML changes, only the Register() call.

Demo: MarkdownRenderX.Wpf.Demo (run it with "dotnet run").
Docs: README.md in this package / repository.
