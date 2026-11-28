using System;
using System.Text;

namespace MarkdownRenderX.Avalonia.KaTeX;

/// <summary>
///     LaTeX 环境改写。
///     <para>
///         CSharpMath 支持 matrix / pmatrix / bmatrix / vmatrix / Bmatrix / Vmatrix /
///         cases / aligned / gather / split / array 共 10 种环境，其余常见环境
///         （align、align*、gather*、gathered、equation、equation*、smallmatrix、
///         subarray、alignedat、rcases、dcases、darray）全部报"Unknown environment"。
///         这里把它们映射到语义最接近的已支持环境。
///     </para>
/// </summary>
internal static class LaTeXEnvironmentRewriter
{
    /// <summary>
    ///     环境名 -> 目标环境名；KeepArgument 表示保留原环境的参数组（如 array 的列格式），
    ///     DynamicColumns 表示按内容里的 & 数量动态生成 array 的列格式。
    /// </summary>
    private static readonly (string From, string To, bool KeepArgument, bool DynamicColumns)[] Aliases =
    {
        // CSharpMath 的 aligned 环境既不支持跨行、列数也受限，
        // 而 align/aligned 的典型用法正是多行多列，故统一改写到 array。
        ("align", "array", false, true),
        ("align*", "array", false, true),
        ("aligned", "array", false, true),
        ("alignedat", "array", false, true),
        ("gather*", "gather", false, false),
        ("gathered", "gather", false, false),
        ("smallmatrix", "matrix", false, false),
        ("rcases", "cases", false, false),
        ("dcases", "cases", false, false),
        ("darray", "array", true, false),
        ("subarray", "array", true, false)
    };

    /// <summary>没有对应环境、只能展开内容的单公式环境</summary>
    private static readonly string[] UnwrapEnvironments = { "equation", "equation*" };

    /// <summary>改写环境名</summary>
    internal static string Rewrite(string input)
    {
        if (string.IsNullOrEmpty(input) || input.IndexOf("\\begin", StringComparison.Ordinal) < 0)
        {
            return input;
        }

        var text = input;

        foreach (var (from, to, keepArgument, dynamicColumns) in Aliases)
        {
            text = ReplaceEnvironment(text, from, to, keepArgument, dynamicColumns);
        }

        foreach (var name in UnwrapEnvironments)
        {
            text = ReplaceEnvironment(text, name, null);
        }

        return text;
    }

    /// <summary>
    ///     按内容里的 & 数量生成 array 的列格式：第一列右对齐，其余左对齐（KaTeX align 的惯例）。
    /// </summary>
    private static string ColumnFormat(string body)
    {
        var columns = 1;
        var current = 0;

        for (var i = 0; i < body.Length; i++)
        {
            var ch = body[i];
            if (ch == '\\')
            {
                if (i + 1 < body.Length && body[i + 1] == '\\')
                {
                    // 行分隔符：重置本行列计数
                    i++;
                    current = 0;
                }
                else
                {
                    // 其它转义序列（\{ \} \& ...）：跳过被转义的字符
                    i++;
                }

                continue;
            }

            if (ch == '&')
            {
                current++;
                if (current + 1 > columns)
                {
                    columns = current + 1;
                }
            }
            else if (ch == '\n')
            {
                current = 0;
            }
        }

        var format = new StringBuilder(columns);
        format.Append('r');
        for (var i = 1; i < columns; i++)
        {
            format.Append('l');
        }

        return format.ToString();
    }

    /// <summary>
    ///     替换 <c>\begin{name}</c> / <c>\end{name}</c>；target 为 null 表示去掉整个环境包裹。
    ///     带参数的环境（subarray 的列格式、alignedat 的列数）会被丢弃。
    /// </summary>
    private static string ReplaceEnvironment(string text, string name, string? target, bool keepArgument = false,
        bool dynamicColumns = false)
    {
        var beginMarker = "\\begin{" + name + "}";
        var endMarker = "\\end{" + name + "}";

        while (true)
        {
            var beginIndex = text.IndexOf(beginMarker, StringComparison.Ordinal);
            if (beginIndex < 0)
            {
                return text;
            }

            var endIndex = text.IndexOf(endMarker, beginIndex + beginMarker.Length, StringComparison.Ordinal);
            if (endIndex < 0)
            {
                return text;
            }

            var sb = new StringBuilder(text.Length);
            sb.Append(text, 0, beginIndex);

            if (target != null)
            {
                sb.Append("\\begin{").Append(target).Append('}');

                if (dynamicColumns)
                {
                    // array 的列格式写在环境名之后：\begin{array}{rl}
                    var body = text.Substring(beginIndex + beginMarker.Length,
                        endIndex - beginIndex - beginMarker.Length);
                    sb.Append('{').Append(ColumnFormat(body)).Append('}');
                }

                var bodyStart = beginIndex + beginMarker.Length;
                if (keepArgument)
                {
                    // 保留参数组（array 的列格式），其余内容原样搬运
                    sb.Append(text, bodyStart, endIndex - bodyStart);
                }
                else
                {
                    // 丢弃参数组（如 alignedat 的列数）
                    var p = bodyStart;
                    while (p < text.Length && char.IsWhiteSpace(text[p]))
                    {
                        p++;
                    }

                    if (p < text.Length && text[p] == '{')
                    {
                        var depth = 0;
                        var q = p;
                        for (; q < text.Length; q++)
                        {
                            if (text[q] == '{') depth++;
                            else if (text[q] == '}')
                            {
                                depth--;
                                if (depth == 0)
                                {
                                    q++;
                                    break;
                                }
                            }
                        }

                        bodyStart = q;
                    }

                    sb.Append(text, bodyStart, endIndex - bodyStart);
                }

                sb.Append("\\end{").Append(target).Append('}');
            }
            else
            {
                // 展开内容：去掉环境包裹，保留内部公式
                sb.Append(text, beginIndex + beginMarker.Length, endIndex - beginIndex - beginMarker.Length);
            }

            sb.Append(text, endIndex + endMarker.Length, text.Length - endIndex - endMarker.Length);
            text = sb.ToString();
        }
    }
}
