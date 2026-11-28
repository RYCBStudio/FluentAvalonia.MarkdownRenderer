using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Threading;
using CSharpMath.Rendering.BackEnd;
using Typography.OpenFont;

namespace MarkdownRenderX.Avalonia.KaTeX;

/// <summary>
///     KaTeX 扩展使用的数学字体。
///     包内自带 Latin Modern Math（GUST Font License），因此不依赖系统是否安装数学字体。
/// </summary>
public static class KaTeXFonts
{
    private const string FontResourceName = "MarkdownRenderX.Avalonia.KaTeX.Fonts.LatinModernMath.otf";

    private static int _state;
    private static int _cjkState;

    /// <summary>
    ///     幂等地把内置字体注册到 CSharpMath 的全局字体集合
    /// </summary>
    internal static void EnsureLoaded()
    {
        if (Interlocked.Exchange(ref _state, 1) == 1)
        {
            return;
        }

        try
        {
            using var stream = typeof(KaTeXFonts).Assembly.GetManifestResourceStream(FontResourceName);
            if (stream is null)
            {
                return;
            }

            var typeface = new OpenFontReader().Read(stream);
            Fonts.GlobalTypefaces.AddSupplement(typeface);
        }
        catch
        {
            // 字体加载失败时退回 CSharpMath 的默认行为（可能依赖系统数学字体），不影响其它内容渲染
        }
    }

    /// <summary>
    ///     补充一个外部字体，供公式中的非拉丁字符（如中文）取字形。
    ///     <para>
    ///         内置的 Latin Modern Math 不含 CJK 字形，公式里出现中文时需要额外字体。
    ///         字体只在本机读取，不会随包分发。
    ///     </para>
    ///     <para>
    ///         注意：Typography 的字体解析器只支持 .ttf / .otf，**不支持 .ttc 字体集合**
    ///         （Windows 的 msyh.ttc、Linux 的 Noto CJK、macOS 的 PingFang 都是 .ttc）。
    ///         遇到 .ttc 时需要自行转换为 .ttf 后再传入。
    ///     </para>
    /// </summary>
    /// <param name="fontPath">字体文件路径（.ttf / .otf）</param>
    /// <returns>是否加载成功</returns>
    public static bool AddSupplementalFont(string fontPath)
    {
        if (string.IsNullOrWhiteSpace(fontPath) || !File.Exists(fontPath))
        {
            return false;
        }

        try
        {
            using var stream = File.OpenRead(fontPath);
            var typeface = new OpenFontReader().Read(stream);
            if (typeface is null)
            {
                // Typography 解析器不支持 .ttc 等字体集合格式
                return false;
            }

            Fonts.GlobalTypefaces.AddSupplement(typeface);
            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    ///     公式中出现非拉丁字符时，按需从系统中探测一个 CJK 字体并补充进字体集合。
    ///     只探测一次，成功后不再重复读取。
    /// </summary>
    internal static void EnsureCjkSupplemental(string latex)
    {
        if (!NeedsSupplementalGlyphs(latex))
        {
            return;
        }

        if (Interlocked.Exchange(ref _cjkState, 1) == 1)
        {
            return;
        }

        foreach (var candidate in CjkFontCandidates())
        {
            if (!File.Exists(candidate))
            {
                continue;
            }

            if (AddSupplementalFont(candidate))
            {
                return;
            }
        }
    }

    /// <summary>是否含有需要额外字体的字符（CJK 及其它非 ASCII 可见字符）</summary>
    private static bool NeedsSupplementalGlyphs(string latex)
    {
        foreach (var ch in latex)
        {
            if (ch > 0x7F && char.IsLetterOrDigit(ch))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    ///     常见系统中文字体路径（按优先级）。
    ///     只列出 Typography 能解析的单字体文件（.ttf / .otf）；.ttc 字体集合不受支持，
    ///     需要时可把字体自行转换后用 <see cref="AddSupplementalFont" /> 注册。
    /// </summary>
    private static IEnumerable<string> CjkFontCandidates()
    {
        if (OperatingSystem.IsWindows())
        {
            yield return @"C:\Windows\Fonts\simhei.ttf";
            yield return @"C:\Windows\Fonts\Deng.ttf";
            yield return @"C:\Windows\Fonts\Dengb.ttf";
            yield return @"C:\Windows\Fonts\simkai.ttf";
            yield return @"C:\Windows\Fonts\STZHONGS.TTF";
            yield break;
        }

        if (OperatingSystem.IsLinux())
        {
            yield return "/usr/share/fonts/truetype/wqy/wqy-zenhei.ttf";
            yield return "/usr/share/fonts/truetype/wqy/wqy-microhei.ttf";
            yield break;
        }

        if (OperatingSystem.IsMacOS())
        {
            yield return "/Library/Fonts/Arial Unicode.ttf";
            yield return "/System/Library/Fonts/Supplemental/Songti.ttc";
        }
    }
}
