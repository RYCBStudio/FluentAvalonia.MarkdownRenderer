using System;
using System.Collections.Generic;

namespace MarkdownRenderX.Avalonia.KaTeX;

/// <summary>
///     LaTeX 兼容层：把 CSharpMath 不认识的写法改写为它能排版的形式。
///     <para>
///         CSharpMath 是一套纯 .NET 的数学排版引擎，覆盖 LaTeX 数学子集的核心部分，
///         但不支持宏定义、<c>align</c> 等环境、颜色命令与大量装饰性命令。
///         本类在公式交给排版引擎之前完成这些改写，从而让公式包接近 KaTeX 的常用体验。
///     </para>
///     <para>
///         处理顺序：宏展开 → 环境改写 → 命令映射（多轮）→ 宽容降级。
///     </para>
/// </summary>
public static class KaTeXPreprocessor
{
    /// <summary>
    ///     宽容模式：排版引擎不认识的命令会被丢弃命令名、保留参数内容，
    ///     避免整条公式因一个未知命令而失败。默认开启。
    /// </summary>
    public static bool Lenient { get; set; } = true;

    /// <summary>是否展开 <c>\newcommand</c> / <c>\def</c> 等宏定义。默认开启。</summary>
    public static bool ExpandMacros { get; set; } = true;

    /// <summary>处理一段 LaTeX，返回排版引擎可直接接受的写法</summary>
    public static string Process(string latex)
    {
        if (string.IsNullOrWhiteSpace(latex))
        {
            return latex;
        }

        var text = latex;

        if (ExpandMacros)
        {
            text = LaTeXMacroExpander.Expand(text);
        }

        text = LaTeXEnvironmentRewriter.Rewrite(text);

        // 多轮：外层命令（如 \textcolor）改写后可能露出内层命令（如 \boxed）
        var definedColors = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < 3; i++)
        {
            var mapped = LaTeXCommandMapper.Map(text, definedColors);
            if (mapped == text)
            {
                break;
            }

            text = mapped;
        }

        if (Lenient)
        {
            text = LaTeXCommandMapper.DropUnknown(text);
        }

        return text;
    }
}
