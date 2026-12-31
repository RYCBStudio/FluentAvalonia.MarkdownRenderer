using Microsoft.Win32;

namespace MarkdownRenderX.Wpf;

/// <summary>
///     明暗主题判定。
///     <para>
///         Avalonia 有 <c>ThemeVariant</c>，WPF 没有对应概念，这里按 Windows 应用的
///         「应用模式」设置（<c>AppsUseLightTheme</c>）判定，并允许宿主强制指定。
///     </para>
/// </summary>
public static class MdTheme
{
    public enum Variant
    {
        /// <summary>跟随系统（默认）</summary>
        Auto,

        /// <summary>强制浅色</summary>
        Light,

        /// <summary>强制深色</summary>
        Dark
    }

    private const string PersonalizeKey =
        @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

    private static Variant _mode = Variant.Auto;

    /// <summary>当前主题模式；修改后会立即替换色板资源并通知控件刷新</summary>
    public static Variant Mode
    {
        get => _mode;
        set
        {
            if (_mode == value)
            {
                return;
            }

            _mode = value;
            MarkdownThemeResources.RefreshPalette();
            NotifyChanged();
        }
    }

    /// <summary>主题变化事件（供控件重新渲染）</summary>
    public static event EventHandler? Changed;

    /// <summary>当前是否为深色</summary>
    public static bool IsDark => Mode switch
    {
        Variant.Dark => true,
        Variant.Light => false,
        _ => ReadSystemDark()
    };

    /// <summary>通知主题已变化</summary>
    public static void NotifyChanged() => Changed?.Invoke(null, EventArgs.Empty);

    private static bool ReadSystemDark()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(PersonalizeKey);
            return key?.GetValue("AppsUseLightTheme") is int value && value == 0;
        }
        catch
        {
            return false;
        }
    }
}
