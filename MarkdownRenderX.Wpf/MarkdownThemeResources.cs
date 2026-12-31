using System.Windows;

namespace MarkdownRenderX.Wpf;

/// <summary>
///     主题资源装载：把样式字典（<c>Themes/Styles.xaml</c>）与当前明暗色板
///     （<c>Themes/Light.xaml</c> 或 <c>Themes/Dark.xaml</c>）自动合并进
///     <see cref="Application.Resources" />。
///     <para>
///         对应 Avalonia 版的 <c>StyleInclude Source="avares://.../Index.axaml"</c>；
///         WPF 侧在首次创建 <c>MarkdownRender</c> / 扩展包注册时自动调用，宿主无需额外配置。
///     </para>
/// </summary>
public static class MarkdownThemeResources
{
    private const string StylesUri = "/MarkdownRenderX.Wpf;component/Themes/Styles.xaml";
    private const string PaletteFormat = "pack://application:,,,/MarkdownRenderX.Wpf;component/Themes/{0}.xaml";

    private static readonly object SyncRoot = new();
    private static ResourceDictionary? _palette;
    private static ResourceDictionary? _styles;

    /// <summary>确保样式与色板已合并进应用程序资源；可重复调用</summary>
    public static void EnsureLoaded()
    {
        var app = Application.Current;
        if (app == null)
        {
            return;
        }

        lock (SyncRoot)
        {
            var merged = app.Resources.MergedDictionaries;
            if (_styles != null && merged.Contains(_styles))
            {
                return;
            }

            // 重建 Application（测试场景）后旧字典可能失效，先清掉残留引用
            if (_palette != null)
            {
                merged.Remove(_palette);
            }

            if (_styles != null)
            {
                merged.Remove(_styles);
            }

            _palette = CreatePalette();
            _styles = new ResourceDictionary
            {
                Source = new Uri(StylesUri, UriKind.Relative)
            };

            merged.Add(_palette);
            merged.Add(_styles);
        }
    }

    /// <summary>明暗主题切换后替换色板字典，DynamicResource 引用会自动刷新</summary>
    public static void RefreshPalette()
    {
        var app = Application.Current;
        if (app == null)
        {
            return;
        }

        lock (SyncRoot)
        {
            if (_palette == null)
            {
                return;
            }

            var merged = app.Resources.MergedDictionaries;
            var index = merged.IndexOf(_palette);
            if (index < 0)
            {
                EnsureLoaded();
                return;
            }

            _palette = CreatePalette();
            merged[index] = _palette;
        }
    }

    private static ResourceDictionary CreatePalette()
    {
        return new ResourceDictionary
        {
            Source = new Uri(string.Format(PaletteFormat, MdTheme.IsDark ? "Dark" : "Light"), UriKind.Absolute)
        };
    }
}
