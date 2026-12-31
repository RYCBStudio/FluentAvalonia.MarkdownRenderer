using System.Windows;

namespace MarkdownRenderX.Wpf.Controls.MarkdownRender;

/// <summary>
///     「类名」到样式的映射。
///     <para>
///         Avalonia 用 <c>Classes</c> + 类选择器，WPF 没有类选择器，
///         因此这里改为「按资源键套用样式」：类名即资源键，
///         主题后缀规则与原版保持一致（<c>MdQuoteBorder</c> / <c>MdQuoteBorder_OrangeHeart</c>）。
///     </para>
/// </summary>
public static class MarkdownClass
{
    private static readonly Dictionary<FrameworkElement, string> BoundControls = new();
    private const string MarkdownClassPrefix = "Md";

    public static List<MarkdownTheme> Themes { get; } =
    [
        new("默认主题", ""),
        new("橙心", "OrangeHeart"),
        new("墨色", "Inkiness"),
        new("彩紫", "ColorfulPurple"),
        new("科技蓝", "TechnologyBlue")
    ];

    public static string CurrentThemeKey { get; private set; } = "";

    /// <summary>切换主题：已绑定的控件会重新套用对应主题的样式</summary>
    public static void ChangeTheme(string themeName)
    {
        CurrentThemeKey = themeName;
        foreach (var control in BoundControls.Keys.ToList())
        {
            Apply(control, BoundControls[control]);
        }

        MdTheme.NotifyChanged();
    }

    /// <summary>按类名（资源键）为控件套用样式</summary>
    public static void Apply(FrameworkElement control, string? baseClass)
    {
        if (string.IsNullOrWhiteSpace(baseClass))
        {
            return;
        }

        var key = string.IsNullOrWhiteSpace(CurrentThemeKey) ? baseClass : $"{baseClass}_{CurrentThemeKey}";
        if (TryFindStyle(control, key) is { } themed)
        {
            control.Style = themed;
            return;
        }

        // 主题样式缺失时回退到基础样式
        if (TryFindStyle(control, baseClass) is { } basic)
        {
            control.Style = basic;
        }
    }

    /// <summary>直接按资源键套用样式（用于 <c>Classes = { "MdCopyButton" }</c> 这类写法）</summary>
    public static void ApplyStyle(FrameworkElement control, string key)
    {
        if (TryFindStyle(control, key) is { } style)
        {
            control.Style = style;
        }
    }

    private static Style? TryFindStyle(FrameworkElement control, string key)
    {
        if (Application.Current?.TryFindResource(key) is Style appStyle)
        {
            return appStyle;
        }

        try
        {
            return control.TryFindResource(key) as Style;
        }
        catch
        {
            return null;
        }
    }

    public static void RemoveControl(FrameworkElement control) => BoundControls.Remove(control);

    /// <summary>绑定类名并立即套用样式（对应 Avalonia 的 AddMdClass 扩展方法）</summary>
    public static void AddMdClass(this FrameworkElement control, string className)
    {
        BoundControls[control] = className;
        Apply(control, className);
    }

    /// <summary>是否为 Markdown 内部类名</summary>
    internal static bool IsMarkdownClass(string name) => name.StartsWith(MarkdownClassPrefix, StringComparison.Ordinal);
}

public record MarkdownTheme(string Name, string Key);

public class MarkdownClassConst
{
    public const string MdQuoteBorder = nameof(MdQuoteBorder);

    public const string MdTable = nameof(MdTable);

    public const string MdTableHeaderCell = nameof(MdTableHeaderCell);

    public const string MdTableCell = nameof(MdTableCell);
}
