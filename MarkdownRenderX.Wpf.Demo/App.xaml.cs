using System;
using System.Linq;
using System.Windows;
using System.Windows.Threading;
using MarkdownRenderX.Wpf.Emoji;
using MarkdownRenderX.Wpf.KaTeX;
using MarkdownRenderX.Wpf.Mermaid;

namespace MarkdownRenderX.Wpf.Demo;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // 加载组件主题资源（浅色/深色色板 + 样式字典）
        MarkdownThemeResources.EnsureLoaded();

        // 注册扩展包渲染器（一次调用，MarkdownRender 自动生效）
        EmojiExtension.Register();
        KaTeXExtension.Register();
        MermaidExtension.Register();

        var window = new MainWindow();

        // --smoke：窗口加载完成后立即退出，供 CI / 发布包自检使用
        if (e.Args.Contains("--smoke", StringComparer.OrdinalIgnoreCase))
        {
            window.Loaded += (_, _) =>
            {
                Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() =>
                {
                    window.Close();
                    Shutdown(0);
                }));
            };
        }

        MainWindow = window;
        window.Show();
    }
}
