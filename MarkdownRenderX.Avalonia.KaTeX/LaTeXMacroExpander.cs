using System;
using System.Collections.Generic;
using System.Text;

namespace MarkdownRenderX.Avalonia.KaTeX;

/// <summary>
///     LaTeX 宏展开。
///     <para>
///         CSharpMath 完全不支持 <c>\newcommand</c> / <c>\def</c> 等宏定义，
///         而这是实际文档中使用频率最高的能力之一。这里在进入排版前自行完成：
///         提取定义 → 从源码中移除定义本体 → 把使用点替换为宏体并代入参数。
///     </para>
/// </summary>
internal static class LaTeXMacroExpander
{
    private sealed class Macro
    {
        public string Body = string.Empty;
        public int ArgCount;
    }

    private static readonly string[] DefinitionCommands =
    {
        "newcommand", "renewcommand", "providecommand", "gdef", "def", "let"
    };

    /// <summary>展开宏；返回处理后的 LaTeX</summary>
    internal static string Expand(string input)
    {
        if (string.IsNullOrEmpty(input) || input.IndexOf('\\') < 0)
        {
            return input;
        }

        var macros = new Dictionary<string, Macro>(StringComparer.Ordinal);
        var text = input;

        // 第一步：摘出所有定义
        for (var pass = 0; pass < 16; pass++)
        {
            if (!TryExtractDefinition(ref text, macros))
            {
                break;
            }
        }

        if (macros.Count == 0)
        {
            return text;
        }

        // 第二步：替换使用点（宏体里可能再引用其它宏，故多轮）
        var names = new List<string>(macros.Keys);
        for (var round = 0; round < 16; round++)
        {
            var changed = false;
            foreach (var name in names)
            {
                if (!macros.TryGetValue(name, out var macro))
                {
                    continue;
                }

                var (result, replaced) = ReplaceUses(text, name, macro);
                if (replaced)
                {
                    text = result;
                    changed = true;
                }
            }

            if (!changed)
            {
                break;
            }
        }

        return text;
    }

    /// <summary>摘出一条宏定义并从文本中删除</summary>
    private static bool TryExtractDefinition(ref string text, Dictionary<string, Macro> macros)
    {
        foreach (var command in DefinitionCommands)
        {
            var marker = "\\" + command;
            var index = IndexOfCommand(text, marker, 0);
            while (index >= 0)
            {
                if (TryParseDefinition(text, index + marker.Length, command, out var name, out var macro, out var end))
                {
                    macros[name] = macro;
                    text = text.Remove(index, end - index);
                    return true;
                }

                index = IndexOfCommand(text, marker, index + marker.Length);
            }
        }

        return false;
    }

    /// <summary>解析一条定义，返回名字、宏体与结束位置</summary>
    private static bool TryParseDefinition(string text, int start, string command, out string name,
        out Macro macro, out int end)
    {
        name = string.Empty;
        macro = new Macro();
        end = start;

        var i = SkipWhitespace(text, start);

        // 名称：\{name\} 或 \name
        if (i < text.Length && text[i] == '{')
        {
            var close = FindClosing(text, i, '{', '}');
            if (close < 0)
            {
                return false;
            }

            name = text.Substring(i + 1, close - i - 1).Trim();

            // 宏名统一去掉前导反斜杠：{\R} 与 \R 都记为 "R"
            if (name.StartsWith('\\'))
            {
                name = name[1..];
            }

            i = close + 1;
        }
        else if (i < text.Length && text[i] == '\\')
        {
            var nameStart = i + 1;
            var j = nameStart;
            while (j < text.Length && char.IsLetter(text[j]))
            {
                j++;
            }

            if (j == nameStart)
            {
                return false;
            }

            name = text.Substring(nameStart, j - nameStart);
            i = j;
        }
        else
        {
            return false;
        }

        if (name.Length == 0)
        {
            return false;
        }

        i = SkipWhitespace(text, i);

        // \let\name=token / \let\name token
        if (command == "let")
        {
            if (i < text.Length && text[i] == '=')
            {
                i++;
            }

            i = SkipWhitespace(text, i);
            var tokenStart = i;
            if (i < text.Length && text[i] == '\\')
            {
                i++;
                while (i < text.Length && char.IsLetter(text[i]))
                {
                    i++;
                }
            }
            else
            {
                while (i < text.Length && !char.IsWhiteSpace(text[i]))
                {
                    i++;
                }
            }

            macro.Body = text.Substring(tokenStart, i - tokenStart);
            end = i;
            return true;
        }

        // 可选参数个数：[n]
        var argCount = 0;
        if (i < text.Length && text[i] == '[')
        {
            var close = FindClosing(text, i, '[', ']');
            if (close < 0)
            {
                return false;
            }

            var spec = text.Substring(i + 1, close - i - 1).Trim();
            if (int.TryParse(spec, out var n))
            {
                argCount = n;
            }

            i = close + 1;
        }

        i = SkipWhitespace(text, i);

        // 宏体：{...}
        if (i >= text.Length || text[i] != '{')
        {
            return false;
        }

        var bodyEnd = FindClosing(text, i, '{', '}');
        if (bodyEnd < 0)
        {
            return false;
        }

        var body = text.Substring(i + 1, bodyEnd - i - 1);
        macro.Body = body;
        macro.ArgCount = argCount;

        // \def\name#1{body}：参数个数由宏体里的 #1..#n 推断
        if (argCount == 0)
        {
            var max = 0;
            var idx = 0;
            while (idx < body.Length)
            {
                if (body[idx] == '#')
                {
                    idx++;
                    var digits = 0;
                    var value = 0;
                    while (idx < body.Length && char.IsDigit(body[idx]))
                    {
                        value = value * 10 + (body[idx] - '0');
                        digits++;
                        idx++;
                    }

                    if (digits > 0 && value > max)
                    {
                        max = value;
                    }
                }
                else
                {
                    idx++;
                }
            }

            macro.ArgCount = max;
        }

        end = bodyEnd + 1;
        return true;
    }

    /// <summary>替换宏的所有使用点</summary>
    private static (string Result, bool Replaced) ReplaceUses(string text, string name, Macro macro)
    {
        var marker = "\\" + name;
        var sb = new StringBuilder(text.Length + 32);
        var i = 0;
        var replaced = false;

        while (i < text.Length)
        {
            // 始终从当前位置向后查找：替换后长度会变化，绝对下标不再可靠
            var found = IndexOfCommand(text, marker, i);
            if (found < 0)
            {
                sb.Append(text, i, text.Length - i);
                break;
            }

            sb.Append(text, i, found - i);

            var after = found + marker.Length;
            var arguments = new List<string>(macro.ArgCount);

            if (macro.ArgCount > 0)
            {
                var p = SkipWhitespace(text, after);
                var count = 0;
                while (count < macro.ArgCount && p < text.Length && text[p] == '{')
                {
                    var close = FindClosing(text, p, '{', '}');
                    if (close < 0)
                    {
                        break;
                    }

                    arguments.Add(text.Substring(p + 1, close - p - 1));
                    p = close + 1;
                    count++;
                }

                if (count < macro.ArgCount)
                {
                    // 参数不足：保留原样，避免破坏内容
                    sb.Append(text, found, after - found);
                    i = after;
                    continue;
                }

                after = p;
            }

            sb.Append(Substitute(macro.Body, arguments));
            i = after;
            replaced = true;
        }

        return (sb.ToString(), replaced);
    }

    /// <summary>把宏体中的 #1 / #2 替换为实参</summary>
    private static string Substitute(string body, List<string> arguments)
    {
        if (body.IndexOf('#') < 0 || arguments.Count == 0)
        {
            return body;
        }

        var sb = new StringBuilder(body.Length + 16);
        var i = 0;

        while (i < body.Length)
        {
            if (body[i] != '#')
            {
                sb.Append(body[i]);
                i++;
                continue;
            }

            // ## → 字面 #
            if (i + 1 < body.Length && body[i + 1] == '#')
            {
                sb.Append('#');
                i += 2;
                continue;
            }

            var j = i + 1;
            var value = 0;
            var digits = 0;
            while (j < body.Length && char.IsDigit(body[j]))
            {
                value = value * 10 + (body[j] - '0');
                digits++;
                j++;
            }

            if (digits > 0 && value >= 1 && value <= arguments.Count)
            {
                sb.Append(arguments[value - 1]);
                i = j;
                continue;
            }

            sb.Append(body[i]);
            i++;
        }

        return sb.ToString();
    }

    /// <summary>查找命令出现位置（后面的字符不能是字母）</summary>
    private static int IndexOfCommand(string text, string marker, int from)
    {
        var index = text.IndexOf(marker, from, StringComparison.Ordinal);
        while (index >= 0)
        {
            var after = index + marker.Length;
            if (after >= text.Length || !char.IsLetter(text[after]))
            {
                return index;
            }

            index = text.IndexOf(marker, after, StringComparison.Ordinal);
        }

        return -1;
    }

    private static int SkipWhitespace(string text, int index)
    {
        while (index < text.Length && char.IsWhiteSpace(text[index]))
        {
            index++;
        }

        return index;
    }

    private static int FindClosing(string s, int open, char openChar, char closeChar)
    {
        var depth = 0;
        for (var i = open; i < s.Length; i++)
        {
            if (s[i] == openChar)
            {
                depth++;
            }
            else if (s[i] == closeChar)
            {
                depth--;
                if (depth == 0)
                {
                    return i;
                }
            }
        }

        return -1;
    }
}
